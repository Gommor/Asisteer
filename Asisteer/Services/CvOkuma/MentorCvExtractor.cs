using System.Text.RegularExpressions;
using Asisteer.Data;

namespace Asisteer.Services;

/// <summary>Akademisyen özgeçmişinden model kullanılmadan çıkarılan profil bilgileri. Boş alan "belgede bulunamadı" demektir.</summary>
public sealed record MentorLocalExtraction(
    string FullName,
    string Title,
    string Institution,
    InstitutionType? InstitutionType,
    string Department,
    string City,
    IReadOnlyList<string> Fields,
    string About,
    IReadOnlyList<string> Links)
{
    /// <summary>Eğitim kayıtları (birden çok üniversite olabilir).</summary>
    public IReadOnlyList<EducationEntry> Education { get; init; } = [];

    /// <summary>Deneyim kayıtları: çalıştığı yerler ve zaman aralıkları.</summary>
    public IReadOnlyList<ExperienceEntry> Experience { get; init; } = [];

    public int FilledCount =>
        (FullName.Length > 0 ? 1 : 0) + (Title.Length > 0 ? 1 : 0) + (Institution.Length > 0 ? 1 : 0)
        + (Department.Length > 0 ? 1 : 0) + (City.Length > 0 ? 1 : 0) + (Fields.Count > 0 ? 1 : 0)
        + (About.Length > 0 ? 1 : 0) + (Links.Count > 0 ? 1 : 0) + (Education.Count > 0 ? 1 : 0) + (Experience.Count > 0 ? 1 : 0);
}

/// <summary>
/// Yapay zekâ onayı yokken akademisyen özgeçmişini yerelde okur: ad, unvan, kurum ve tipi, bölüm, il, çalışma
/// alanları, kısa tanıtım ve bağlantılar. Kurallar Türkçe ve İngilizce özgeçmişlerdeki yaygın düzene göredir;
/// bulunamayan alan boş kalır, kullanıcı formda düzeltir. Telefon, e-posta, adres ve doğum bilgisi tanıtıma yazılmaz.
/// </summary>
public static partial class MentorCvExtractor
{
    private const int MaxFields = 12;
    private const int AboutMax = 1500;

    private static readonly (string Pattern, string Title)[] EnglishTitles =
    [
        (@"\bassoc(?:iate)?\.?\s*prof(?:essor)?\.?(?:\s*dr\.?)?", "Doç. Dr."),
        (@"\bass(?:istant|t)\.?\s*prof(?:essor)?\.?(?:\s*dr\.?)?", "Dr. Öğr. Üyesi"),
        (@"\bprof(?:essor)?\.?\s*dr\.?", "Prof. Dr."),
        (@"\bresearch\s+assistant\b", "Arş. Gör."),
        (@"\blecturer\b", "Öğr. Gör."),
        (@"\bpostdoc(?:toral)?\b", "Postdoktora araştırmacısı"),
    ];

    private static readonly string[] FieldLabels =
    [
        "arastirma alanlari", "arastirma alanlarim", "calisma alanlari", "calisma alanlarim", "uzmanlik alanlari",
        "uzmanlik alanlarim", "ilgi alanlari", "ilgi alanlarim", "akademik ilgi alanlari", "arastirma konulari",
        "research interests", "research areas", "areas of expertise", "research fields", "fields of interest",
    ];

    private static readonly string[] AboutLabels =
    [
        "hakkimda", "hakkinda", "kisa tanitim", "tanitim", "ozet", "profil", "biyografi", "ozgecmis ozeti",
        "about me", "about", "summary", "profile", "biography", "research profile", "professional summary",
        "research statement", "executive summary", "personal statement", "akademik profil", "arastirma profili",
    ];

    private static readonly string[] ProjectLabels =
    [
        "projeler", "yurutulen projeler", "projelerim", "arastirma projeleri", "proje deneyimi", "projects", "research projects",
    ];

    private static readonly string[] AdvisingLabels =
    [
        "danismanlik", "tez danismanligi", "yonetilen tezler", "danismanlik yapilan tezler", "supervision", "advising",
    ];

    /// <summary>Bir sonraki başlığa kadar olan bölüm başlıkları; bölüm metni bu başlıklardan birinde biter.</summary>
    private static readonly string[] SectionHeads =
    [
        .. FieldLabels, .. AboutLabels, .. ProjectLabels, .. AdvisingLabels,
        "egitim", "egitim bilgileri", "akademik unvanlar", "yayinlar", "makaleler", "bildiriler", "kitaplar",
        "dersler", "verdigi dersler", "odul", "oduller", "iletisim", "deneyim", "is deneyimi", "idari gorevler",
        "uyelikler", "sertifikalar", "beceriler", "yabanci dil", "diller",
        "education", "publications", "courses", "teaching", "awards", "contact", "experience", "skills", "languages",
        "academic experience", "industry experience", "professional experience", "work experience", "teaching experience",
        "research grants", "grants", "research grants funding secured", "awards honours", "awards and honours", "patents",
        "invited talks", "volunteer activities", "references", "akademik deneyim", "projeler ve fonlar", "patentler",
    ];

    private static readonly string[] InstitutionWords =
    [
        "universitesi", "universite", "university", "enstitusu", "institute", "tubitak", "arastirma merkezi",
        "research center", "bakanligi", "baskanligi", "kurumu", "a.s.", "ltd",
    ];

    private static readonly string[] DepartmentWords =
    [
        "bolumu", "bolum", "anabilim dali", "department", "dept.", "programi", "fakultesi",
    ];

    public static MentorLocalExtraction Extract(string? text, IEnumerable<string>? links = null)
    {
        var linkPick = CvLinks.From(text, links);
        var allLinks = new List<string>(CvLinks.AcademicIdLinks(text));
        if (linkPick.GithubUrl.Length > 0) allLinks.Add(linkPick.GithubUrl);
        allLinks.AddRange(linkPick.OtherLinks);
        var linkList = allLinks.Distinct(StringComparer.OrdinalIgnoreCase).Take(5).ToList();

        if (string.IsNullOrWhiteSpace(text))
            return new MentorLocalExtraction("", "", "", null, "", "", [], "", linkList);

        var sanitized = PromptGuard.Sanitize(text, PdfText.MaxChars).Text;
        var lines = sanitized.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(l => Spaces().Replace(l, " "))
            .Where(l => l.Length > 0)
            .ToArray();

        var title = FindTitle(lines);
        var fullName = FindName(lines);
        var (institution, type, instLine) = FindInstitution(lines);
        var department = FindDepartment(lines, instLine);
        var city = FindCity(lines, instLine);
        var career = CareerExtractor.Extract(sanitized);

        // Halen sürdürülen akademik görev varsa kurum ve bölüm oradan alınır: özgeçmişin başındaki ilk üniversite
        // çoğu zaman eğitim bilgisidir, çalıştığı yer değil.
        var currentJob = career.Experience.FirstOrDefault(e => e.Current && e.Kind == ExperienceKind.Academic)
            ?? career.Experience.FirstOrDefault(e => e.Current);
        if (currentJob is not null && currentJob.Kind == ExperienceKind.Academic)
        {
            if (Catalog.MatchInstitution(currentJob.Organization) is { } m) { institution = m.Name; type = m.Type; }
            else
            {
                institution = currentJob.Organization;
                type = PromptGuard.Fold(institution).Contains("universite", StringComparison.Ordinal) ? InstitutionType.University : type;
            }
            if (!string.IsNullOrWhiteSpace(currentJob.Unit)) department = currentJob.Unit!;
            if (title.Length == 0 && Catalog.AcademicTitles.Contains(currentJob.Title)) title = currentJob.Title;
        }

        var fields = FindFields(lines);
        var aboutText = Section(lines, AboutLabels, maxLines: 12);

        // Alan etiketi yoksa tanıtım ve görev açıklamalarındaki bilinen araştırma alanları önerilir; yayın listesi
        // ve ödüller kullanılmaz (oradaki her yöntem kişinin alanı değildir).
        if (fields.Count == 0)
        {
            var focus = string.Join('\n', new[] { string.Join(' ', lines.Take(4)), aboutText }
                .Concat(career.Experience.Where(e => e.Current).Select(e => e.Summary ?? "")));
            fields = ResearchFields.Find(focus, MaxFields);
            if (fields.Count < 3)
                fields = fields.Concat(ResearchFields.Find(string.Join('\n', career.Experience.Select(e => e.Summary ?? "")), MaxFields))
                    .Distinct().Take(MaxFields).ToList();
        }
        if (fields.Count == 0)
        {
            var general = CvExtractor.Extract(text);
            fields = general.Skills.Take(MaxFields).Select(s => TextUtil.Lower(s)).ToList();
            if (department.Length == 0 && general.DepartmentId is int id)
                department = Catalog.Departments.FirstOrDefault(d => d.Id == id)?.Name ?? "";
            if (city.Length == 0 && Catalog.IsCity(general.City)) city = general.City!;
        }

        var about = FindAbout(lines);
        if (about.Length == 0) about = ComposeAbout(lines, institution, department, title, fields);

        return new MentorLocalExtraction(fullName, title, institution, type, department, city, fields, about, linkList)
        {
            Education = career.Education,
            Experience = career.Experience,
        };
    }

    // ------------------------------------------------------------------ unvan ve ad

    private static string FindTitle(string[] lines)
    {
        var ordered = Catalog.AcademicTitles.OrderByDescending(t => t.Length).ToList();
        foreach (var line in lines.Take(12))
        {
            if (IsPrivate(line)) continue;
            var key = Letters(line);
            foreach (var t in ordered)
            {
                var tk = Letters(t);
                if (tk.Length >= 3 && key.StartsWith(tk, StringComparison.Ordinal)) return t;
            }
            var folded = PromptGuard.Fold(line);
            foreach (var (pattern, title) in EnglishTitles)
                if (Regex.IsMatch(folded, pattern, RegexOptions.CultureInvariant)) return title;
        }
        // Unvan ayrı satırda değilse ad satırının başındaki kısaltmaya bakılır ("Doç. Dr. Ayşe ...").
        foreach (var line in lines.Take(12))
        {
            var key = Letters(line);
            foreach (var t in ordered)
                if (Letters(t).Length >= 5 && key.Contains(Letters(t), StringComparison.Ordinal)) return t;
        }
        return "";
    }

    private static readonly char[] TurkishLetters = ['ç', 'ğ', 'ı', 'ö', 'ş', 'ü', 'Ç', 'Ğ', 'İ', 'Ö', 'Ş', 'Ü'];

    private static string FindName(string[] lines)
    {
        // Belgede Türkçeye özgü harf yoksa (İngilizce özgeçmiş) büyük harfli ad dilden bağımsız küçültülür: "SMITH" → "Smith".
        // Belgede birkaç Türkçe kurum adı geçmesi İngilizce CV'yi Türkçe yapmaz: oran bakılır.
        var all = string.Join(' ', lines);
        var turkish = all.Count(c => Array.IndexOf(TurkishLetters, c) >= 0) >= Math.Max(1, all.Count(char.IsLetter) * 0.004);
        foreach (var raw in lines.Take(10))
        {
            if (IsPrivate(raw) || raw.Contains(':')) continue;
            var line = NameSuffix().Replace(CvSuffix().Replace(raw, ""), "");
            line = StripTitle(line).Trim(' ', ',', '-', '–', '|');
            var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length is < 2 or > 4) continue;
            if (!words.All(w => w.Length >= 2 && w.All(c => char.IsLetter(c) || c is '-' or '\'') && char.IsUpper(w[0]))) continue;
            var folded = PromptGuard.Fold(line);
            if (InstitutionWords.Concat(DepartmentWords).Any(w => folded.Contains(w, StringComparison.Ordinal))) continue;
            if (SectionHeads.Contains(folded)) continue;
            if (Catalog.Cities.Any(c => PromptGuard.Fold(c) == folded)) continue;
            // TAMAMI BÜYÜK yazılmış adlar düzeltilir: "AYŞE YILMAZ" → "Ayşe Yılmaz".
            return string.Join(' ', words.Select(w => w.All(c => !char.IsLetter(c) || char.IsUpper(c))
                ? (turkish
                    ? char.ToUpper(w[0], Catalog.Tr) + w[1..].ToLower(Catalog.Tr)
                    : char.ToUpperInvariant(w[0]) + w[1..].ToLowerInvariant())
                : w));
        }
        return "";
    }

    private static string StripTitle(string line)
    {
        var s = line;
        foreach (var t in Catalog.AcademicTitles.OrderByDescending(t => t.Length))
        {
            var rx = new Regex("^" + string.Join(@"\s*", t.Split(' ').Select(Regex.Escape)), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            var m = rx.Match(s);
            if (m.Success) { s = s[m.Length..]; break; }
        }
        foreach (var (pattern, _) in EnglishTitles)
        {
            var m = Regex.Match(PromptGuard.Fold(s), "^" + pattern, RegexOptions.CultureInvariant);
            if (m.Success) { s = s[m.Length..]; break; }
        }
        return s.Trim();
    }

    // ------------------------------------------------------------------ kurum, bölüm, il

    private static (string Name, InstitutionType? Type, string? Line) FindInstitution(string[] lines)
    {
        foreach (var line in lines.Take(25))
        {
            if (IsPrivate(line)) continue;
            foreach (var part in Parts(line))
            {
                var folded = PromptGuard.Fold(part);
                if (!InstitutionWords.Any(w => folded.Contains(w, StringComparison.Ordinal))) continue;
                if (DepartmentWords.Take(3).Any(w => folded.Contains(w, StringComparison.Ordinal)) && !folded.Contains("universite", StringComparison.Ordinal)) continue;
                var name = CleanSegment(part);
                if (name.Length < 3) continue;
                if (Catalog.MatchInstitution(name) is { } match) return (match.Name, match.Type, line);
                var type = folded.Contains("universite", StringComparison.Ordinal) || folded.Contains("university", StringComparison.Ordinal)
                    ? InstitutionType.University
                    : folded.Contains("enstitu", StringComparison.Ordinal) || folded.Contains("institute", StringComparison.Ordinal) || folded.Contains("tubitak", StringComparison.Ordinal) || folded.Contains("arastirma merkezi", StringComparison.Ordinal)
                        ? InstitutionType.ResearchInstitute
                        : (InstitutionType?)null;
                return (name.Length <= 160 ? name : name[..160], type, line);
            }
        }
        return ("", null, null);
    }

    private static string FindDepartment(string[] lines, string? instLine)
    {
        var candidates = instLine is null ? lines.Take(25) : new[] { instLine }.Concat(lines.Take(25));
        foreach (var line in candidates)
        {
            if (IsPrivate(line)) continue;
            foreach (var part in Parts(line))
            {
                var folded = PromptGuard.Fold(part);
                if (folded.Contains("fakultesi", StringComparison.Ordinal) && !folded.Contains("bolum", StringComparison.Ordinal)) continue;
                if (!DepartmentWords.Any(w => folded.Contains(w, StringComparison.Ordinal))) continue;
                var name = DepartmentSuffix().Replace(CleanSegment(part), "").Trim(' ', ',', '-');
                if (name.Length < 3) continue;
                return Catalog.MatchDepartment(name)?.Name ?? (name.Length <= 120 ? name : name[..120]);
            }
        }
        return "";
    }

    private static string FindCity(string[] lines, string? instLine)
    {
        var ordered = Catalog.Cities.OrderByDescending(c => c.Length).ToList();
        foreach (var line in (instLine is null ? [] : new[] { instLine }).Concat(lines.Take(15)))
        {
            var folded = " " + PromptGuard.Fold(line) + " ";
            foreach (var c in ordered)
                if (Regex.IsMatch(folded, @"(?<![a-z])" + Regex.Escape(PromptGuard.Fold(c)) + @"(?![a-z])", RegexOptions.CultureInvariant))
                    return c;
        }
        return "";
    }

    // ------------------------------------------------------------------ alanlar ve tanıtım

    private static List<string> FindFields(string[] lines)
    {
        var body = Section(lines, FieldLabels, maxLines: 4);
        if (body.Length == 0) return [];
        return body.Split([',', ';', '•', '·', '|', '\n', '/'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(f => f.Trim(' ', '.', '-', '–', '*'))
            .Select(f => Spaces().Replace(f, " "))
            .Where(f => f.Length is >= 2 and <= 40 && !IsPrivate(f))
            .Select(f => TextUtil.Lower(f))
            .Distinct()
            .Take(MaxFields)
            .ToList();
    }

    private static string FindAbout(string[] lines)
    {
        var body = Section(lines, AboutLabels, maxLines: 12);
        if (body.Length < 40) return "";
        var sentences = SentenceSplit().Split(body.Replace('\n', ' '))
            .Select(s => s.Trim())
            .Where(s => s.Length >= 15 && !IsPrivate(s))
            .ToList();
        var about = string.Join(' ', sentences);
        return Fit(about);
    }

    /// <summary>Tanıtım bölümü yoksa belgedeki bilgilerden birinci tekil kişiyle kısa bir tanıtım kurulur.</summary>
    private static string ComposeAbout(string[] lines, string institution, string department, string title, IReadOnlyList<string> fields)
    {
        var parts = new List<string>();
        var place = string.Join(' ', new[] { institution, department.Length > 0 ? department + " bölümünde" : "" }.Where(s => s.Length > 0));
        if (place.Length > 0)
        {
            var role = title.Length > 0 ? title.TrimEnd('.') : "öğretim üyesi";
            parts.Add($"{place} {role} olarak çalışıyorum.".Replace("  ", " "));
        }
        if (fields.Count > 0) parts.Add($"Çalışma alanlarım {JoinTr(fields.Take(6).ToList())}.");

        var projects = Section(lines, ProjectLabels, maxLines: 4)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => p.Trim('•', '-', '*', ' ', '–'))
            .Where(p => p.Length is >= 10 and <= 200 && !IsPrivate(p))
            .Take(2)
            .ToList();
        if (projects.Count > 0) parts.Add($"Yer aldığım projeler: {string.Join("; ", projects).TrimEnd('.')}.");

        var advising = Section(lines, AdvisingLabels, maxLines: 2).Replace('\n', ' ').Trim();
        if (advising.Length is >= 10 and <= 300 && !IsPrivate(advising)) parts.Add(EnsurePeriod(advising));
        else if (fields.Count > 0 || place.Length > 0) parts.Add("Bu alanlarda lisans ve lisansüstü öğrencilerle proje yürütüyorum.");

        return parts.Count == 0 ? "" : Fit(string.Join(' ', parts));
    }

    /// <summary>Etiketli bölümün metni: "Etiket: metin" aynı satırdaysa o, değilse bir sonraki başlığa kadar olan satırlar.</summary>
    private static string Section(string[] lines, string[] labels, int maxLines)
    {
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var colon = line.IndexOf(':');
            var head = PromptGuard.Fold(colon > 0 ? line[..colon] : line).Trim(' ', '.', '-');
            if (!labels.Contains(head)) continue;
            if (colon > 0 && line.Length - colon > 3) return line[(colon + 1)..].Trim();
            var body = new List<string>();
            for (var j = i + 1; j < lines.Length && body.Count < maxLines; j++)
            {
                var next = lines[j];
                var c = next.IndexOf(':');
                var nextHead = PromptGuard.Fold(c > 0 ? next[..c] : next).Trim(' ', '.', '-');
                if (SectionHeads.Contains(nextHead)) break;
                body.Add(next);
            }
            return string.Join('\n', body).Trim();
        }
        return "";
    }

    // ------------------------------------------------------------------ yardımcılar

    private static IEnumerable<string> Parts(string line) =>
        line.Split([',', '|', '·', '•', ';', '–', '—'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static string CleanSegment(string s) => s.Trim(' ', ',', '.', '-', '–', '|', '(', ')');

    private static string Letters(string s) => new(PromptGuard.Fold(s).Where(char.IsLetter).ToArray());

    private static bool IsPrivate(string s)
    {
        var f = PromptGuard.Fold(s);
        if (f.Contains('@') || f.Contains("http") || f.Contains("www.")) return true;
        if (Phone().IsMatch(s)) return true;
        return f.StartsWith("adres", StringComparison.Ordinal) || f.StartsWith("tel", StringComparison.Ordinal)
            || f.StartsWith("e-posta", StringComparison.Ordinal) || f.StartsWith("email", StringComparison.Ordinal)
            || f.StartsWith("dogum", StringComparison.Ordinal) || f.StartsWith("orcid", StringComparison.Ordinal)
            || f.Contains("mah.") || f.Contains("mahallesi") || f.Contains("sokak") || f.Contains("cad.");
    }

    private static string JoinTr(IReadOnlyList<string> items) =>
        items.Count <= 1 ? string.Join("", items) : string.Join(", ", items.Take(items.Count - 1)) + " ve " + items[^1];

    private static string EnsurePeriod(string s) => s.EndsWith('.') || s.EndsWith('!') || s.EndsWith('?') ? s : s + ".";

    private static string Fit(string s)
    {
        s = Spaces().Replace(s, " ").Trim();
        if (s.Length <= AboutMax) return s;
        var cut = s[..AboutMax];
        var last = cut.LastIndexOf('.');
        return (last > AboutMax / 2 ? cut[..(last + 1)] : cut).Trim();
    }

    /// <summary>Ad satırının sonundaki derece: "BURCU BEKTAŞ GÜNEŞ, PhD".</summary>
    [GeneratedRegex(@"[,\s]+(?:ph\.?\s?d\.?|m\.?\s?sc\.?|msc|mba|m\.?\s?a\.?)\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NameSuffix();

    /// <summary>"Ad Soyad — Curriculum Vitae" başlığındaki ek.</summary>
    [GeneratedRegex(@"\s*[—–|-]\s*(?:curriculum vitae|cv|resume|özgeçmiş|ozgecmis)\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CvSuffix();

    [GeneratedRegex(@"[ \t]{2,}")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"(?<=[.!?])\s+")]
    private static partial Regex SentenceSplit();

    [GeneratedRegex(@"\s*(?:bölümü|bölüm|anabilim dalı|department of|department|dept\.)\s*", RegexOptions.IgnoreCase)]
    private static partial Regex DepartmentSuffix();

    [GeneratedRegex(@"(?:\+?90[\s-]?)?\(?0?\d{3}\)?[\s-]?\d{3}[\s-]?\d{2}[\s-]?\d{2}")]
    private static partial Regex Phone();
}
