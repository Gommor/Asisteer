using System.Security.Claims;
using Asisteer.Data;
using Asisteer.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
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
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<MatchService>();
builder.Services.AddScoped<ListingService>();
builder.Services.AddScoped<ApplicationService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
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
    });
builder.Services.AddAuthorization();

var app = builder.Build();

// Veritabanı ve tablolar ilk çalıştırmada oluşturulur.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        await db.Database.EnsureCreatedAsync();
        // EnsureCreated mevcut tabloya yeni sütun eklemez.
        await db.Database.ExecuteSqlRawAsync(
            """ALTER TABLE "StudentProfiles" ADD COLUMN IF NOT EXISTS "DepartmentCustom" character varying(120);""");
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
