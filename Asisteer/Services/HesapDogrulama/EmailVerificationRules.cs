using System.Security.Cryptography;
using System.Text;
using Asisteer.Data;

namespace Asisteer.Services;

/// <summary>Rozetin kime görüneceği. Gri rozet yalnızca sahibine, mavi rozet herkese.</summary>
public enum VerificationMark { Hidden, Gray, Blue }

public enum ConfirmOutcome { Ok, Mismatch, Expired, Used }

/// <summary>Doğrulama rozeti, hız sınırı ve jeton kararları. Veritabanı kullanmaz.</summary>
public static class EmailVerificationRules
{
    public const int MaxPerDay = 5;
    public static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(24);

    public static VerificationMark Mark(bool verified, bool isSelf)
        => verified ? VerificationMark.Blue : isSelf ? VerificationMark.Gray : VerificationMark.Hidden;

    /// <summary>Onaylı rozetin üzerine gelince görünen cümle.</summary>
    public static string VerifiedTip(UserRole role) => role == UserRole.Mentor
        ? "Akademisyen maili onaylanmış"
        : "Öğrenci maili onaylanmış";

    public const string GrayTip = "Kurumsal e-postanı buradan doğrulayabilirsin.";

    /// <summary>Son 24 saatte açılmış istek zamanları. Engel yoksa null.</summary>
    public static string? SendBlockReason(DateTimeOffset now, IEnumerable<DateTimeOffset> createdWithinDay)
    {
        var times = createdWithinDay as IReadOnlyCollection<DateTimeOffset> ?? createdWithinDay.ToArray();
        if (times.Any(t => now - t < Cooldown))
            return "Az önce bir doğrulama e-postası gönderildi. Bir dakika sonra tekrar dene.";
        if (times.Count >= MaxPerDay)
            return "Bugün çok fazla doğrulama e-postası istedin. Yarın tekrar dene.";
        return null;
    }

    public static ConfirmOutcome Decide(bool hashMatches, DateTimeOffset expiresAt, DateTimeOffset? consumedAt, DateTimeOffset now)
    {
        if (!hashMatches) return ConfirmOutcome.Mismatch;
        if (consumedAt is not null) return ConfirmOutcome.Used;
        if (now >= expiresAt) return ConfirmOutcome.Expired;
        return ConfirmOutcome.Ok;
    }

    public static string ConfirmMessage(ConfirmOutcome outcome) => outcome switch
    {
        ConfirmOutcome.Used => "Bu bağlantı daha önce kullanıldı. Profilinde rozet görünmüyorsa yeni bir doğrulama e-postası iste.",
        ConfirmOutcome.Expired => "Bağlantının süresi dolmuş. Profilinden yeni bir doğrulama e-postası iste.",
        _ => "Bağlantı geçersiz ya da süresi dolmuş. Profilinden yeni bir doğrulama e-postası iste.",
    };
}

/// <summary>E-postadaki bağlantının jetonu. Veritabanında yalnızca SHA-256 özeti durur.</summary>
public static class EmailVerificationTokens
{
    public static string Create()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    public static bool TryHash(string? token, out string hash)
    {
        hash = "";
        if (!IsWellFormed(token)) return false;
        hash = Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(token!))).ToLowerInvariant();
        return true;
    }

    public static bool IsWellFormed(string? token)
    {
        if (token is not { Length: 43 }) return false;
        foreach (var c in token)
        {
            if (!char.IsAsciiLetterOrDigit(c) && c is not '-' and not '_') return false;
        }

        Span<byte> buffer = stackalloc byte[32];
        return Convert.TryFromBase64Chars(ToBase64(token), buffer, out var written) && written == 32;
    }

    private static string ToBase64(string token)
    {
        var s = token.Replace('-', '+').Replace('_', '/');
        return s + "=";
    }
}
