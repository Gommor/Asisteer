using Microsoft.Extensions.Configuration;

namespace Asisteer.Services;

/// <summary>
/// Anahtarların depoya (git) girmesini başlangıçta engeller: Gemini, Google OAuth ve SendGrid gizli değerleri
/// yalnızca kullanıcı gizli deposundan (user-secrets), ortam değişkeninden veya komut satırından gelebilir.
/// appsettings*.json gibi depoya girebilen bir dosyada dolu bulunursa uygulama açılmaz. Hata iletisi yalnızca
/// ayar adını söyler; değeri asla yazmaz.
/// </summary>
public static class SecretGuard
{
    public static readonly string[] ProtectedKeys =
    [
        "Gemini:ApiKey",
        "Auth:Google:ClientSecret",
        "Email:SendGridApiKey",
    ];

    /// <summary>Kullanıcı gizli deposunun dosya adı. Depo dışında (kullanıcı profilinde) durduğu için serbesttir.</summary>
    private const string UserSecretsFile = "secrets.json";

    /// <summary>Dosyadan gelen (appsettings* gibi) dolu gizli ayarların adları. Değerler döndürülmez.</summary>
    public static IReadOnlyList<string> FindFileSecrets(IConfiguration configuration)
    {
        if (configuration is not IConfigurationRoot root) return [];

        var found = new List<string>();
        foreach (var provider in root.Providers)
        {
            if (provider is not FileConfigurationProvider file) continue;
            var path = file.Source.Path;
            if (string.IsNullOrEmpty(path)) continue;
            if (string.Equals(Path.GetFileName(path), UserSecretsFile, StringComparison.OrdinalIgnoreCase)) continue;

            foreach (var key in ProtectedKeys)
                if (file.TryGet(key, out var value) && !string.IsNullOrWhiteSpace(value) && !found.Contains(key))
                    found.Add(key);
        }
        return found;
    }

    /// <summary>Dosyada gizli değer varsa başlatmayı durdurur. İleti ayar adlarını söyler, değerleri söylemez.</summary>
    public static void EnsureNoFileSecrets(IConfiguration configuration)
    {
        var found = FindFileSecrets(configuration);
        if (found.Count == 0) return;

        throw new InvalidOperationException(
            "Gizli ayar depoya girebilecek bir dosyada dolu: " + string.Join(", ", found) + ". "
            + "Değeri appsettings*.json içinden sil ve kullanıcı gizli deposuna yaz: "
            + "dotnet user-secrets set \"<Ayar:Adı>\" \"<değer>\" --project Asisteer. "
            + "Sunucuda ortam değişkeni kullan (ör. Gemini__ApiKey).");
    }
}
