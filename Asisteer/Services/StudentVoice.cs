using System.Text.RegularExpressions;

namespace Asisteer.Services;

/// <summary>
/// Kısa tanıtımı öğrencinin ağzından kurar. Model metni birinci kişiyse ve CV'de geçiyorsa o kalır.
/// Üçüncü kişi ya da belgede olmayan bir kelime varsa tanıtım yalnızca doğrulanmış okul, bölüm ve becerilerden yazılır.
/// </summary>
public static partial class StudentVoice
{
    public static string Intro(string? university, string? department, IReadOnlyList<string>? skills, string? modelGoal, string? cvText)
    {
        var goal = (modelGoal ?? "").Trim();
        if (goal.Length >= 20 && IsFirstPerson(goal) && (string.IsNullOrWhiteSpace(cvText) || Grounded(goal, cvText)))
            return goal;

        return Compose(university, department, skills ?? []);
    }

    private static bool IsFirstPerson(string text) => FirstPersonRegex().IsMatch(PromptGuard.Fold(text));

    private static bool Grounded(string goal, string cvText)
    {
        var grounding = new Grounding([cvText]);
        foreach (Match match in TokenRegex().Matches(PromptGuard.Fold(goal)))
        {
            var token = match.Value;
            if (token.Length < 3 || Glue.Contains(token)) continue;
            if (!grounding.Supports(token)) return false;
        }
        return true;
    }

    private static string Compose(string? university, string? department, IReadOnlyList<string> skills)
    {
        var parts = new List<string>();
        var school = string.Join(' ', new[] { university, department }.Where(s => !string.IsNullOrWhiteSpace(s))).Trim();
        if (school.Length >= 2) parts.Add(school + " öğrencisiyim.");

        var areas = Join(skills);
        if (areas.Length >= 2) parts.Add(areas + " alanlarında çalışmaktayım.");
        return string.Join(' ', parts);
    }

    private static string Join(IReadOnlyList<string> skills)
    {
        var items = skills.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).Take(8).ToList();
        if (items.Count == 0) return "";
        if (items.Count == 1) return items[0];
        return string.Join(", ", items.Take(items.Count - 1)) + " ve " + items[^1];
    }

    private static readonly HashSet<string> Glue = new(StringComparer.Ordinal)
    {
        "ile", "icin", "uzerinde", "uzerine", "olarak", "daha", "once", "sonra", "gibi", "olan",
        "bunu", "buna", "bir", "hem", "veya", "ama", "ancak", "ayrica", "icinde", "hakkinda", "ilgili",
        "ben", "benim", "var", "yok", "cok", "her",
        "alan", "alanda", "alanlarda", "alanlarinda",
        "proje", "projede", "projeler", "projelerde", "projelerimde", "projesi", "projesinde",
        "ders", "dersler", "derslerde", "derslerinde",
        "ogrenci", "ogrencisiyim", "ogrenciyim",
        "calismaktayim", "calisiyorum", "calismak", "istiyorum", "yapmak", "yaptim", "aldim", "yazdim",
        "gelistirdim", "ilgileniyorum", "ogreniyorum", "kullaniyorum", "biliyorum", "tamamladim", "bitirdim",
        "deneyim", "deneyimim", "sirasinda", "boyunca", "kapsaminda", "birlikte", "kendi", "kendimi",
    };

    [GeneratedRegex(@"\b(?:ogrencisiyim|ogrenciyim|calismaktayim|calisiyorum|istiyorum|yaptim|ilgileniyorum|gelistirdim|ogreniyorum|kullaniyorum|biliyorum|yazdim|aldim|tamamladim|bitirdim)\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex FirstPersonRegex();

    [GeneratedRegex(@"[a-z0-9+#]+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TokenRegex();
}
