using System.Text;
using System.Text.RegularExpressions;
using Asisteer.Data;

namespace Asisteer.Services;

public sealed record CvLocalExtraction(
    string FullName,
    string University,
    int? DepartmentId,
    string? DepartmentCustom,
    IReadOnlyList<string> Skills,
    string Goal,
    string ContactEmail,
    string GithubUrl,
    IReadOnlyList<string> OtherLinks,
    string? City,
    Stage? Stage,
    StudyStatus? Status)
{
    public bool HasAnyData =>
        !string.IsNullOrWhiteSpace(FullName)
        || !string.IsNullOrWhiteSpace(University)
        || DepartmentId is not null
        || !string.IsNullOrWhiteSpace(ContactEmail)
        || !string.IsNullOrWhiteSpace(GithubUrl)
        || OtherLinks.Count > 0
        || Skills.Count > 0
        || !string.IsNullOrWhiteSpace(City)
        || Goal.Length >= 20;
}

/// <summary>
/// Gemini kapalıyken veya onaysızken de CV metninden ve köprülerden iletişim, okul, bölüm, beceri,
/// şehir, seviye ve kısa tanıtımı yerel olarak çıkarır.
/// </summary>
public static partial class CvExtractor
{
    private static readonly Lazy<IReadOnlyList<string>> AllCatalogSkills = new(() =>
        SkillCatalog.Groups
            .SelectMany(g => g.Skills)
            .Distinct(StringComparer.Create(Catalog.Tr, true))
            .OrderByDescending(s => s.Length)
            .ToList());

    private static readonly (string Alias, string Skill)[] SkillAliases =
    [
        ("natural language processing", "Doğal dil işleme"),
        ("machine learning", "Makine öğrenmesi"),
        ("deep learning", "Derin öğrenme"),
        ("computer vision", "Bilgisayarla görü"),
        ("reinforcement learning", "Pekiştirmeli öğrenme"),
        ("data analysis", "Veri analizi"),
        ("data visualization", "Veri görselleştirme"),
        ("data modeling", "Veri modelleme"),
        ("software architecture", "Yazılım mimarisi"),
        ("software testing", "Yazılım testi"),
        ("operating systems", "İşletim sistemleri"),
        ("computer networks", "Bilgisayar ağları"),
        ("distributed systems", "Dağıtık sistemler"),
        ("algorithms", "Algoritmalar"),
        ("data structures", "Veri yapıları"),
        ("project management", "Proje yönetimi"),
        ("literature review", "Literatür taraması"),
        ("academic writing", "Akademik yazım"),
        ("cyber security", "Siber güvenlik"),
        ("cybersecurity", "Siber güvenlik"),
        ("finite element analysis", "Sonlu elemanlar analizi"),
        ("embedded systems", "Gömülü sistemler"),
        ("control systems", "Kontrol sistemleri"),
        ("signal processing", "Sinyal işleme"),
        ("object oriented", "Nesne yönelimli tasarım"),
        ("microsoft sql server", "Microsoft SQL Server"),
        ("ms sql", "Microsoft SQL Server"),
        ("mssql", "Microsoft SQL Server"),
        ("postgres", "PostgreSQL"),
        ("asp.net core", "ASP.NET Core"),
        ("asp.net", "ASP.NET Core"),
        (".net core", "ASP.NET Core"),
        (".net", "ASP.NET Core"),
        ("dotnet", "ASP.NET Core"),
        ("nodejs", "Node.js"),
        ("reactjs", "React"),
        ("vuejs", "Vue.js"),
        ("nextjs", "React"),
        ("golang", "Go"),
        ("sklearn", "scikit-learn"),
        ("pytorch", "PyTorch"),
        ("tensorflow", "TensorFlow"),
        ("html5", "HTML / CSS"),
        ("css3", "HTML / CSS"),
        ("html", "HTML / CSS"),
        ("css", "HTML / CSS"),
        ("nlp", "Doğal dil işleme"),
    ];

    private static readonly Lazy<IReadOnlyList<(string City, string Folded)>> FoldedCities = new(() =>
        Catalog.Cities
            .Select(c => (City: c, Folded: FoldAscii(c)))
            .OrderByDescending(x => x.Folded.Length)
            .ToList());

    public static CvLocalExtraction Extract(string? text, IEnumerable<string>? links = null, string? fallbackUniversity = null, string? fallbackDepartment = null, IReadOnlyList<string>? fallbackSkills = null)
    {
        var linkPick = CvLinks.From(text, links);
        if (string.IsNullOrWhiteSpace(text))
        {
            return new CvLocalExtraction(
                "", "", null, null, [], "",
                linkPick.ContactEmail, linkPick.GithubUrl, linkPick.OtherLinks,
                null, null, null);
        }

        var sanitized = PromptGuard.Sanitize(text, PdfText.MaxChars).Text;
        var lines = sanitized.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var (university, dept) = ExtractEducation(lines);
        var skills = ExtractSkills(sanitized);
        var city = ExtractCity(lines);
        var (stage, status) = ExtractStageAndStatus(sanitized);
        var fullName = ExtractFullName(lines, university, dept?.Name);

        var effectiveUni = !string.IsNullOrEmpty(university) ? university : fallbackUniversity;
        var effectiveDept = dept?.Name ?? fallbackDepartment;
        var effectiveSkills = skills.Count > 0 ? skills : fallbackSkills;
        var goal = StudentVoice.FromDocument(sanitized, effectiveUni, effectiveDept, effectiveSkills);

        return new CvLocalExtraction(
            fullName,
            university,
            dept?.Id,
            null,
            skills,
            goal,
            linkPick.ContactEmail,
            linkPick.GithubUrl,
            linkPick.OtherLinks,
            city,
            stage,
            status);
    }

    private static (string University, Department? Dept) ExtractEducation(string[] lines)
    {
        var university = "";
        Department? dept = null;

        foreach (var rawLine in lines)
        {
            var line = LabelPrefixRegex().Replace(rawLine, "").Trim();
            if (line.Length < 4) continue;

            foreach (var segment in SplitEducationSegments(line))
            {
                if (string.IsNullOrEmpty(university))
                {
                    var u = Catalog.MatchUniversity(segment);
                    if (u is not null) university = u;
                }
                if (dept is null)
                {
                    var d = Catalog.MatchDepartment(segment);
                    if (d is not null) dept = d;
                }
                if (!string.IsNullOrEmpty(university) && dept is not null)
                    return (university, dept);
            }
        }

        return (university, dept);
    }

    private static IEnumerable<string> SplitEducationSegments(string line)
    {
        var chunks = line.Split(['-', '–', '—', '|', ',', '/', '\t', '(', ')'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var chunk in chunks)
        {
            if (chunk.Length < 2) continue;
            yield return chunk;

            // "Gedik Üniversitesi Bilgisayar Mühendisliği" gibi ayraçsız satırları üniversite kelimesinden böl.
            var m = UniversityEndRegex().Match(chunk);
            if (m.Success)
            {
                var left = chunk[..(m.Index + m.Length)].Trim();
                var right = chunk[(m.Index + m.Length)..].Trim();
                if (left.Length >= 4) yield return left;
                if (right.Length >= 3) yield return right;
            }
        }
    }

    private static IReadOnlyList<string> ExtractSkills(string text)
    {
        var found = new List<string>();
        var seen = new HashSet<string>(StringComparer.Create(Catalog.Tr, true));

        void Add(string skill)
        {
            if (found.Count >= 20) return;
            if (seen.Add(skill)) found.Add(skill);
        }

        foreach (var skill in AllCatalogSkills.Value)
        {
            if (ContainsSkillToken(text, skill))
                Add(skill);
            if (found.Count >= 20) return found;
        }

        foreach (var (alias, skill) in SkillAliases)
        {
            if (ContainsSkillToken(text, alias))
                Add(skill);
            if (found.Count >= 20) return found;
        }

        return found;
    }

    private static bool ContainsSkillToken(string text, string skill)
    {
        if (skill is "C" or "R")
        {
            // Tek harfli diller (C, R) yalnızca büyük harfle ve ayıraçlarla çevriliyse eşleşir.
            return FindBounded(text, skill, StringComparison.Ordinal);
        }
        if (skill == "Go")
        {
            return FindBounded(text, "Go", StringComparison.Ordinal);
        }
        return FindBounded(text, skill, StringComparison.OrdinalIgnoreCase)
            || FindBounded(FoldAscii(text), FoldAscii(skill), StringComparison.Ordinal);
    }

    private static bool FindBounded(string haystack, string needle, StringComparison comparison)
    {
        if (needle.Length == 0 || haystack.Length < needle.Length) return false;
        var idx = 0;
        while ((idx = haystack.IndexOf(needle, idx, comparison)) >= 0)
        {
            var beforeOk = idx == 0 || !char.IsLetterOrDigit(haystack[idx - 1]);
            var end = idx + needle.Length;
            var afterOk = end >= haystack.Length || (!char.IsLetterOrDigit(haystack[end]) && haystack[end] is not ('+' or '#'));
            if (beforeOk && afterOk)
                return true;
            idx += Math.Max(1, needle.Length);
        }
        return false;
    }

    private static string? ExtractCity(string[] lines)
    {
        // Önce adres/konum ipucu taşıyan satırlara bakılır; üniversite adındaki şehirler karışmaz.
        foreach (var line in lines)
        {
            var folded = FoldAscii(line);
            if (!IsLocationHintLine(folded)) continue;
            var match = FindCityInLine(line, folded, strictCaseForShort: false);
            if (match is not null) return match;
        }

        // Açık konum satırı yoksa yalnızca üst bölümdeki kısa satırlarda şehir ara (üniversite satırı hariç).
        foreach (var line in lines.Take(15))
        {
            var folded = FoldAscii(line);
            if (folded.Contains("universite", StringComparison.Ordinal) || folded.Contains("university", StringComparison.Ordinal))
                continue;
            var match = FindCityInLine(line, folded, strictCaseForShort: true);
            if (match is not null) return match;
        }
        return null;
    }

    private static bool IsLocationHintLine(string folded) =>
        folded.Contains("adres", StringComparison.Ordinal)
        || folded.Contains("sehir", StringComparison.Ordinal)
        || folded.Contains("konum", StringComparison.Ordinal)
        || folded.Contains("location", StringComparison.Ordinal)
        || folded.Contains("turkiye", StringComparison.Ordinal)
        || folded.Contains("turkey", StringComparison.Ordinal)
        || folded.Contains(" / ", StringComparison.Ordinal);

    private static string? FindCityInLine(string rawLine, string foldedLine, bool strictCaseForShort)
    {
        foreach (var (city, foldedCity) in FoldedCities.Value)
        {
            if (strictCaseForShort && foldedCity.Length <= 4)
            {
                if (FindBounded(rawLine, city, StringComparison.Ordinal))
                    return city;
                continue;
            }
            if (FindBounded(foldedLine, foldedCity, StringComparison.Ordinal))
                return city;
        }
        return null;
    }

    private static (Stage? Stage, StudyStatus? Status) ExtractStageAndStatus(string text)
    {
        var folded = FoldAscii(text);
        Stage? stage = null;
        if (FindBounded(folded, "doktora", StringComparison.Ordinal) || FindBounded(folded, "phd", StringComparison.Ordinal))
            stage = Data.Stage.PhD;
        else if (FindBounded(folded, "yuksek lisans", StringComparison.Ordinal) || FindBounded(folded, "master", StringComparison.Ordinal) || FindBounded(folded, "msc", StringComparison.Ordinal))
            stage = Data.Stage.Masters;
        else if (FindBounded(folded, "on lisans", StringComparison.Ordinal) || FindBounded(folded, "onlisans", StringComparison.Ordinal) || FindBounded(folded, "associate", StringComparison.Ordinal))
            stage = Data.Stage.Associate;
        else if (FindBounded(folded, "lisans", StringComparison.Ordinal) || FindBounded(folded, "bachelor", StringComparison.Ordinal) || FindBounded(folded, "bsc", StringComparison.Ordinal))
            stage = Data.Stage.Undergraduate;

        StudyStatus? status = null;
        if (FindBounded(folded, "mezun", StringComparison.Ordinal)
            || FindBounded(folded, "mezunu", StringComparison.Ordinal)
            || FindBounded(folded, "mezunuyum", StringComparison.Ordinal)
            || FindBounded(folded, "graduated", StringComparison.Ordinal))
            status = StudyStatus.Graduate;
        else if (FindBounded(folded, "ogrenci", StringComparison.Ordinal)
            || FindBounded(folded, "ogrencisi", StringComparison.Ordinal)
            || FindBounded(folded, "ogrencisiyim", StringComparison.Ordinal)
            || FindBounded(folded, "student", StringComparison.Ordinal)
            || FindBounded(folded, "devam ediyor", StringComparison.Ordinal))
            status = StudyStatus.Student;

        return (stage, status);
    }

    private static string ExtractFullName(string[] lines, string university, string? department)
    {
        foreach (var raw in lines.Take(8))
        {
            var line = raw.Trim();
            if (line.Length is < 5 or > 60) continue;
            if (line.Contains('@') || line.Contains("://", StringComparison.Ordinal) || line.Contains("www.", StringComparison.OrdinalIgnoreCase)) continue;
            if (line.Any(char.IsDigit)) continue;
            if (!string.IsNullOrEmpty(university) && line.Contains(university, StringComparison.OrdinalIgnoreCase)) continue;
            if (!string.IsNullOrEmpty(department) && line.Contains(department, StringComparison.OrdinalIgnoreCase)) continue;

            var folded = FoldAscii(line);
            if (IsNonNameHeader(folded)) continue;

            var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length is < 2 or > 4) continue;
            if (words.All(w => w.Length >= 2 && char.IsLetter(w[0]) && w.All(ch => char.IsLetter(ch) || ch == '-' || ch == '.')))
            {
                return string.Join(' ', words);
            }
        }
        return "";
    }

    private static bool IsNonNameHeader(string folded) =>
        folded is "ozgecmis" or "cv" or "curriculum vitae" or "resume" or "egitim" or "education"
            or "deneyim" or "experience" or "beceriler" or "skills" or "iletisim" or "contact"
            or "hakkinda" or "about" or "projeler" or "projects" or "adres" or "address"
        || folded.Contains("universite", StringComparison.Ordinal)
        || folded.Contains("university", StringComparison.Ordinal)
        || folded.Contains("muhendislig", StringComparison.Ordinal)
        || folded.Contains("engineering", StringComparison.Ordinal);

    private static string FoldAscii(string raw)
    {
        var sb = new StringBuilder(raw.Length);
        foreach (var ch in raw.ToLower(Catalog.Tr))
        {
            sb.Append(ch switch
            {
                'ç' => 'c',
                'ğ' => 'g',
                'ı' => 'i',
                'ö' => 'o',
                'ş' => 's',
                'ü' => 'u',
                _ => ch,
            });
        }
        return sb.ToString();
    }

    [GeneratedRegex(@"^(?:eğitim|egitim|education|okul|üniversite|universite|bölüm|bolum)\s*:\s*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LabelPrefixRegex();

    [GeneratedRegex(@"\b(?:üniversitesi|universitesi|university)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UniversityEndRegex();
}
