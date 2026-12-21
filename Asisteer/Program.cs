using System.Security.Claims;
using Asisteer.Data;
using Asisteer.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);

// Türkçe karakterler HTML varlığına çevrilmeden olduğu gibi yazılsın.
// İngilizce arayüz sözlüğü (geliştirmede eksik metinler toplanır: /dil/eksikler).
builder.Services.AddSingleton(_ => new ArayuzCeviri(ArayuzCeviri.ReadEmbedded())
{
    Misses = builder.Environment.IsDevelopment() ? new() : null,
    KeepOptions = Catalog.Departments.Select(d => d.Name).Concat(Catalog.Cities).ToHashSet(),
});
builder.Services.AddWebEncoders(o => o.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(System.Text.Unicode.UnicodeRanges.All));

builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

// Barındırma servisleri (Neon, Render) adresi postgresql://kullanıcı:parola@sunucu/veritabanı biçiminde verir; Npgsql'in biçimine çevrilir.
var connectionString = DbConnectionString.Normalize(builder.Configuration.GetConnectionString("Default"))
    ?? throw new InvalidOperationException("ConnectionStrings:Default tanımlı değil.");
builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString));

builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
if (builder.Environment.IsDevelopment())
    builder.Services.PostConfigure<EmailOptions>(o => o.DevLog = !o.HasKey);
builder.Services.AddHttpClient<IEmailSender, SendGridEmailSender>();
builder.Services.Configure<GeminiOptions>(builder.Configuration.GetSection("Gemini"));
// Bağlantı 12 saniyede kurulamazsa çağrı düşer. Kurulduktan sonra CV okuma, tanıtım bitene kadar sürebilir.
builder.Services.AddHttpClient<GeminiClient>(c => c.Timeout = TimeSpan.FromSeconds(120))
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { ConnectTimeout = TimeSpan.FromSeconds(12) });
// Yapay zekâ istek sınırının sayacı veritabanında: yeniden başlatma sınırı sıfırlamaz.
builder.Services.AddSingleton<ILlmCallStore, DbLlmCallStore>();
builder.Services.AddSingleton(sp => new LlmThrottle(sp.GetRequiredService<ILlmCallStore>()));
builder.Services.AddScoped<AuthService>();
builder.Services.AddSingleton<EmbeddingHost>();
builder.Services.AddScoped<MatchService>();
builder.Services.AddSingleton<MatchQueue>();
builder.Services.AddHostedService<MatchQueueWorker>();
builder.Services.AddScoped<ListingService>();
builder.Services.AddScoped<ApplicationService>();
builder.Services.AddScoped<EmailVerificationService>();
builder.Services.AddScoped<AccountEmailService>();
builder.Services.AddScoped<AccountDataService>();
builder.Services.AddScoped<EmailQueue>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<DocumentVerificationService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<VerificationState>();
builder.Services.AddSingleton(builder.Configuration.GetSection("Site").Get<SiteOptions>() ?? new SiteOptions());
builder.Services.AddHostedService<BackgroundJobs>();
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("veritabani");
builder.Services.AddSingleton(TimeProvider.System);

// Oturum çerezlerini ve CV şifrelemesini koruyan anahtarlar veritabanında durur: yeniden başlatmada kaybolmaz.
builder.Services.AddSingleton<DbXmlRepository>();
builder.Services.AddDataProtection().SetApplicationName("Asisteer");
builder.Services.AddOptions<Microsoft.AspNetCore.DataProtection.KeyManagement.KeyManagementOptions>()
    .Configure<DbXmlRepository>((o, repo) => o.XmlRepository = repo);
builder.Services.AddSingleton<CvProtector>();

// Giriş, kayıt, şifre sıfırlama ve e-posta gönderen istekler: aynı IP'den dakikada 30 (okul ağlarında birçok kişi aynı IP'yi paylaşır; hesap başına kilit ayrıca var).
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(RateLimits.Auth, ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await ctx.HttpContext.Response.WriteAsync("Çok fazla istek gönderildi. Bir dakika sonra tekrar dene.", ct);
    };
});

var cookieSecure = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;

var authBuilder = builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/giris";
        // Giriş yapmış ama yetkisi olmayan: giriş sayfası onu geri gönderip döngüye sokmasın diye ayrı sayfa.
        o.AccessDeniedPath = "/erisim-yok";
        o.ExpireTimeSpan = TimeSpan.FromDays(30);
        o.SlidingExpiration = true;
        o.Cookie.Name = "asisteer.auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.Cookie.SecurePolicy = cookieSecure;
        // Veritabanında olmayan, askıya alınmış ya da silinmiş kullanıcının ve şifresi sonradan değişmiş hesabın çerezi geçersiz sayılır.
        o.Events.OnValidatePrincipal = async ctx =>
        {
            var id = ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var stamp = ctx.Principal?.FindFirstValue(AuthSettings.StampClaim) ?? "";
            var db = ctx.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var ok = Guid.TryParse(id, out var userId)
                && await db.Users.AsNoTracking().AnyAsync(u => u.Id == userId && u.SuspendedAt == null && u.DeletedAt == null && u.SecurityStamp == stamp);
            if (!ok)
            {
                ctx.RejectPrincipal();
                await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    })
    .AddCookie(AuthSettings.ExternalScheme, o =>
    {
        o.Cookie.Name = "asisteer.external";
        o.ExpireTimeSpan = TimeSpan.FromMinutes(10);
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.Cookie.SecurePolicy = cookieSecure;
    });

var googleClientId = builder.Configuration["Auth:Google:ClientId"];
var googleClientSecret = builder.Configuration["Auth:Google:ClientSecret"];
var googleEnabled = !string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret);
if (googleEnabled)
{
    authBuilder.AddGoogle(o =>
    {
        o.ClientId = googleClientId!;
        o.ClientSecret = googleClientSecret!;
        o.SignInScheme = AuthSettings.ExternalScheme;
        // Dönüş adresi ayardan değiştirilebilir (Auth__Google__CallbackPath); Google Cloud'daki yetkili yönlendirme
        // adresleriyle aynı olmalı. Varsayılan eski adres, yerel kurulum bozulmasın diye.
        var googleCallback = builder.Configuration["Auth:Google:CallbackPath"];
        o.CallbackPath = string.IsNullOrWhiteSpace(googleCallback) || !googleCallback.StartsWith('/') ? "/giris/google/yanit" : googleCallback.Trim();
        o.CorrelationCookie.SameSite = SameSiteMode.Lax;
        o.CorrelationCookie.SecurePolicy = cookieSecure;
    });
}
// ORCID ile bağlanma (akademisyen ve öğrenci, Bildirimler ve hesap sayfası): anahtar yoksa düğme görünmez.
var orcidId = builder.Configuration["Auth:Orcid:ClientId"];
var orcidSecret = builder.Configuration["Auth:Orcid:ClientSecret"];
var orcidEnabled = !string.IsNullOrWhiteSpace(orcidId) && !string.IsNullOrWhiteSpace(orcidSecret);
if (orcidEnabled)
{
    var orcidBase = builder.Configuration.GetValue<bool>("Auth:Orcid:Sandbox") ? "https://sandbox.orcid.org" : "https://orcid.org";
    authBuilder.AddOAuth(OrcidService.Scheme, o =>
    {
        o.ClientId = orcidId!;
        o.ClientSecret = orcidSecret!;
        o.AuthorizationEndpoint = orcidBase + "/oauth/authorize";
        o.TokenEndpoint = orcidBase + "/oauth/token";
        o.CallbackPath = "/hesap/orcid/yanit";
        o.SignInScheme = AuthSettings.ExternalScheme;
        o.Scope.Clear();
        o.Scope.Add("/authenticate");
        o.CorrelationCookie.SameSite = SameSiteMode.Lax;
        o.CorrelationCookie.SecurePolicy = cookieSecure;
        // ORCID kimliği belirteç cevabında gelir; ayrı bir kullanıcı bilgisi uç noktası yoktur.
        o.Events.OnCreatingTicket = ctx =>
        {
            var root = ctx.TokenResponse.Response?.RootElement;
            if (root is { } r && r.TryGetProperty("orcid", out var id) && id.GetString() is string orcid)
                ctx.Identity?.AddClaim(new Claim(OrcidService.Claim, orcid));
            return Task.CompletedTask;
        };
    });
}
builder.Services.AddSingleton(new AuthSettings { GoogleEnabled = googleEnabled, OrcidEnabled = orcidEnabled });
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient<OrcidService>(c => c.Timeout = TimeSpan.FromSeconds(5));
builder.Services.AddAuthorization();

var app = builder.Build();

// Anahtar appsettings*.json gibi depoya girebilecek bir dosyada dolu ise uygulama açılmaz.
SecretGuard.EnsureNoFileSecrets(app.Configuration);

// Veritabanı ve tablolar ilk çalıştırmada oluşturulur.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        // Şema EF Core migration'larıyla yönetilir (Data/Migrations). Eski kurulumlar önce bir kez uyumlu hâle getirilir.
        await LegacySchema.PrepareAsync(db);
        await db.Database.MigrateAsync();
        var encrypted = await scope.ServiceProvider.GetRequiredService<CvProtector>().EncryptLegacyAsync(db);
        if (encrypted > 0) app.Logger.LogInformation("{Count} eski CV şifrelendi.", encrypted);
        // Yöneticiler yapılandırmadan: "Yonetim:Kullanicilar" virgülle ayrılmış kullanıcı adları.
        var admins = (app.Configuration["Yonetim:Kullanicilar"] ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => x.ToLowerInvariant()).ToList();
        if (admins.Count > 0)
            await db.Users.Where(u => admins.Contains(u.Username) && !u.IsAdmin).ExecuteUpdateAsync(x => x.SetProperty(u => u.IsAdmin, true));
        if (app.Environment.IsDevelopment())
            await DemoListings.EnsureAsync(db);
    }
    catch (NpgsqlException ex)
    {
        throw new InvalidOperationException(
            "PostgreSQL'e bağlanılamadı. Bağlantı cümlesini kullanıcı gizli deposuna yaz: "
            + "dotnet user-secrets set \"ConnectionStrings:Default\" \"Host=localhost;Port=5432;Database=asisteer_mvc;Username=postgres;Password=PAROLAN\" "
            + "--project Asisteer", ex);
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/hata");
    app.UseHsts();
}

// Kendi alan adı varsa Render'ın verdiği *.onrender.com adresiyle gelen sayfa istekleri ona kalıcı olarak yönlendirilir.
// Ayar: Site__CanonicalHost (ör. asisteer.org). Boşsa hiçbir şey yapılmaz. Form gönderimleri (POST) ve giriş dönüşleri yönlendirilmez.
var canonicalHost = app.Configuration["Site:CanonicalHost"]?.Trim().TrimEnd('/');
if (!string.IsNullOrWhiteSpace(canonicalHost))
{
    app.Use(async (ctx, next) =>
    {
        var host = ctx.Request.Host.Host;
        // Google ve ORCID girişleri başladıkları adreste biter: dönüş isteği yönlendirilirse doğrulama çerezi
        // yeni adreste bulunmaz ve "oauth state was missing or invalid" hatası çıkar.
        var path = ctx.Request.Path;
        var signInFlow = path.StartsWithSegments("/giris/google") || path.StartsWithSegments("/hesap/orcid");
        if (!signInFlow && (HttpMethods.IsGet(ctx.Request.Method) || HttpMethods.IsHead(ctx.Request.Method))
            && host.EndsWith(".onrender.com", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(host, canonicalHost, StringComparison.OrdinalIgnoreCase))
        {
            ctx.Response.Redirect("https://" + canonicalHost + ctx.Request.PathBase + ctx.Request.Path + ctx.Request.QueryString, permanent: true);
            return;
        }
        await next();
    });
}

app.UseHttpsRedirection();

// Bütün yanıtlarda temel güvenlik başlıkları: tarayıcı içerik türünü tahmin etmez, site başka sitede çerçevelenmez.
app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    // İçerik güvenlik politikası: betikler yalnızca siteden ve bu istek için üretilen tek kullanımlık değerle çalışır.
    var nonce = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16));
    ctx.Items["csp-nonce"] = nonce;
    h["Content-Security-Policy"] = Csp.Policy(nonce);
    h["X-Content-Type-Options"] = "nosniff";
    h["X-Frame-Options"] = "DENY";
    if (!h.ContainsKey("Referrer-Policy")) h["Referrer-Policy"] = "strict-origin-when-cross-origin";
    h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    await next();
});

// İngilizce seçildiyse sayfa çıktısındaki Türkçe arayüz metinleri çevrilir; Türkçe isteklere dokunmaz.
app.UseArayuzDili();

app.UseRouting();
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapHealthChecks("/saglik");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Eşleştirme modeli (~1-2 GB) ilk istekte değil, açılışta arka planda yüklensin: ilk profil yayını beklemesin.
app.Lifetime.ApplicationStarted.Register(() => _ = Task.Run(() => app.Services.GetRequiredService<EmbeddingHost>().Embedder));

app.Run();
public partial class Program;
