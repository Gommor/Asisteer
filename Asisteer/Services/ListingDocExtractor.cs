using System.Text.RegularExpressions;
using Asisteer.Data;

namespace Asisteer.Services;

/// <summary>
/// Yapay zekâ onayı yokken proje belgesini yerelde okur ve ilan sihirbazının alanlarına öneri çıkarır: başlık,
/// açıklama, beceriler, beklenen çıktı, çalışma şekli, il, süre, haftalık saat, kontenjan, aday düzeyleri,
/// bölümler ve ücret. Belgede açıkça yazmayan alan boş kalır. Açıklamadan kişisel iletişim bilgileri çıkarılır.
/// </summary>
public static partial class ListingDocExtractor
{
    private static readonly string[] TitleLabels = ["proje adi", "proje basligi", "proje", "baslik", "ilan basligi", "project title", "title"];
    private static readonly string[] SkillLabels = ["aranan beceriler", "beceriler", "gerekli beceriler", "aranan nitelikler", "gereken beceriler", "required skills", "skills"];
    private static readonly string[] ContactLabels = ["iletisim", "e-posta", "eposta", "telefon", "tel", "contact", "email"];

    public static ListingSuggestion Extract(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return new ListingSuggestion();
        var sanitized = PromptGuard.Sanitize(text, PdfText.MaxChars).Text;
        var lines = sanitized.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var folded = PromptGuard.Fold(sanitized);

        // Açıklama: iletişim satırları dışındaki metin; kişisel veri ve HTML temizlenir.
        var bodyLines = lines.Where(l => !ContactLabels.Contains(Head(l))).ToList();
        var report = new OutputReport();
        var description = LlmOutputGuard.CleanOutput(string.Join('\n', bodyLines), report, known: null, LlmOutputGuard.ListingDescriptionMax);
        if (description.Length < LlmOutputGuard.ListingDescriptionMin) description = "";

        var compensation = FindCompensation(lines, folded, out var note);

        return new ListingSuggestion
        {
            Title = FindTitle(lines),
            Description = description,
            Skills = FindSkills(lines, text),
            OutputType = FindOutputType(folded),
            WorkMode = FindWorkMode(folded),
            City = FindCity(folded),
            DurationWeeks = FindWeeks(folded),
            HoursPerWeek = FindHours(folded),
            Capacity = FindCapacity(folded),
            Levels = FindLevels(folded),
            DepartmentIds = FindDepartments(lines),
            Compensation = compensation,
            CompensationNote = note,
        };
    }

    private static string Head(string line)
    {
        var colon = line.IndexOf(':');
        return colon > 0 ? PromptGuard.Fold(line[..colon]).Trim(' ', '.', '-') : "";
    }

    private static string FindTitle(string[] lines)
    {
        foreach (var line in lines.Take(15))
        {
            if (TitleLabels.Contains(Head(line)))
            {
                var value = line[(line.IndexOf(':') + 1)..].Trim();
                if (value.Length is >= 5 and <= 120) return value;
            }
        }
        var first = lines.FirstOrDefault(l => l.Length is >= 5 and <= 120 && !l.Contains('@') && !l.Contains("http", StringComparison.OrdinalIgnoreCase));
        return first ?? "";
    }

    private static IReadOnlyList<string> FindSkills(string[] lines, string text)
    {
        var skills = new List<string>();
        foreach (var line in lines)
        {
            if (!SkillLabels.Contains(Head(line))) continue;
            skills.AddRange(line[(line.IndexOf(':') + 1)..]
                .Split([',', ';', '•', '·', '|', '/'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => s.Trim(' ', '.', '-'))
                .Where(s => s.Length is >= 1 and <= 40));
            break;
        }
        // Etiketli satır yoksa ya da azsa, metinde geçen bilinen beceriler eklenir.
        foreach (var s in CvExtractor.Extract(text).Skills)
            if (!skills.Any(x => string.Equals(x, s, StringComparison.OrdinalIgnoreCase))) skills.Add(s);
        return skills.Take(20).ToList();
    }

    private static OutputType? FindOutputType(string f)
    {
        if (Has(f, @"bildiri|makale|yayin|konferans|dergi|publication|paper")) return OutputType.Publication;
        if (Has(f, @"\btez(?:i|ini)?\b|thesis")) return OutputType.Thesis;
        if (Has(f, @"saha calismasi|saha arastirmasi|field ?work")) return OutputType.Field;
        if (Has(f, @"veri seti|veri toplama|dataset")) return OutputType.Data;
        return null;
    }

    private static WorkMode? FindWorkMode(string f)
    {
        if (Has(f, @"hibrit|hybrid")) return WorkMode.Hybrid;
        var remote = Has(f, @"uzaktan|cevrim ?ici|online|remote");
        var onsite = Has(f, @"yerinde|laboratuvarda|sahada|ofiste|kampuste|on[- ]?site");
        if (remote && onsite) return WorkMode.Hybrid;
        if (remote) return WorkMode.Remote;
        if (onsite) return WorkMode.OnSite;
        return null;
    }

    private static string FindCity(string f)
    {
        foreach (var c in Catalog.Cities.OrderByDescending(c => c.Length))
            if (Regex.IsMatch(f, @"(?<![a-z])" + Regex.Escape(PromptGuard.Fold(c)) + @"(?![a-z])", RegexOptions.CultureInvariant))
                return c;
        return "";
    }

    private static int FindWeeks(string f)
    {
        var m = Regex.Match(f, @"(?<![0-9])(\d{1,3})\s*(?:hafta|week)", RegexOptions.CultureInvariant);
        if (m.Success && Num(m) is var w and >= 1 and <= 104 && !Regex.IsMatch(f[Math.Max(0, m.Index - 12)..m.Index], @"haftada|haftalik")) return w;
        m = Regex.Match(f, @"(?<![0-9])(\d{1,2})\s*(?:ay|aylik|months?)(?![a-z])", RegexOptions.CultureInvariant);
        if (m.Success && Num(m) * 4 is var mw and >= 1 and <= 104) return mw;
        m = Regex.Match(f, @"(?<![0-9])(\d)\s*(?:yil|yillik|years?)(?![a-z])", RegexOptions.CultureInvariant);
        if (m.Success && Num(m) * 52 is var yw and >= 1 and <= 104) return yw;
        return 0;
    }

    private static int FindHours(string f)
    {
        foreach (var p in new[]
        {
            @"haftada\s*(\d{1,2})\s*saat",
            @"haftalik[^0-9\n]{0,25}(\d{1,2})\s*saat",
            @"(\d{1,2})\s*saat\s*/\s*hafta",
            @"(\d{1,2})\s*(?:hours?|hrs?)\s*(?:per|a|/|each)\s*week",
            @"(\d{1,2})\s*(?:hours?|hrs?)\s*weekly",
            @"weekly[^0-9\n]{0,25}(\d{1,2})\s*(?:hours?|hrs?)",
        })
        {
            var m = Regex.Match(f, p, RegexOptions.CultureInvariant);
            if (m.Success && Num(m) is var h and >= 1 and <= 60) return h;
        }
        return 0;
    }

    private static int FindCapacity(string f)
    {
        foreach (var p in new[]
        {
            @"kontenjan[^0-9\n]{0,15}(\d{1,3})",
            @"(\d{1,3})\s*(?:ogrenci|kisi|aday|stajyer)\s*(?:alinacak|aranmakta|araniyor|alinacaktir|kabul)",
            @"(\d{1,3})\s*(?:students?|positions?)",
        })
        {
            var m = Regex.Match(f, p, RegexOptions.CultureInvariant);
            if (m.Success && Num(m) is var c and >= 1 and <= 100) return c;
        }
        return 0;
    }

    /// <summary>Düzey kelimeleri ("lisans öğrencileri", "yüksek lisans", "doktora") ve "mezun" ifadesiyle aday düzeyi.</summary>
    private static IReadOnlyList<string> FindLevels(string f)
    {
        var stages = new List<Stage>();
        if (Has(f, @"on ?lisans|associate")) stages.Add(Stage.Associate);
        if (Has(f, @"(?<!on )(?<!onlisans)(?<!yuksek )\blisans (?:ogrenci|mezun|duzey|seviye)|undergraduate|bachelor")) stages.Add(Stage.Undergraduate);
        if (Has(f, @"yuksek lisans (?:ogrenci|mezun|duzey|seviye)|master'?s? (?:student|degree)")) stages.Add(Stage.Masters);
        if (Has(f, @"doktora (?:ogrenci|aday|duzey|seviye)|phd (?:student|candidate)")) stages.Add(Stage.PhD);
        if (stages.Count == 0) return [];
        var graduate = Has(f, @"mezun|(?<!under)graduate[ds]?\b");
        var student = Has(f, @"ogrenci|student") || !graduate;
        var keys = new List<string>();
        foreach (var s in stages)
        {
            if (student) keys.Add(Labels.LevelKey(s, StudyStatus.Student));
            if (graduate) keys.Add(Labels.LevelKey(s, StudyStatus.Graduate));
        }
        return keys;
    }

    /// <summary>
    /// Bölümler yalnızca adaylardan söz eden satırlarda aranır ("İletişim:" satırı İletişim bölümü sayılmaz) ve
    /// kelime sınırıyla eşlenir ("araç fiziği" Fizik bölümü sayılmaz).
    /// </summary>
    private static IReadOnlyList<int> FindDepartments(string[] lines)
    {
        var ids = new List<int>();
        var text = string.Join('\n', lines
            .Where(l => !ContactLabels.Contains(Head(l)))
            .Select(PromptGuard.Fold)
            .Where(l => Has(l, @"bolum|basvur|aday|ogrenci|mezun|department|students?|applicants?"))).Replace('-', ' ');
        foreach (var d in Catalog.Departments.OrderByDescending(d => d.Name.Length))
        {
            var name = PromptGuard.Fold(d.Name).Replace('-', ' ');
            if (name.Length < 5) continue;
            if (Regex.IsMatch(text, @"(?<![a-z])" + Regex.Escape(name) + @"(?![a-z])", RegexOptions.CultureInvariant) && !ids.Contains(d.Id)) ids.Add(d.Id);
            if (ids.Count >= 10) break;
        }
        // İngilizce bölüm adları ("Computer Engineering students") aynı satırlarda aranır.
        var plain = " " + string.Join(" \n ", text.Split('\n').Select(Catalog.FoldPlain)) + " ";
        foreach (var (tr, names) in Catalog.DepartmentEnglishNames.OrderByDescending(x => x.Value.Max(n => n.Length)))
        {
            if (ids.Count >= 10) break;
            var d = Catalog.Departments.FirstOrDefault(x => x.Name == tr);
            if (d is null || ids.Contains(d.Id)) continue;
            if (names.Any(n => n.Length >= 5 && EnglishDepartmentMentioned(plain, n))) ids.Add(d.Id);
        }
        return ids;
    }

    /// <summary>
    /// Birden çok sözcüklü ad ("computer engineering") metinde geçmesi yeterli. Tek sözcüklü ad ("physics", "architecture")
    /// yalnızca bölüm ya da öğrenciyle birlikte yazılmışsa sayılır: "software architecture" Mimarlık bölümü değildir.
    /// </summary>
    private static bool EnglishDepartmentMentioned(string plain, string name)
    {
        if (name.Contains(' ')) return plain.Contains(" " + name + " ", StringComparison.Ordinal);
        var n = Regex.Escape(name);
        return Regex.IsMatch(plain,
            $@"(?:department|faculty|school|students?|graduates?|majors?|degree|background) (?:of |in )?{n}\b|\b{n} (?:department|students?|graduates?|majors?|degree|background)",
            RegexOptions.CultureInvariant);
    }

    private static Compensation? FindCompensation(string[] lines, string f, out string note)
    {
        note = "";
        if (Has(f, @"gonullu|ucretsiz|ucret odenmeyecek|volunteer|unpaid")) return Compensation.Volunteer;
        if (!Has(f, @"\bburs|ucret|maas|odeme|\btl\b|₺|stipend|salary")) return null;
        var line = lines.FirstOrDefault(l => Has(PromptGuard.Fold(l), @"\bburs|ucret|maas|odeme|\btl\b|₺|stipend|salary") && !l.Contains('@'));
        if (line is not null)
        {
            var colon = line.IndexOf(':');
            note = (colon > 0 && Head(line) is "ucret" or "burs" or "odeme" ? line[(colon + 1)..] : line).Trim();
            if (note.Length > 300) note = note[..300].Trim();
        }
        return Compensation.Paid;
    }

    private static bool Has(string f, string pattern) => Regex.IsMatch(f, pattern, RegexOptions.CultureInvariant);

    private static int Num(Match m) => int.TryParse(m.Groups[1].Value, out var n) ? n : 0;
}
