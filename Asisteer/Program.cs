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
builder.Services.AddWebEncoders(o => o.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(System.Text.Unicode.UnicodeRanges.All));

builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

var connectionString = builder.Configuration.GetConnectionString("Default")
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
builder.Services.AddSingleton<LlmThrottle>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<MatchService>();
builder.Services.AddScoped<ListingService>();
builder.Services.AddScoped<ApplicationService>();
builder.Services.AddScoped<EmailVerificationService>();
builder.Services.AddScoped<AccountEmailService>();
builder.Services.AddScoped<AccountDataService>();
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
        o.AccessDeniedPath = "/giris";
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
        o.CallbackPath = "/giris/google/yanit";
        o.CorrelationCookie.SameSite = SameSiteMode.Lax;
        o.CorrelationCookie.SecurePolicy = cookieSecure;
    });
}
builder.Services.AddSingleton(new AuthSettings { GoogleEnabled = googleEnabled });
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
        await db.Database.EnsureCreatedAsync();
        // EnsureCreated mevcut tabloya yeni sütun eklemez.
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "StudentProfiles" ADD COLUMN IF NOT EXISTS "DepartmentCustom" character varying(120);""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "Username" character varying(24);""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "PasswordHash" character varying(500);""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "GoogleSubject" character varying(128);""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ALTER COLUMN "Email" DROP NOT NULL;""");
        await db.Database.ExecuteSqlRawAsync("""
            UPDATE "Users"
            SET "Username" = 'kullanici_' || substr(replace("Id"::text, '-', ''), 1, 12)
            WHERE "Username" IS NULL OR btrim("Username") = '';
            """);
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ALTER COLUMN "Username" SET NOT NULL;""");
        await db.Database.ExecuteSqlRawAsync("""CREATE UNIQUE INDEX IF NOT EXISTS "IX_Users_Username" ON "Users" ("Username");""");
        await db.Database.ExecuteSqlRawAsync("""CREATE UNIQUE INDEX IF NOT EXISTS "IX_Users_GoogleSubject" ON "Users" ("GoogleSubject") WHERE "GoogleSubject" IS NOT NULL;""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "MentorProfiles" ADD COLUMN IF NOT EXISTS "Department" character varying(120) NOT NULL DEFAULT '';""");
        // Akademisyenin tek bağlantı alanı (ORCID/kurum sayfası) satır başına bir adres tutan bağlantı listesine taşındı.
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "MentorProfiles" ADD COLUMN IF NOT EXISTS "Links" character varying(1000);""");
        await db.Database.ExecuteSqlRawAsync("""UPDATE "MentorProfiles" SET "Links" = "ProfileUrl" WHERE "Links" IS NULL AND "ProfileUrl" IS NOT NULL AND "ProfileUrl" <> '';""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "StudentProfiles" ADD COLUMN IF NOT EXISTS "ContactEmail" character varying(254);""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "StudentProfiles" ADD COLUMN IF NOT EXISTS "GithubUrl" character varying(300);""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "StudentProfiles" ADD COLUMN IF NOT EXISTS "OtherLinks" character varying(1000);""");
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "ListingSummaries" (
                "StudentId" uuid NOT NULL REFERENCES "Users" ("Id") ON DELETE CASCADE,
                "ListingId" uuid NOT NULL REFERENCES "Listings" ("Id") ON DELETE CASCADE,
                "Text" character varying(2000) NOT NULL,
                "MentorText" character varying(2000) NOT NULL DEFAULT '',
                "CreatedAt" timestamp with time zone NOT NULL,
                PRIMARY KEY ("StudentId", "ListingId")
            );
            """);
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "StudentCvs" (
                "UserId" uuid NOT NULL PRIMARY KEY REFERENCES "Users" ("Id") ON DELETE CASCADE,
                "FileName" character varying(120) NOT NULL,
                "Content" bytea NOT NULL,
                "UploadedAt" timestamp with time zone NOT NULL
            );
            """);
        await db.Database.ExecuteSqlRawAsync("""DROP TABLE IF EXISTS "LoginTokens";""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "ListingSummaries" ADD COLUMN IF NOT EXISTS "MentorText" character varying(2000) NOT NULL DEFAULT '';""");
        // Yapay zekâ ile işleme için açık rıza. Mevcut öğrencilerde boş başlar: onay verene kadar model çağrılmaz.
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "LlmConsentAt" timestamp with time zone;""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "VerifiedEmail" character varying(254);""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "EmailVerifiedAt" timestamp with time zone;""");
        await db.Database.ExecuteSqlRawAsync("""CREATE UNIQUE INDEX IF NOT EXISTS "IX_Users_VerifiedEmail" ON "Users" ("VerifiedEmail") WHERE "VerifiedEmail" IS NOT NULL;""");
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "EmailVerifications" (
                "Id" uuid NOT NULL PRIMARY KEY,
                "UserId" uuid NOT NULL REFERENCES "Users" ("Id") ON DELETE CASCADE,
                "Email" character varying(254) NOT NULL,
                "TokenHash" character varying(64) NOT NULL,
                "ExpiresAt" timestamp with time zone NOT NULL,
                "CreatedAt" timestamp with time zone NOT NULL,
                "ConsumedAt" timestamp with time zone
            );
            """);
        await db.Database.ExecuteSqlRawAsync("""CREATE UNIQUE INDEX IF NOT EXISTS "IX_EmailVerifications_TokenHash" ON "EmailVerifications" ("TokenHash");""");
        await db.Database.ExecuteSqlRawAsync("""CREATE INDEX IF NOT EXISTS "IX_EmailVerifications_UserId" ON "EmailVerifications" ("UserId");""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "StudentProfiles" ADD COLUMN IF NOT EXISTS "WizardStep" integer NOT NULL DEFAULT 0;""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "MentorProfiles" ADD COLUMN IF NOT EXISTS "WizardStep" integer NOT NULL DEFAULT 0;""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "MentorProfiles" ADD COLUMN IF NOT EXISTS "PublishedAt" timestamp with time zone;""");
        await db.Database.ExecuteSqlRawAsync("""UPDATE "MentorProfiles" SET "PublishedAt" = "UpdatedAt" WHERE "PublishedAt" IS NULL AND "WizardStep" = 0;""");
        // Hesap e-postası, bildirim tercihi, oturum damgası, giriş kilidi ve hesap silme.
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "AccountEmailConfirmedAt" timestamp with time zone;""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "NotifyByEmail" boolean NOT NULL DEFAULT TRUE;""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "SecurityStamp" character varying(64) NOT NULL DEFAULT '';""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "FailedLogins" integer NOT NULL DEFAULT 0;""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "LockedUntil" timestamp with time zone;""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "DeletedAt" timestamp with time zone;""");
        // Google'dan gelen adres Google tarafından doğrulanmıştır.
        await db.Database.ExecuteSqlRawAsync("""UPDATE "Users" SET "AccountEmailConfirmedAt" = "CreatedAt" WHERE "AccountEmailConfirmedAt" IS NULL AND "GoogleSubject" IS NOT NULL AND "Email" IS NOT NULL;""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "EmailVerifications" ADD COLUMN IF NOT EXISTS "Purpose" integer NOT NULL DEFAULT 0;""");
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "DataProtectionKeys" (
                "Id" integer GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
                "FriendlyName" character varying(200) NOT NULL,
                "Xml" text NOT NULL
            );
            """);
        var encrypted = await scope.ServiceProvider.GetRequiredService<CvProtector>().EncryptLegacyAsync(db);
        if (encrypted > 0) app.Logger.LogInformation("{Count} eski CV şifrelendi.", encrypted);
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

app.UseHttpsRedirection();

// Bütün yanıtlarda temel güvenlik başlıkları: tarayıcı içerik türünü tahmin etmez, site başka sitede çerçevelenmez.
app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff";
    h["X-Frame-Options"] = "DENY";
    if (!h.ContainsKey("Referrer-Policy")) h["Referrer-Policy"] = "strict-origin-when-cross-origin";
    h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    await next();
});

app.UseRouting();
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
