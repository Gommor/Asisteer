using System.Runtime.CompilerServices;
using Asisteer.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;

namespace Asisteer.Tests;

public class SecretGuardTests : IDisposable
{
    // Gerçek bir anahtar değil. Gerçek anahtar kalıbına (Google "AIza" ile başlar) bilerek benzetilmedi:
    // depo taramaları ve GitHub gizli anahtar koruması sahte değeri anahtar sanmasın.
    private const string FakeValue = "TEST-FAKE-VALUE-not-a-real-secret-0123456789";

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "asisteer-secretguard-" + Guid.NewGuid().ToString("N"));

    public SecretGuardTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }

    private IConfigurationRoot Build(params (string File, string Json)[] files)
    {
        var builder = new ConfigurationBuilder().SetBasePath(_dir);
        foreach (var (file, json) in files)
        {
            File.WriteAllText(Path.Combine(_dir, file), json);
            builder.AddJsonFile(file, optional: false, reloadOnChange: false);
        }
        return builder.Build();
    }

    [Fact]
    public void Key_in_appsettings_is_found_by_name_only()
    {
        var config = Build(("appsettings.json", $$"""{ "Gemini": { "ApiKey": "{{FakeValue}}" } }"""));
        var found = SecretGuard.FindFileSecrets(config);
        Assert.Equal(["Gemini:ApiKey"], found);
        Assert.DoesNotContain(FakeValue, string.Join(" ", found));
    }

    [Fact]
    public void Startup_refuses_to_run_and_the_message_names_the_key_but_never_the_value()
    {
        var config = Build(("appsettings.json", $$"""{ "Auth": { "Google": { "ClientSecret": "{{FakeValue}}" } }, "Email": { "SendGridApiKey": "{{FakeValue}}" } }"""));
        var ex = Assert.Throws<InvalidOperationException>(() => SecretGuard.EnsureNoFileSecrets(config));
        Assert.Contains("Auth:Google:ClientSecret", ex.Message);
        Assert.Contains("Email:SendGridApiKey", ex.Message);
        Assert.DoesNotContain(FakeValue, ex.Message);
        Assert.DoesNotContain(FakeValue, ex.ToString());
    }

    [Fact]
    public void Environment_specific_json_file_is_checked_too()
    {
        var config = Build(
            ("appsettings.json", """{ "Gemini": { "ApiKey": "" } }"""),
            ("appsettings.Development.json", $$"""{ "Gemini": { "ApiKey": "{{FakeValue}}" } }"""));
        Assert.Equal(["Gemini:ApiKey"], SecretGuard.FindFileSecrets(config));
    }

    [Fact]
    public void Empty_placeholders_in_appsettings_are_fine()
    {
        var config = Build(("appsettings.json", """{ "Gemini": { "ApiKey": "", "Model": "gemini-3.5-flash-lite" }, "Auth": { "Google": { "ClientId": "", "ClientSecret": "" } }, "Email": { "SendGridApiKey": "" } }"""));
        Assert.Empty(SecretGuard.FindFileSecrets(config));
        SecretGuard.EnsureNoFileSecrets(config);
    }

    [Fact]
    public void Non_secret_settings_in_files_are_not_a_problem()
    {
        var config = Build(("appsettings.json", """{ "Gemini": { "Model": "gemini-3.5-flash-lite" }, "Auth": { "Google": { "ClientId": "abc.apps.googleusercontent.com" } } }"""));
        Assert.Empty(SecretGuard.FindFileSecrets(config));
    }

    [Fact]
    public void Environment_variables_and_in_memory_values_are_allowed()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Gemini:ApiKey"] = FakeValue })
            .Build();
        Assert.Empty(SecretGuard.FindFileSecrets(config));

        Environment.SetEnvironmentVariable("Gemini__ApiKey", FakeValue);
        try
        {
            var env = new ConfigurationBuilder().AddEnvironmentVariables().Build();
            Assert.Equal(FakeValue, env["Gemini:ApiKey"]);
            Assert.Empty(SecretGuard.FindFileSecrets(env));
        }
        finally { Environment.SetEnvironmentVariable("Gemini__ApiKey", null); }
    }

    [Fact]
    public void User_secrets_file_is_allowed_because_it_lives_outside_the_repository()
    {
        // Gerçek kullanıcı gizli deposuna dokunmadan, geçici bir kimlikle aynı sağlayıcı kurulur.
        var secrets = Build(("secrets.json", $$"""{ "Gemini": { "ApiKey": "{{FakeValue}}" } }"""));
        Assert.Empty(SecretGuard.FindFileSecrets(secrets));

        var id = "asisteer-test-" + Guid.NewGuid().ToString("N");
        var root = Environment.GetEnvironmentVariable("APPDATA") is { Length: > 0 } appData
            ? Path.Combine(appData, "Microsoft", "UserSecrets", id)
            : Path.Combine(Environment.GetEnvironmentVariable("HOME") ?? _dir, ".microsoft", "usersecrets", id);
        Directory.CreateDirectory(root);
        try
        {
            File.WriteAllText(Path.Combine(root, "secrets.json"), $$"""{ "Gemini": { "ApiKey": "{{FakeValue}}" } }""");
            var real = new ConfigurationBuilder().AddUserSecrets(id).Build();
            Assert.Equal(FakeValue, real["Gemini:ApiKey"]);
            Assert.Empty(SecretGuard.FindFileSecrets(real));
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch (IOException) { }
        }
    }

    [Fact]
    public void Same_key_in_a_file_and_in_user_secrets_still_fails_because_of_the_file()
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(_dir)
            .AddJsonFile(WriteFile("appsettings.json", $$"""{ "Gemini": { "ApiKey": "{{FakeValue}}" } }"""), optional: false)
            .AddJsonFile(new PhysicalFileProvider(_dir), WriteFile("secrets.json", $$"""{ "Gemini": { "ApiKey": "{{FakeValue}}" } }"""), optional: false, reloadOnChange: false)
            .Build();
        Assert.Equal(["Gemini:ApiKey"], SecretGuard.FindFileSecrets(config));
    }

    private string WriteFile(string name, string json)
    {
        File.WriteAllText(Path.Combine(_dir, name), json);
        return name;
    }

    // ---------------------------------------------------------------- deponun kendi dosyaları

    private static string WebProjectDir([CallerFilePath] string? testFile = null)
        => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(testFile)!, "..", "Asisteer"));

    [Theory]
    [InlineData("appsettings.json")]
    [InlineData("appsettings.Development.json")]
    public void The_repositorys_own_settings_files_hold_no_secret_values(string fileName)
    {
        var path = Path.Combine(WebProjectDir(), fileName);
        Assert.True(File.Exists(path), path);
        var config = new ConfigurationBuilder().AddJsonFile(path, optional: false).Build();
        Assert.Empty(SecretGuard.FindFileSecrets(config));
    }

    [Fact]
    public void Gitignore_covers_local_secret_files()
    {
        var gitignore = File.ReadAllText(Path.GetFullPath(Path.Combine(WebProjectDir(), "..", ".gitignore")));
        foreach (var pattern in new[] { "appsettings.Local.json", "*.secrets.json", ".env" })
            Assert.Contains(pattern, gitignore);
    }
}
