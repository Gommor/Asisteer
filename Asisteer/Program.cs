using System.Security.Claims;
using Asisteer.Data;
using Asisteer.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Türkçe karakterler HTML varlığına çevrilmeden olduğu gibi yazılsın.
builder.Services.AddWebEncoders(o => o.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(System.Text.Unicode.UnicodeRanges.All));

builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default tanımlı değil.");
builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString));

builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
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
builder.Services.AddSingleton(TimeProvider.System);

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
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        // Veritabanında olmayan ya da askıya alınmış kullanıcının çerezi geçersiz sayılır.
        o.Events.OnValidatePrincipal = async ctx =>
        {
            var id = ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var db = ctx.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var ok = Guid.TryParse(id, out var userId)
                && await db.Users.AsNoTracking().AnyAsync(u => u.Id == userId && u.SuspendedAt == null);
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
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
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
        o.CorrelationCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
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
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
