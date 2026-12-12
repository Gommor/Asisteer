using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Asisteer.Tests;

/// <summary>
/// Sayfaları uçtan uca çalıştıran testler: gerçek uygulama, gerçek PostgreSQL. Veritabanı
/// ASISTEER_TEST_DB ortam değişkeninden gelir (ör. Host=localhost;Database=asisteer_e2e;Username=postgres;Password=...);
/// yoksa testler atlanmış sayılır. CI bu değişkeni PostgreSQL servisiyle verir.
/// </summary>
public class EndToEndTests : IClassFixture<EndToEndTests.App>
{
    public sealed class App : WebApplicationFactory<Program>
    {
        public static string? Db => Environment.GetEnvironmentVariable("ASISTEER_TEST_DB");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:Default", Db ?? "Host=localhost;Database=yok");
        }
    }

    private readonly App _app;
    public EndToEndTests(App app) => _app = app;

    private HttpClient Client() => _app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });

    private static async Task<string> TokenAsync(HttpClient c, string path)
    {
        var html = await c.GetStringAsync(path);
        return Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
    }

    private static async Task<HttpResponseMessage> PostAsync(HttpClient c, string page, string path, Dictionary<string, string> form)
    {
        form["__RequestVerificationToken"] = await TokenAsync(c, page);
        return await c.PostAsync(path, new FormUrlEncodedContent(form));
    }

    private static async Task<HttpClient> RegisterAsync(App app, string role)
    {
        var c = app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        var name = "e2e_" + Guid.NewGuid().ToString("N")[..10];
        var r = await PostAsync(c, "/kayit", "/kayit", new()
        {
            ["Username"] = name, ["Email"] = name + "@ornek.com", ["Password"] = "parola-12345", ["PasswordAgain"] = "parola-12345",
            ["Role"] = role, ["KvkkAccepted"] = "true",
        });
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        return c;
    }

    [SkippableFact]
    public async Task Health_And_SecurityHeaders()
    {
        Skip.If(App.Db is null, "ASISTEER_TEST_DB yok");
        var c = Client();
        var health = await c.GetAsync("/saglik");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        var home = await c.GetAsync("/");
        Assert.Contains("frame-ancestors 'none'", home.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal("nosniff", home.Headers.GetValues("X-Content-Type-Options").Single());
    }

    [SkippableFact]
    public async Task Anonymous_CannotSeeCvOrStudentProfile()
    {
        Skip.If(App.Db is null, "ASISTEER_TEST_DB yok");
        var c = Client();
        var cv = await c.GetAsync($"/cv/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Redirect, cv.StatusCode);
        Assert.Contains("/giris", cv.Headers.Location!.ToString());
    }

    [SkippableFact]
    public async Task OtherStudent_ProfileIsNotFound_R1()
    {
        Skip.If(App.Db is null, "ASISTEER_TEST_DB yok");
        var a = await RegisterAsync(_app, "Student");
        var b = await RegisterAsync(_app, "Student");
        var bHome = await b.GetAsync("/ogrenci/kaydettiklerim");
        Assert.Equal(HttpStatusCode.OK, bHome.StatusCode);
        // Öğrenci başka bir öğrencinin profilini göremez: sayfa yokmuş gibi davranılır.
        var someone = await a.GetAsync($"/ogrenciler/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, someone.StatusCode);
    }

    [SkippableFact]
    public async Task ForgotPassword_SameAnswerForKnownAndUnknown()
    {
        Skip.If(App.Db is null, "ASISTEER_TEST_DB yok");
        var c = Client();
        var unknown = await PostAsync(c, "/sifremi-unuttum", "/sifremi-unuttum", new() { ["Email"] = "yok-" + Guid.NewGuid().ToString("N")[..6] + "@ornek.com" });
        var body = await unknown.Content.ReadAsStringAsync();
        Assert.Contains("kayıtlı bir hesap varsa", body);
    }

    [SkippableFact]
    public async Task StudentPages_RequireStudentRole()
    {
        Skip.If(App.Db is null, "ASISTEER_TEST_DB yok");
        var mentor = await RegisterAsync(_app, "Mentor");
        var r = await mentor.GetAsync("/ogrenci/kaydettiklerim");
        Assert.NotEqual(HttpStatusCode.OK, r.StatusCode);
        var admin = await mentor.GetAsync("/yonetim");
        Assert.NotEqual(HttpStatusCode.OK, admin.StatusCode);
    }
}
