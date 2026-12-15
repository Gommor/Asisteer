using System.Text;
using System.Text.RegularExpressions;

namespace Asisteer.Services;

/// <summary>
/// İki becerinin aynı sayılıp sayılmadığı. Harf büyüklüğü ve Türkçe karakter farkı önemsizdir ("Doğal dil işleme" =
/// "dogal dil isleme"); İngilizce ve kısa yazımlar listedeki adlarına çevrilir ("machine learning", "ML" → Makine öğrenmesi).
/// Eşleşme sözcük bazlıdır: "Java" ile "JavaScript", "C" ile "C#" eşleşmez; "Python 3" ile "Python", "İngilizce C1" ile
/// "İngilizce" eşleşir (fazla sözcük yalnızca sürüm, düzey ya da "programlama" gibi dolgu sözcüğüyse).
/// "HTML / CSS" ve "Büyük veri (Spark)" gibi adlarda her seçenek ayrı denenir.
/// </summary>
public static partial class SkillMatch
{
    /// <summary>Listede olmayan kısa yazımlar. Kısa ve belirsiz olmayanlar seçildi ("CV", "AI" gibi belirsizler yok).</summary>
    private static readonly (string Alias, string Skill)[] ExtraAliases =
    [
        ("js", "JavaScript"), ("ts", "TypeScript"), ("ml", "Makine öğrenmesi"), ("dl", "Derin öğrenme"),
        ("k8s", "Kubernetes"), ("cpp", "C++"), ("c sharp", "C#"), ("csharp", "C#"), ("gcp", "Google Cloud"),
        ("amazon web services", "AWS"), ("azure", "Microsoft Azure"), ("react.js", "React"), ("vue", "Vue.js"),
        ("node", "Node.js"), ("scikit learn", "scikit-learn"), ("unreal", "Unreal Engine"), ("english", "İngilizce"),
        ("german", "Almanca"), ("french", "Fransızca"), ("spring", "Spring Boot"), ("sql server", "Microsoft SQL Server"),
    ];

    /// <summary>Bir becerinin yanına yazılınca anlamını değiştirmeyen sözcükler.</summary>
    private static readonly HashSet<string> Filler =
    [
        "programlama", "programming", "dili", "language", "framework", "kutuphanesi", "library", "temel", "ileri",
        "basic", "advanced", "intermediate", "orta", "seviye", "seviyesi", "duzey", "duzeyi", "bilgisi", "knowledge",
        "a1", "a2", "b1", "b2", "c1", "c2", "anadil",
    ];

    private static readonly Lazy<Dictionary<string, string>> Canonical = new(() =>
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (alias, skill) in CvExtractor.Aliases.Concat(ExtraAliases))
        {
            var key = Key(alias);
            if (key.Length > 0) map.TryAdd(key, Key(skill));
        }
        return map;
    });

    public static bool Matches(string a, string b)
    {
        foreach (var x in Alternatives(a))
            foreach (var y in Alternatives(b))
                if (Single(x, y)) return true;
        return false;
    }

    private static bool Single(string a, string b)
    {
        var ka = Resolve(Key(a));
        var kb = Resolve(Key(b));
        if (ka.Length == 0 || kb.Length == 0) return false;
        if (ka == kb) return true;

        var ta = ka.Split(' ');
        var tb = kb.Split(' ');
        var (shorter, longer) = ta.Length <= tb.Length ? (ta, tb) : (tb, ta);
        if (shorter.Length == longer.Length) return false;
        if (!shorter.All(longer.Contains)) return false;
        return longer.Except(shorter).All(IsFiller);
    }

    private static string Resolve(string key)
    {
        if (Canonical.Value.TryGetValue(key, out var canonical)) return canonical;
        // "Python programlama", "İngilizce C1": dolgu sözcükleri atılınca listede karşılığı varsa o kullanılır.
        var core = string.Join(' ', key.Split(' ').Where(t => !IsFiller(t)));
        return core.Length > 0 && Canonical.Value.TryGetValue(core, out var c2) ? c2 : key;
    }

    private static bool IsFiller(string token) =>
        Filler.Contains(token) || VersionRegex().IsMatch(token);

    /// <summary>"HTML / CSS" → "HTML", "CSS"; "Büyük veri (Spark)" → "Büyük veri", "Spark" ve adın kendisi.</summary>
    private static IEnumerable<string> Alternatives(string value)
    {
        var raw = (value ?? "").Trim();
        if (raw.Length == 0) yield break;
        yield return raw;
        var paren = ParenRegex().Match(raw);
        if (paren.Success)
        {
            yield return ParenRegex().Replace(raw, " ").Trim();
            yield return paren.Groups[1].Value.Trim();
        }
        if (raw.Contains(" / ", StringComparison.Ordinal))
            foreach (var part in raw.Split(" / ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                yield return part;
    }

    /// <summary>Küçük harf, Türkçe harfler ASCII; "+", "#" ve "." korunur (C++, C#, Node.js). Sözcükler tek boşlukla.</summary>
    internal static string Key(string value)
    {
        var lower = TextUtil.Lower(value ?? "");
        var sb = new StringBuilder(lower.Length);
        foreach (var ch in lower)
        {
            var c = ch switch
            {
                'ç' => 'c', 'ğ' => 'g', 'ı' => 'i', 'ö' => 'o', 'ş' => 's', 'ü' => 'u', 'â' => 'a', 'î' => 'i', 'û' => 'u',
                '̇' => '\0',
                _ => ch,
            };
            if (c == '\0') continue;
            sb.Append(char.IsLetterOrDigit(c) || c is '+' or '#' or '.' ? c : ' ');
        }
        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(t => t.Trim('.')).Where(t => t.Length > 0));
    }

    [GeneratedRegex(@"\(([^)]{1,40})\)")]
    private static partial Regex ParenRegex();

    [GeneratedRegex(@"^(v?\d+(\.\d+)*|\d+x)$")]
    private static partial Regex VersionRegex();
}
