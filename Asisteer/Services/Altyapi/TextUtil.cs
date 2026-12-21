using System.Text;
using System.Text.RegularExpressions;
using Asisteer.Data;

namespace Asisteer.Services;

public static partial class TextUtil
{
    /// <summary>
    /// Küçük harfe çevirir. Türkçeye özgü harf (ç, ğ, ı, İ, ö, ş, ü) içeren sözcük Türkçe kuralıyla (I → ı),
    /// içermeyen sözcük dilden bağımsız kuralla (I → i) çevrilir: "Image Analysis" → "image analysis", "IŞIK" → "ışık".
    /// </summary>
    public static string Lower(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        return WordRegex().Replace(text, m => m.Value.IndexOfAny(TurkishLetters) >= 0
            ? m.Value.ToLower(Catalog.Tr)
            : m.Value.ToLowerInvariant());
    }

    private static readonly char[] TurkishLetters = ['ç', 'ğ', 'ı', 'ö', 'ş', 'ü', 'Ç', 'Ğ', 'İ', 'Ö', 'Ş', 'Ü'];

    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex WordRegex();

    /// <summary>Virgül ya da satır sonuyla ayrılmış etiketleri temizler: küçük harf (Lower), tekrarsız, en fazla 40 karakter.</summary>
    public static List<string> ParseTags(string? input, int max = 20)
    {
        if (string.IsNullOrWhiteSpace(input)) return [];
        return input.Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries)
            .Select(t => Lower(WhitespaceRegex().Replace(t.Trim(), " ")))
            .Where(t => t.Length is >= 2 and <= 40)
            .Distinct()
            .Take(max)
            .ToList();
    }

    public static string JoinTags(IEnumerable<string> tags) => string.Join(", ", tags);

    /// <summary>https adresi. Şema yoksa https eklenir. githubOnly ise host github.com olmalı.</summary>
    public static bool TryHttpsUrl(string raw, out string url, bool githubOnly = false)
    {
        url = "";
        var t = raw.Trim();
        if (!t.Contains("://", StringComparison.Ordinal)) t = "https://" + t;
        if (!Uri.TryCreate(t, UriKind.Absolute, out var uri)) return false;
        if (uri.Scheme != Uri.UriSchemeHttps || string.IsNullOrEmpty(uri.Host) || !uri.Host.Contains('.')) return false;
        if (githubOnly
            && !uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase)
            && !uri.Host.Equals("www.github.com", StringComparison.OrdinalIgnoreCase))
            return false;
        url = uri.GetComponents(UriComponents.AbsoluteUri, UriFormat.UriEscaped);
        return url.Length <= 300;
    }

    /// <summary>Satır başına bir https adresi. En fazla 5. Saklanan metin satır sonuyla ayrılır.</summary>
    public static bool TryLinkList(string raw, out string stored, out string error)
    {
        stored = "";
        var lines = raw.Split('\n', '\r').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        if (lines.Count > 5)
        {
            error = "En fazla 5 bağlantı yaz.";
            return false;
        }
        var urls = new List<string>();
        foreach (var line in lines)
        {
            if (!TryHttpsUrl(line, out var url))
            {
                error = "Her satıra bir adres yaz (https://...).";
                return false;
            }
            urls.Add(url);
        }
        stored = string.Join('\n', urls);
        if (stored.Length > 1000)
        {
            error = "Bağlantılar çok uzun.";
            return false;
        }
        error = "";
        return true;
    }

    public static string NormalizeCity(string? city) => Lower((city ?? "").Trim());

    public static string Slugify(string title)
    {
        var map = new Dictionary<char, char>
        {
            ['ç'] = 'c', ['ğ'] = 'g', ['ı'] = 'i', ['ö'] = 'o', ['ş'] = 's', ['ü'] = 'u',
            // Şapkalı harfler (zekâ, hâlâ, millî) düşmesin; adres yalnızca yayında bir kez üretilir, eskiler değişmez.
            ['â'] = 'a', ['î'] = 'i', ['û'] = 'u',
        };
        var sb = new StringBuilder();
        foreach (var ch in title.ToLower(Catalog.Tr))
        {
            var c = map.TryGetValue(ch, out var m) ? m : ch;
            if (c is >= 'a' and <= 'z' or >= '0' and <= '9') sb.Append(c);
            else if (sb.Length > 0 && sb[^1] != '-') sb.Append('-');
        }
        var slug = sb.ToString().Trim('-');
        if (slug.Length > 60) slug = slug[..60].Trim('-');
        return slug.Length == 0 ? "ilan" : slug;
    }

    /// <summary>Eşleştirmede metin örtüşmesi için anlamlı sözcükler (4 harf ve üstü).</summary>
    public static HashSet<string> Tokens(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];
        return TokenRegex().Matches(Lower(text))
            .Select(m => m.Value)
            .Where(t => t.Length >= 4 && !StopWords.Contains(t))
            .ToHashSet();
    }

    private static readonly HashSet<string> StopWords = new(
    [
        "için", "gibi", "olan", "olarak", "daha", "veya", "ile", "ancak", "çok", "kadar", "üzerinde", "üzerine",
        "proje", "projede", "projesi", "çalışma", "çalışmak", "istiyorum", "yapmak", "ilgili", "bilgi", "konusunda",
        "sahip", "arayan", "arıyoruz", "bunun", "olması", "olan", "ayrıca", "sonra", "önce",
        // İngilizce dolgu sözcükleri: İngilizce yazılmış profil ve ilanlar bunlarla puan kazanmasın.
        "that", "this", "with", "from", "have", "will", "would", "could", "should", "your", "their", "they", "them",
        "these", "those", "there", "which", "what", "when", "where", "while", "about", "into", "also", "been", "being",
        "more", "most", "such", "than", "then", "very", "some", "other", "only", "each", "both", "over", "under", "after",
        "before", "using", "used", "based", "able", "like", "make", "made", "help", "want", "need", "looking", "interested",
        "student", "students", "project", "projects", "work", "working", "experience", "knowledge", "skills", "including",
    ]);

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex TokenRegex();
}
