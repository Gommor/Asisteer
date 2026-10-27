using System.Text;
using System.Text.RegularExpressions;
using Asisteer.Data;

namespace Asisteer.Services;

public static partial class TextUtil
{
    /// <summary>Virgül ya da satır sonuyla ayrılmış etiketleri temizler: küçük harf (tr), tekrarsız, en fazla 40 karakter.</summary>
    public static List<string> ParseTags(string? input, int max = 20)
    {
        if (string.IsNullOrWhiteSpace(input)) return [];
        return input.Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries)
            .Select(t => WhitespaceRegex().Replace(t.Trim(), " ").ToLower(Catalog.Tr))
            .Where(t => t.Length is >= 2 and <= 40)
            .Distinct()
            .Take(max)
            .ToList();
    }

    public static string JoinTags(IEnumerable<string> tags) => string.Join(", ", tags);

    public static string NormalizeCity(string? city) => (city ?? "").Trim().ToLower(Catalog.Tr);

    public static string Slugify(string title)
    {
        var map = new Dictionary<char, char>
        {
            ['ç'] = 'c', ['ğ'] = 'g', ['ı'] = 'i', ['ö'] = 'o', ['ş'] = 's', ['ü'] = 'u',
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
        return TokenRegex().Matches(text.ToLower(Catalog.Tr))
            .Select(m => m.Value)
            .Where(t => t.Length >= 4 && !StopWords.Contains(t))
            .ToHashSet();
    }

    private static readonly HashSet<string> StopWords = new(
    [
        "için", "gibi", "olan", "olarak", "daha", "veya", "ile", "ancak", "çok", "kadar", "üzerinde", "üzerine",
        "proje", "projede", "projesi", "çalışma", "çalışmak", "istiyorum", "yapmak", "ilgili", "bilgi", "konusunda",
        "sahip", "arayan", "arıyoruz", "bunun", "olması", "olan", "ayrıca", "sonra", "önce",
    ]);

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex TokenRegex();
}
