namespace Asisteer.Services;

/// <summary>
/// Yeni şifre kuralı (kayıt ve şifre sıfırlama). NIST SP 800-63B-4'e göre uzunluk ve yaygın şifre listesi öne çıkar;
/// büyük harf/sembol zorunluluğu yok (insanları "Sifre123!" gibi kalıplara itiyor). Ek olarak yalnız harften ya da
/// yalnız rakamdan oluşan şifre reddedilir. Aynı kurallar formda site.js ile canlı gösterilir.
/// </summary>
public static class PasswordRules
{
    public const int MinLength = 8;
    public const int MaxLength = 72;
    /// <summary>En az bu kadar farklı karakter ("aaaaaaa1", "abababab" gibi tekrarlar geçmesin).</summary>
    public const int MinDistinct = 4;

    /// <summary>Sızıntı listelerinde en sık görülen ve Türkçe kullanımda yaygın şifreler (küçük harfle).</summary>
    public static readonly string[] Common =
    [
        "12345678", "123456789", "1234567890", "87654321", "11111111", "00000000", "12341234", "12121212", "11223344",
        "password", "password1", "password123", "passw0rd", "qwerty12", "qwerty123", "qwertyuiop", "asdfghjk", "asdf1234",
        "1q2w3e4r", "1q2w3e4r5t", "q1w2e3r4", "zxcvbnm1", "abcd1234", "abc12345", "abcdefg1", "iloveyou", "welcome1",
        "admin123", "letmein1", "sifre123", "şifre123", "sifre1234", "parola123", "parola12", "123qweasd", "qweasdzxc",
        "galatasaray", "fenerbahce", "besiktas", "trabzonspor", "istanbul", "ankara06", "istanbul34", "turkiye1", "türkiye1",
        "asisteer", "asisteer1", "asisteer123",
    ];

    private static readonly HashSet<string> CommonSet = new(Common, StringComparer.OrdinalIgnoreCase);

    /// <summary>Kurala uyuyorsa null, uymuyorsa kullanıcıya gösterilecek ilk hata.</summary>
    public static string? Error(string? password, string? username = null, string? email = null)
    {
        if (string.IsNullOrEmpty(password) || password.Length is < MinLength or > MaxLength)
            return $"Şifre {MinLength}-{MaxLength} karakter olmalı.";
        if (!password.Any(char.IsLetter) || password.All(char.IsLetter))
            return "Şifrede harf ve en az bir rakam ya da sembol olsun (yalnızca harf ya da yalnızca rakam olmaz).";
        if (password.Distinct().Count() < MinDistinct)
            return "Şifre aynı karakterlerin tekrarından oluşmasın.";
        if (CommonSet.Contains(password))
            return "Bu şifre çok yaygın, kolay tahmin edilir. Başka bir şifre seç.";
        if (!string.IsNullOrWhiteSpace(username) && username.Trim().Length >= 3 && password.Contains(username.Trim(), StringComparison.OrdinalIgnoreCase))
            return "Şifre kullanıcı adını içermesin.";
        var local = email?.Split('@')[0].Trim();
        if (!string.IsNullOrEmpty(local) && local.Length >= 3 && password.Contains(local, StringComparison.OrdinalIgnoreCase))
            return "Şifre e-posta adresinin baş kısmını içermesin.";
        return null;
    }
}
