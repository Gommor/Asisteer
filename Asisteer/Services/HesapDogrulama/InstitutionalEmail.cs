namespace Asisteer.Services;

/// <summary>
/// Profil rozeti için kabul edilen adresler: üniversite, okul ve kamu kurumu alan adları.
/// Gmail, Hotmail gibi kişisel adresler kabul edilmez. Adresin kendisine sahip olunduğu,
/// gönderilen bağlantı açılınca ayrıca kanıtlanır.
/// </summary>
public static class InstitutionalEmail
{
    public const string RejectMessage =
        "Yalnızca üniversite, okul veya kamu kurumu adresi kabul edilir. Gmail, Hotmail gibi kişisel adresler doğrulanamaz.";

    /// <summary>Alan adı bu sonlardan biriyle biterse (etiket sınırında) kurumsal sayılır.</summary>
    public static readonly string[] Suffixes =
    [
        "edu.tr", "edu", "edu.au", "edu.cn", "edu.sg", "edu.hk", "edu.tw", "edu.my", "edu.eg", "edu.br", "edu.mx", "edu.pl", "edu.sa", "edu.ua", "edu.az", "edu.kz",
        "ac.uk", "ac.jp", "ac.kr", "ac.nz", "ac.at", "ac.be", "ac.il", "ac.za", "ac.cy", "ac.in",
        "gov.tr", "gov", "gov.uk",
        "bel.tr", "pol.tr", "mil.tr", "k12.tr",
    ];

    private static readonly HashSet<string> FreeProviders = new(StringComparer.Ordinal)
    {
        "gmail.com", "googlemail.com",
        "hotmail.com", "hotmail.com.tr", "outlook.com", "outlook.com.tr", "live.com", "msn.com", "windowslive.com",
        "yahoo.com", "yahoo.com.tr", "ymail.com",
        "yandex.com", "yandex.ru", "yandex.com.tr",
        "icloud.com", "me.com", "mac.com",
        "proton.me", "protonmail.com",
        "gmx.com", "gmx.de", "aol.com", "mail.com", "inbox.com", "zoho.com",
        "mynet.com",
    };

    public static bool TryAccept(string? raw, out string email, out string? error)
    {
        email = "";
        if (!AuthService.IsValidEmail(raw))
        {
            error = "Geçerli bir e-posta adresi gir.";
            return false;
        }

        email = Canonical(Data.User.NormalizeEmail(raw!));
        var host = email[(email.LastIndexOf('@') + 1)..];
        if (!IsInstitutionalHost(host))
        {
            error = RejectMessage;
            return false;
        }

        error = null;
        return true;
    }

    /// <summary>
    /// Bir kurum adresi yalnızca bir profili doğrular. "ali+2@uni.edu.tr" ile "ali@uni.edu.tr" aynı posta kutusudur;
    /// artı etiketi atılır, böylece aynı kutu ikinci bir hesabı doğrulayamaz.
    /// </summary>
    public static string Canonical(string email)
    {
        var at = email.LastIndexOf('@');
        if (at <= 0) return email;
        var local = email[..at];
        var plus = local.IndexOf('+');
        return plus > 0 ? local[..plus] + email[at..] : email;
    }

    public static bool IsInstitutionalHost(string host)
    {
        host = host.Trim().TrimEnd('.').ToLowerInvariant();
        if (host.Length < 4 || !host.Contains('.') || host.Contains("..") || host.StartsWith('.')) return false;
        if (IsFreeProvider(host)) return false;

        foreach (var suffix in Suffixes)
        {
            if (host == suffix || host.EndsWith("." + suffix, StringComparison.Ordinal)) return true;
        }
        return false;
    }

    /// <summary>Kişisel posta sağlayıcısı, kurumsal sonek taklidiyle yazılmış olsa bile reddedilir.</summary>
    public static bool IsFreeProvider(string host)
    {
        foreach (var free in FreeProviders)
        {
            if (host == free
                || host.EndsWith("." + free, StringComparison.Ordinal)
                || host.StartsWith(free + ".", StringComparison.Ordinal)
                || host.Contains("." + free + ".", StringComparison.Ordinal))
                return true;
        }
        return false;
    }
}
