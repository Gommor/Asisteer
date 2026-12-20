using System.Text.RegularExpressions;
using Asisteer.Data;

namespace Asisteer.Services;

/// <summary>
/// Yerel (Gemini'siz) CV okumada projeler, sertifikalar ve diller. Yalnızca başlığı belli bölümlerden okunur
/// ("Projects / Projeler", "Certificates / Sertifikalar", "Languages / Diller"); bölüm yoksa boş döner.
/// Her madde bir satırdır: "Ad (2024): açıklama", "Ad, Kurum (2023)", "English (B2)".
/// </summary>
public static partial class CvExtractor
{
    private static readonly string[] ProjectHeads = ["projects", "projeler", "projelerim", "academic projects", "akademik projeler"];
    private static readonly string[] CertificationHeads = ["certificates", "certifications", "sertifikalar", "kurslar", "courses", "sertifikalar ve kurslar", "licenses & certifications"];
    private static readonly string[] LanguageHeads = ["languages", "diller", "yabanci diller", "yabanci dil", "language skills"];

    private static readonly (string[] Words, string Name)[] LanguageWords =
    [
        (["turkish", "turkce"], "Türkçe"), (["english", "ingilizce"], "İngilizce"), (["german", "almanca", "deutsch"], "Almanca"),
        (["french", "fransizca"], "Fransızca"), (["spanish", "ispanyolca"], "İspanyolca"), (["italian", "italyanca"], "İtalyanca"),
        (["russian", "rusca"], "Rusça"), (["arabic", "arapca"], "Arapça"), (["persian", "farsca", "farsi"], "Farsça"),
        (["kurdish", "kurtce"], "Kürtçe"), (["japanese", "japonca"], "Japonca"), (["chinese", "cince", "mandarin"], "Çince"),
        (["korean", "korece"], "Korece"), (["greek", "yunanca"], "Yunanca"), (["bulgarian", "bulgarca"], "Bulgarca"),
    ];

    /// <summary>Başlığı verilen bölümün satırları (en fazla 12), başka bir bölüm başlığına kadar.</summary>
    private static List<string> SectionLines(string[] lines, string[] heads)
    {
        var all = SkillSectionHeads.Concat(OtherSectionHeads).Concat(ProjectHeads).Concat(CertificationHeads).Concat(LanguageHeads).ToHashSet();
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            var colon = line.IndexOf(':');
            if (!heads.Contains(Catalog.FoldPlain(colon > 0 ? line[..colon] : line))) continue;
            var result = new List<string>();
            if (colon > 0 && colon < line.Length - 1) result.Add(line[(colon + 1)..].Trim());
            for (var j = i + 1; j < lines.Length && result.Count < 12; j++)
            {
                var next = lines[j].Trim();
                if (next.Length == 0) continue;
                var nc = next.IndexOf(':');
                if (all.Contains(Catalog.FoldPlain(nc > 0 ? next[..nc] : next))) break;
                result.Add(next);
            }
            return result;
        }
        return [];
    }

    private static string Bullet(string line) => line.TrimStart('-', '•', '*', '·', '–', ' ', '\t').Trim();

    [GeneratedRegex(@"\((?:[^()]*?)((?:19|20)\d{2})(?:[^()]*?)\)|[,–-]\s*((?:19|20)\d{2})\s*$")]
    private static partial Regex YearInLineRegex();

    private static int? YearIn(string line)
    {
        var m = YearInLineRegex().Match(line);
        if (!m.Success) return null;
        var y = int.Parse(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value);
        return y >= 1950 && y <= DateTime.UtcNow.Year ? y : null;
    }

    private static string WithoutYear(string s) => YearInLineRegex().Replace(s, "").Trim(' ', ',', '-', '–');

    internal static IReadOnlyList<ProjectEntry> ExtractProjects(string text)
    {
        var list = new List<ProjectEntry>();
        foreach (var raw in SectionLines(text.Split('\n'), ProjectHeads))
        {
            var line = Bullet(raw);
            if (line.Length < 4) continue;
            var colon = line.IndexOf(':');
            var head = colon > 0 ? line[..colon] : line;
            var title = WithoutYear(head);
            if (title.Length is < 3 or > ProjectEntry.MaxTitle) continue;
            var summary = colon > 0 ? line[(colon + 1)..].Trim() : null;
            list.Add(new ProjectEntry
            {
                Title = title,
                Summary = string.IsNullOrWhiteSpace(summary) ? null : summary.Length <= ProjectEntry.MaxSummary ? summary : summary[..ProjectEntry.MaxSummary],
                Skills = ExtractSkills(line).Take(ProjectEntry.MaxSkills).ToList(),
                Year = YearIn(head),
            });
            if (list.Count >= ProjectEntry.MaxEntries) break;
        }
        return list;
    }

    internal static IReadOnlyList<CertificationEntry> ExtractCertifications(string text)
    {
        var list = new List<CertificationEntry>();
        foreach (var raw in SectionLines(text.Split('\n'), CertificationHeads))
        {
            var line = Bullet(raw);
            var year = YearIn(line);
            var body = WithoutYear(line);
            var comma = body.LastIndexOf(',');
            var name = (comma > 0 ? body[..comma] : body).Trim();
            var issuer = comma > 0 ? body[(comma + 1)..].Trim() : null;
            if (name.Length is < 3 or > CertificationEntry.MaxText) continue;
            list.Add(new CertificationEntry
            {
                Name = name,
                Issuer = string.IsNullOrWhiteSpace(issuer) || issuer.Length > CertificationEntry.MaxText ? null : issuer,
                Year = year,
                Skill = ExtractSkills(name).FirstOrDefault(),
            });
            if (list.Count >= CertificationEntry.MaxEntries) break;
        }
        return list;
    }

    [GeneratedRegex(@"\b(A1|A2|B1|B2|C1|C2)\b|\b(native|anadil|ana dil|mother tongue)\b", RegexOptions.IgnoreCase)]
    private static partial Regex LevelRegex();

    internal static IReadOnlyList<LanguageEntry> ExtractLanguages(string text)
    {
        var list = new List<LanguageEntry>();
        var section = SectionLines(text.Split('\n'), LanguageHeads);
        // "English (B2), Turkish (native)" tek satırda da olabilir: virgülle parçala.
        foreach (var part in section.SelectMany(l => l.Split([',', ';', '|', '•'], StringSplitOptions.RemoveEmptyEntries)))
        {
            var folded = " " + Catalog.FoldPlain(part) + " ";
            var hit = LanguageWords.FirstOrDefault(x => x.Words.Any(w => folded.Contains(" " + w + " ", StringComparison.Ordinal) || folded.Contains(" " + w + "(", StringComparison.Ordinal)));
            if (hit.Name is null || list.Any(x => x.Name == hit.Name)) continue;
            var m = LevelRegex().Match(part);
            var level = !m.Success ? "" : m.Groups[1].Success ? m.Groups[1].Value.ToUpperInvariant() : "Anadil";
            list.Add(new LanguageEntry { Name = hit.Name, Level = level });
            if (list.Count >= LanguageEntry.MaxEntries) break;
        }
        return list;
    }
}
