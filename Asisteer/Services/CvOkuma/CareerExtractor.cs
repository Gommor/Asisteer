using System.Text.RegularExpressions;
using Asisteer.Data;

namespace Asisteer.Services;

/// <summary>
/// Özgeçmişin "Eğitim / Education" ve "Deneyim / Experience" bölümlerini yapay zekâ kullanmadan okur.
/// Her kayıt bir tarih aralığı taşıyan satırla başlar ("Doctor of Philosophy (PhD) in Computer Engineering 2017 – 2024",
/// "2016 - 2019 Öğr. Gör., İstanbul Üniversitesi"); sonraki satır kurum, madde işaretli satırlar özettir.
/// Türkçe ve İngilizce özgeçmişlerdeki yaygın düzene göredir; okunamayan kayıt atlanır, kullanıcı formda düzeltir.
/// </summary>
public static partial class CareerExtractor
{
    private static readonly string[] EducationHeads =
    [
        "education", "academic background", "education and training", "educational background", "qualifications",
        "egitim", "egitim bilgileri", "ogrenim", "ogrenim bilgileri", "ogrenim durumu", "akademik gecmis",
    ];

    private static readonly string[] AcademicHeads =
    [
        "academic experience", "academic positions", "academic appointments", "academic employment", "teaching positions",
        "akademik deneyim", "akademik gorevler", "akademik unvanlar", "akademik kariyer",
    ];

    private static readonly string[] IndustryHeads =
    [
        "industry experience", "industrial experience", "professional experience", "sektor deneyimi", "mesleki deneyim",
    ];

    private static readonly string[] GeneralExperienceHeads =
    [
        // Genel başlıklar: tür kurumdan anlaşılır (öğrencinin "Work Experience" altındaki asistanlığı akademiktir).
        "experience", "positions", "work experience", "employment", "employment history", "career", "is deneyimi", "is tecrubesi", "is gecmisi",
        "deneyim", "deneyimler", "gorevler", "calistigi kurumlar", "gorev yerleri", "idari gorevler",
    ];

    private static readonly string[] OtherHeads =
    [
        "projects", "projeler", "projelerim", "skills", "beceriler", "yetenekler", "teknik beceriler", "certificates", "certifications",
        "sertifikalar", "languages", "diller", "yabanci diller", "about", "about me", "summary", "profile", "hakkimda", "ozet",
        "contact", "iletisim", "references", "referanslar", "publications", "yayinlar", "makaleler", "bildiriler", "kitaplar",
        "hobbies", "interests", "hobiler", "ilgi alanlari", "awards", "oduller", "basarilar", "courses", "kurslar", "dersler",
        "verdigi dersler", "projects and research", "research interests", "arastirma alanlari", "uzmanlik alanlari",
        "yonetilen tezler", "supervised theses", "memberships", "uyelikler", "volunteering", "gonulluluk",
    ];

    private enum Section { None, Education, Academic, Industry, Experience }

    private static readonly Dictionary<string, int> MonthNames = new(StringComparer.Ordinal)
    {
        ["january"] = 1, ["jan"] = 1, ["ocak"] = 1, ["oca"] = 1,
        ["february"] = 2, ["feb"] = 2, ["subat"] = 2, ["sub"] = 2,
        ["march"] = 3, ["mar"] = 3, ["mart"] = 3,
        ["april"] = 4, ["apr"] = 4, ["nisan"] = 4, ["nis"] = 4,
        ["may"] = 5, ["mayis"] = 5,
        ["june"] = 6, ["jun"] = 6, ["haziran"] = 6, ["haz"] = 6,
        ["july"] = 7, ["jul"] = 7, ["temmuz"] = 7, ["tem"] = 7,
        ["august"] = 8, ["aug"] = 8, ["agustos"] = 8, ["agu"] = 8,
        ["september"] = 9, ["sep"] = 9, ["sept"] = 9, ["eylul"] = 9, ["eyl"] = 9,
        ["october"] = 10, ["oct"] = 10, ["ekim"] = 10, ["eki"] = 10,
        ["november"] = 11, ["nov"] = 11, ["kasim"] = 11, ["kas"] = 11,
        ["december"] = 12, ["dec"] = 12, ["aralik"] = 12, ["ara"] = 12,
    };

    private const string MonthPattern =
        "january|february|march|april|may|june|july|august|september|october|november|december|jan|feb|mar|apr|jun|jul|aug|sept|sep|oct|nov|dec|"
        + "ocak|subat|mart|nisan|mayis|haziran|temmuz|agustos|eylul|ekim|kasim|aralik|oca|sub|nis|haz|tem|agu|eyl|eki|kas|ara";

    private const string NowPattern = "present|current|now|ongoing|today|halen|hala|gunumuz|devam ediyor|devam|suan";

    /// <summary>Katlanmış (küçük harf, aksansız) satırda tarih aralığı: "aug 2022 – feb 2023", "2025 – present", "09/2016 - 2019".</summary>
    [GeneratedRegex(@"(?:(?:(?<m1>" + MonthPattern + @")\.?\s+|(?<n1>\d{1,2})[./])?(?<y1>(?:19|20)\d{2})|(?<![a-z])(?<m1>" + MonthPattern + @")\.?)\s*(?:[-–—]|to|till|until|ile)\s*(?:(?:(?<m2>" + MonthPattern + @")\.?\s+|(?<n2>\d{1,2})[./])?(?<y2>(?:19|20)\d{2})|(?<now>" + NowPattern + @"))(?![0-9])",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex RangeRegex();

    /// <summary>Kurum adının önündeki Türkçe akademik unvan: "Doç. Dr. Marmara Üniversitesi".</summary>
    [GeneratedRegex(@"^\s*(?:Prof\.\s*Dr\.|Doç\.\s*Dr\.|Dr\.\s*Öğr\.\s*Üyesi|Öğr\.\s*Gör\.(?:\s*Dr\.)?|Arş\.\s*Gör\.(?:\s*Dr\.)?|Profesör|Doçent|Araştırma Görevlisi|Öğretim Görevlisi|Öğretim Üyesi)\s+", RegexOptions.CultureInvariant)]
    private static partial Regex TitlePrefix();

    [GeneratedRegex(@"^\s*(?:[•●▪◦\-–*·]|\d+[.)])\s+", RegexOptions.CultureInvariant)]
    private static partial Regex BulletRegex();

    public sealed record Result(IReadOnlyList<EducationEntry> Education, IReadOnlyList<ExperienceEntry> Experience);

    public static Result Extract(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return new Result([], []);
        var lines = JoinBrokenRanges(text.Split('\n').Select(l => Regex.Replace(l, @"\s+", " ").Trim()).Where(l => l.Length > 0).ToList());
        var education = new List<EducationEntry>();
        var experience = new List<ExperienceEntry>();

        var section = Section.None;
        Draft? current = null;
        string? loose = null; // kayda bağlanmamış son satır: "Gedik Üniversitesi" + "Mühendislik Fakültesi 2023-2027"
        // Önceki kayda eklenmiş son düz satır. Başlığın tarihten önce geldiği düzende ("Teaching Assistant" + "METU | Feb 2025 – Present")
        // bu satır aslında sonraki kaydın başlığıdır.
        (string Text, bool InBullet)? lastPlain = null;

        void Flush()
        {
            if (current is null) return;
            if (current.Section == Section.Education)
            {
                if (ToEducation(current) is { } e && education.Count < EducationEntry.MaxEntries) education.Add(e);
            }
            else if (ToExperience(current) is { } x && experience.Count < ExperienceEntry.MaxEntries) experience.Add(x);
            current = null;
        }

        foreach (var line in lines)
        {
            if (IsPageNoise(line)) continue;
            var head = HeadOf(line);
            if (head is not null)
            {
                Flush();
                section = head.Value;
                loose = null;
                lastPlain = null;
                continue;
            }
            if (section == Section.None) continue;

            var folded = Fold(line);
            var range = RangeRegex().Match(folded);
            if (range.Success && !range.Groups["y1"].Success && !(range.Groups["m2"].Success && range.Groups["y2"].Success)) range = Match.Empty;
            if (range.Success && !BulletRegex().IsMatch(line) && !folded.StartsWith("thesis", StringComparison.Ordinal)
                && !folded.StartsWith("funding", StringComparison.Ordinal) && !folded.StartsWith("tez", StringComparison.Ordinal))
            {
                var before = loose;
                if (before is null && current is { Before: not null } && lastPlain is { } lp)
                {
                    // Önceki kayıt da başlığını tarihten önce aldıysa düzen budur: son düz satır yeni kaydın başlığıdır.
                    if (lp.InBullet && current.Bullets.Count > 0 && current.Bullets[^1].EndsWith(" " + lp.Text, StringComparison.Ordinal))
                        current.Bullets[^1] = current.Bullets[^1][..^(lp.Text.Length + 1)];
                    else if (!lp.InBullet && current.Details.Count > 0 && current.Details[^1] == lp.Text)
                        current.Details.RemoveAt(current.Details.Count - 1);
                    before = lp.Text;
                }
                Flush();
                current = new Draft(section, line, range) { Before = before };
                loose = null;
                lastPlain = null;
                continue;
            }
            if (current is null) { loose = line; continue; }

            if (BulletRegex().IsMatch(line))
            {
                current.Bullets.Add(BulletRegex().Replace(line, ""));
                current.LastWasBullet = true;
                lastPlain = null;
            }
            else if (current.LastWasBullet && current.Bullets.Count > 0)
            {
                // Satıra (ya da sayfaya) sığmayıp alta kayan madde devamı.
                current.Bullets[^1] += " " + line;
                lastPlain = (line, true);
            }
            else
            {
                current.LastWasBullet = false;
                current.Details.Add(line);
                lastPlain = (line, false);
            }
        }
        Flush();
        return new Result(education, experience);
    }

    /// <summary>PDF'te satır sonuna sığmayan tarih aralığı birleştirilir: "… Sep 2021 –" + "Present".</summary>
    private static string[] JoinBrokenRanges(List<string> lines)
    {
        var result = new List<string>(lines.Count);
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (i + 1 < lines.Count && Regex.IsMatch(line, @"(?:19|20)\d{2}\s*[-–—]$")
                && Regex.IsMatch(Fold(lines[i + 1]), @"^(?:(?:" + MonthPattern + @")\.?\s+)?(?:(?:19|20)\d{2}|" + NowPattern + @")\b", RegexOptions.CultureInvariant))
            {
                line += " " + lines[i + 1];
                i++;
            }
            result.Add(line);
        }
        return [.. result];
    }

    private sealed class Draft(Section section, string line, Match range)
    {
        public Section Section { get; } = section;
        public string Line { get; } = line;
        public Match Range { get; } = range;
        public List<string> Details { get; } = [];
        public List<string> Bullets { get; } = [];
        public bool LastWasBullet { get; set; }
        public string? Before { get; init; }
    }

    // ------------------------------------------------------------------ eğitim

    private static EducationEntry? ToEducation(Draft d)
    {
        var (start, _, end, _, now) = ReadRange(d.Range);
        var (before, after) = Sides(d.Line, d.Range);
        // "Doktora 2010-2015 İstanbul Teknik Üniversitesi, Bilgisayar Mühendisliği": tarihten önce düzey, sonra okul ve bölüm.
        var headText = before.Length > 0 && after.Length > 0 && LooksLikeInstitution(after) ? before + ", " + after : Without(d.Line, d.Range);
        var details = d.Details.Where(l => !IsLabelLine(l, out _)).ToList();
        var thesis = d.Details.Select(l => IsLabelLine(l, out var label) && label is "thesis" or "tez" or "tez konusu" or "dissertation" ? AfterColon(l) : null)
            .FirstOrDefault(x => x is not null);
        if (thesis is not null)
        {
            // Tez başlığı alt satıra kaydıysa birleştirilir.
            var idx = d.Details.FindIndex(l => AfterColon(l) == thesis);
            if (idx >= 0 && idx + 1 < d.Details.Count && !IsLabelLine(d.Details[idx + 1], out _) && !LooksLikeInstitution(d.Details[idx + 1]))
                thesis += " " + d.Details[idx + 1];
        }

        string institution = "", fieldText = headText;
        // "Middle East Technical University, B.Sc. in Computer Engineering" + "Sep 2023 – Jun 2027 (expected)"
        if (Regex.Replace(headText, @"[\W\d_]+", "").Length < 3 && d.Before is { } top) headText = top;
        var facultyLine = !LooksLikeInstitution(headText) && Regex.IsMatch(Fold(headText), @"fakulte|faculty", RegexOptions.CultureInvariant);
        if (d.Before is { } pre && LooksLikeInstitution(pre) && facultyLine)
        {
            institution = pre;
            fieldText = details.FirstOrDefault(l => !LooksLikeInstitution(l)) ?? "";
            headText = fieldText;
        }
        // Kurum başlık satırında da olabilir: "İstanbul Üniversitesi, Bilgisayar Mühendisliği, Doktora".
        if (LooksLikeInstitution(headText))
        {
            var parts = headText.Split([',', '|', '–', '—'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            institution = parts.FirstOrDefault(LooksLikeInstitution) ?? "";
            fieldText = string.Join(", ", parts.Where(p => p != institution));
        }
        if (institution.Length == 0)
        {
            var instLine = details.FirstOrDefault(LooksLikeInstitution) ?? details.FirstOrDefault() ?? "";
            institution = instLine;
        }
        institution = CleanInstitution(institution);
        if (institution.Length < 3) return null;

        // Fakülte lisans düzeyidir (lisansüstü enstitüdedir): "Mühendislik Fakültesi 2023-2027".
        var level = LevelOf(fieldText) ?? LevelOf(headText) ?? LevelOf(string.Join(' ', details)) ?? (facultyLine ? EducationLevel.Bachelor : EducationLevel.Other);
        var field = CleanField(fieldText);

        return new EducationEntry
        {
            Level = level,
            Field = Cap(field, EducationEntry.MaxText),
            Institution = Cap(institution, EducationEntry.MaxText),
            StartYear = start,
            EndYear = now ? null : end,
            Ongoing = now,
            Thesis = thesis is null ? null : Cap(thesis.Trim(), EducationEntry.MaxThesis),
        };
    }

    internal static EducationLevel? LevelOf(string text)
    {
        var f = " " + Catalog.FoldPlain(text) + " ";
        bool Has(params string[] ws) => ws.Any(w => f.Contains(" " + w + " ", StringComparison.Ordinal));
        if (Has("phd", "ph d", "doctor of philosophy", "doctorate", "doctoral", "doktora", "dr")) return EducationLevel.PhD;
        if (Has("master", "masters", "msc", "m sc", "ma", "m a", "mba", "meng", "m eng", "yuksek lisans", "tezli yuksek lisans")) return EducationLevel.Master;
        if (Has("associate", "on lisans", "onlisans", "meslek yuksekokulu")) return EducationLevel.Associate;
        if (Has("bachelor", "bachelors", "bsc", "b sc", "ba", "b a", "bs", "b s", "beng", "b eng", "lisans", "undergraduate")) return EducationLevel.Bachelor;
        return null;
    }

    /// <summary>Derece sözcükleri atılır: "Doctor of Philosophy (PhD) in Computer Engineering" → "Bilgisayar Mühendisliği".</summary>
    private static string CleanField(string raw)
    {
        var s = raw;
        s = Regex.Replace(s, @"\([^)]*(?:burs|scholar|ortalama|gpa)[^)]*\)", " ", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        s = Regex.Replace(s, @"\((?:ph\.?\s?d|m\.?\s?sc|b\.?\s?sc|m\.?\s?a|b\.?\s?a|mba|m\.?\s?eng|b\.?\s?eng)\.?\)", " ", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        s = Regex.Replace(s, @"^\s*(?:doctor of philosophy|doctorate|master of science|master of arts|master of engineering|master of business administration|bachelor of science|bachelor of arts|bachelor of engineering|bachelor's degree|master's degree|ph\.?\s?d\.?|m\.?\s?sc\.?|b\.?\s?sc\.?|mba|b\.?\s?a\.?|m\.?\s?a\.?|b\.?\s?eng\.?|m\.?\s?eng\.?)\s*(?:degree)?\s*(?:in|of|,|-|–)?\s*", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        s = Regex.Replace(s, @"[,\s]*\b(?:doktora|tezli yüksek lisans|tezsiz yüksek lisans|yüksek lisans|ön lisans|lisans)\b\s*(?:programı)?\s*$", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        s = Regex.Replace(s, @"^\s*(?:doktora|yüksek lisans|ön lisans|lisans)\b\s*[,:\-–]?\s*", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        s = s.Trim(' ', ',', '-', '–', '—', ':', '|', '(', ')');
        return Catalog.MatchDepartment(s)?.Name ?? s;
    }

    // ------------------------------------------------------------------ deneyim

    private static ExperienceEntry? ToExperience(Draft d)
    {
        var (start, startMonth, end, endMonth, now) = ReadRange(d.Range);
        var (before, after) = Sides(d.Line, d.Range);
        var title = Without(d.Line, d.Range);
        var details = d.Details.Where(l => !IsLabelLine(l, out _)).ToList();
        var orgLine = details.FirstOrDefault() ?? "";
        // "Software Engineering Intern" + "Getir, Istanbul | Jun 2025 – Aug 2025": görev tarih satırının üstünde.
        if (d.Before is { } top && (title.Length < 2 || (LooksLikeRole(top) && (!LooksLikeRole(title) || orgLine.Length == 0))))
        {
            if (title.Length >= 2) orgLine = title;
            title = top;
        }
        // Tarih kendi satırındaysa ("Eyl. 2019 – Halen") görev ve kurum alt satırlardadır.
        if (title.Length < 2 && details.Count > 0)
        {
            title = details[0];
            orgLine = details.Count > 1 ? details[1] : "";
            details = details.Skip(1).ToList();
        }
        // "Doç. Dr. 2020 - Halen Marmara Üniversitesi, …": tarihten önce görev, sonra kurum.
        if (before.Length > 0 && after.Length > 0 && LooksLikeInstitution(after))
        {
            title = before;
            orgLine = after;
        }

        // "2016 - 2019 Öğr. Gör., İstanbul Üniversitesi" gibi tek satırlık kayıtta kurum başlıktadır.
        if (orgLine.Length == 0 || (LooksLikeInstitution(title) && !LooksLikeInstitution(orgLine)))
        {
            var parts = title.Split([',', '|', '–', '—'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            var inst = parts.FirstOrDefault(LooksLikeInstitution);
            if (inst is not null && TitlePrefix().Match(inst) is { Success: true } tp && tp.Length < inst.Length)
            {
                var idx = parts.IndexOf(inst);
                parts.Insert(idx, tp.Value.Trim());
                inst = parts[idx + 1] = inst[tp.Length..].Trim();
            }
            if (inst is not null)
            {
                orgLine = string.Join(", ", parts.SkipWhile(p => p != inst));
                title = string.Join(", ", parts.TakeWhile(p => p != inst));
            }
        }
        // "Software Engineering Intern, Trendyol", "Stajyer, ABC Yazılım", "Intern at Google", "Trendyol | Backend Intern":
        // kurum adı tanınmıyorsa görev sözcüğü taşıyan parça görev, diğeri kurumdur.
        if (orgLine.Length == 0)
        {
            var parts = Regex.Split(title, @"\s*(?:,|\||–|—|\s-\s|\s+at\s+|\s+@\s+)\s*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
                .Where(p => p.Length > 0).ToList();
            if (parts.Count >= 2)
            {
                var roleIdx = parts.FindIndex(LooksLikeRole);
                if (roleIdx < 0) roleIdx = 0;
                title = parts[roleIdx];
                orgLine = string.Join(", ", parts.Where((_, i) => i != roleIdx));
            }
        }
        // "Nöron Teknoloji  Ağu - Eyl 2026" + "Teknik Departman · 1 Aylık Staj": tarih satırında kurum, alt satırda görev.
        var swapped = false;
        if (orgLine.Length > 0 && LooksLikeRole(orgLine) && !LooksLikeRole(title) && !LooksLikeInstitution(orgLine))
        {
            (title, orgLine) = (orgLine, title);
            swapped = true;
        }
        if (title.Length < 2 || orgLine.Length < 2) return null;

        var (organization, unit) = swapped ? (CleanInstitution(orgLine), null) : SplitOrganization(orgLine);
        if (organization.Length < 2) return null;

        var kind = d.Section switch
        {
            Section.Academic => ExperienceKind.Academic,
            Section.Industry => ExperienceKind.Industry,
            _ => LooksAcademic(organization + " " + title) ? ExperienceKind.Academic : ExperienceKind.Industry,
        };

        var summary = string.Join(" ", d.Bullets.Take(2)).Trim();
        // Madde işareti yoksa kurum/görev satırından sonraki düz satırlar özettir.
        if (summary.Length == 0)
            summary = string.Join(" ", details.Where(l => l != orgLine && l != title && !LooksLikeInstitution(l) && !IsPlace(l)
                && !Regex.IsMatch(Fold(l), @"faculty|fakulte|department|bolum|anabilim|institute|enstitu", RegexOptions.CultureInvariant)).Take(2)).Trim();
        return new ExperienceEntry
        {
            Title = Cap(AcademicTitle(title), ExperienceEntry.MaxText),
            Organization = Cap(organization, ExperienceEntry.MaxText),
            Unit = unit is null ? null : Cap(unit, ExperienceEntry.MaxText),
            Kind = kind,
            StartYear = start,
            StartMonth = startMonth,
            EndYear = now ? null : end,
            EndMonth = now ? null : endMonth,
            Current = now,
            Summary = summary.Length == 0 ? null : Cap(summary, ExperienceEntry.MaxSummary),
        };
    }

    /// <summary>
    /// "Istanbul Gedik University, Faculty of Engineering, Department of Computer Engineering, Turkey" →
    /// ("İstanbul Gedik Üniversitesi", "Bilgisayar Mühendisliği"). Ülke ve şehir parçaları atılır.
    /// </summary>
    internal static (string Organization, string? Unit) SplitOrganization(string line)
    {
        var parts = line.Split([',', '|', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(p => !IsPlace(p))
            .ToList();
        if (parts.Count == 0) return ("", null);
        var orgPart = parts.FirstOrDefault(LooksLikeInstitution) ?? parts[0];
        var organization = CleanInstitution(orgPart);
        var rest = parts.Where(p => p != orgPart).ToList();
        string? unit = null;
        var deptPart = rest.FirstOrDefault(p => Regex.IsMatch(Fold(p), @"department|bolum|anabilim|programi|program|school of|okulu"))
            ?? rest.FirstOrDefault(p => !Regex.IsMatch(Fold(p), @"faculty|fakulte"));
        if (deptPart is not null)
        {
            unit = UnitName(deptPart);
        }
        return (organization, unit);
    }

    /// <summary>Kurum adı listedeyse listedeki Türkçe yazımı kullanılır ("Marmara University" → "Marmara Üniversitesi").</summary>
    private static string CleanInstitution(string raw)
    {
        var first = raw.Split([',', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault() ?? "";
        first = Regex.Replace(first, @"^(?:doktora|yüksek lisans|tezli yüksek lisans|ön lisans|lisans|ph\.?\s?d\.?|m\.?\s?sc\.?|b\.?\s?sc\.?)\s+", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        first = first.Trim(' ', '-', '–', '—', '.');
        if (first.Length < 2) return "";
        return Catalog.MatchUniversity(first.Replace('–', '-').Replace('—', '-')) ?? Catalog.MatchInstitution(first)?.Name ?? first;
    }

    private static readonly (string Pattern, string Title)[] TitleMap =
    [
        (@"^assoc(?:iate)?\.?\s*prof(?:essor)?\.?(?:\s*dr\.?)?$", "Doç. Dr."),
        (@"^ass(?:istant|t)\.?\s*prof(?:essor)?\.?(?:\s*dr\.?)?$", "Dr. Öğr. Üyesi"),
        (@"^(?:full\s+)?prof(?:essor)?\.?(?:\s*dr\.?)?$", "Prof. Dr."),
        (@"^research\s+assistant$", "Arş. Gör."),
        (@"^(?:lecturer|instructor)$", "Öğr. Gör."),
        (@"^(?:postdoc(?:toral)?(?:\s+(?:researcher|fellow|research\s+fellow))?)$", "Postdoktora araştırmacısı"),
        (@"^visiting\s+researcher$", "Misafir araştırmacı"),
        (@"^visiting\s+(?:professor|scholar)$", "Misafir öğretim üyesi"),
    ];

    /// <summary>İngilizce akademik unvan, sitedeki Türkçe karşılığıyla yazılır; diğer görev adları olduğu gibi kalır.</summary>
    private static string AcademicTitle(string title)
    {
        var t = title.Trim(' ', ',', '-', '–', '|');
        var f = Fold(t);
        foreach (var (pattern, tr) in TitleMap)
            if (Regex.IsMatch(f, pattern, RegexOptions.CultureInvariant)) return tr;
        return t;
    }

    private static bool LooksLikeRole(string text) =>
        Regex.IsMatch(Fold(text), @"\b(?:intern|internship|trainee|engineer|developer|assistant|analyst|specialist|consultant|manager|lead|designer|researcher|tutor|teaching|volunteer|founder|officer|coordinator|technician|stajyer|staj|muhendis|gelistirici|asistan|uzman|analist|danisman|yonetici|tasarimci|arastirmaci|gonullu|kurucu|teknisyen|koordinator|egitmen|gorevli|uyesi|ogretim|profesor|professor|docent|lecturer)",
            RegexOptions.CultureInvariant);

    private static bool LooksAcademic(string text) =>
        Regex.IsMatch(Fold(text), @"universit|institute|enstitu|academy|akademi|college|fakulte|faculty|professor|lecturer|research|arastirma|ogretim|ogr\.|ars\.|doc\.|prof|teaching assistant|department of|bolumu",
            RegexOptions.CultureInvariant);

    internal static bool LooksLikeInstitution(string text) =>
        Regex.IsMatch(Fold(text), @"universit|institute|enstitu|academy|akademi|college|school|okulu|hospital|hastane|inc\b|ltd|a\.s\.|corp|company|sirket|bakanlig|baskanlig|tubitak|aselsan|havelsan|center|merkezi",
            RegexOptions.CultureInvariant);

    // ------------------------------------------------------------------ yapay zekâ çıktısını aynı biçime getirme

    /// <summary>Kurum listedeki Türkçe adına, bölüm listedeki bölüme getirilir; derece sözcükleri alandan atılır.</summary>
    public static EducationEntry Normalize(EducationEntry e)
    {
        e.Institution = Cap(CleanInstitution(e.Institution), EducationEntry.MaxText);
        e.Field = Cap(CleanField(e.Field), EducationEntry.MaxText);
        return e;
    }

    /// <summary>Unvan sitedeki karşılığına, kurum listedeki adına, birim listedeki bölüme getirilir.</summary>
    public static ExperienceEntry Normalize(ExperienceEntry x)
    {
        x.Title = Cap(AcademicTitle(x.Title), ExperienceEntry.MaxText);
        var (org, unitFromOrg) = SplitOrganization(x.Organization);
        if (org.Length >= 2) x.Organization = Cap(org, ExperienceEntry.MaxText);
        var unit = string.IsNullOrWhiteSpace(x.Unit) ? unitFromOrg : UnitName(x.Unit);
        x.Unit = string.IsNullOrWhiteSpace(unit) ? null : Cap(unit, ExperienceEntry.MaxText);
        return x;
    }

    private static string UnitName(string raw)
    {
        var bare = Regex.Replace(raw.Trim(), @"^(?:department of|dept\.? of|school of)\s+", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        bare = Regex.Replace(bare, @"\s+(?:bölümü|bolumu|department)$", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return Catalog.MatchDepartment(bare)?.Name ?? bare;
    }

    // ------------------------------------------------------------------ yardımcılar

    private static Section? HeadOf(string line)
    {
        if (line.Length > 45) return null;
        var f = Catalog.FoldPlain(line.TrimEnd(':'));
        if (EducationHeads.Contains(f)) return Section.Education;
        if (AcademicHeads.Contains(f)) return Section.Academic;
        if (IndustryHeads.Contains(f)) return Section.Industry;
        if (GeneralExperienceHeads.Contains(f)) return Section.Experience;
        if (OtherHeads.Contains(f)) return Section.None;
        // Başka bir bölümün başlığı (YAYINLAR, PUBLICATIONS…): büyük harfle yazılmış kısa satır bölümü bitirir.
        var letters = line.Where(char.IsLetter).ToList();
        if (letters.Count >= 4 && letters.All(char.IsUpper) && !RangeRegex().IsMatch(Fold(line))) return Section.None;
        return null;
    }

    private static bool IsPageNoise(string line)
    {
        var f = Fold(line);
        return Regex.IsMatch(f, @"^page \d+ of \d+$|^sayfa \d+|curriculum vitae|ozgecmis$", RegexOptions.CultureInvariant);
    }

    private static bool IsLabelLine(string line, out string label)
    {
        var colon = line.IndexOf(':');
        label = colon is > 0 and < 25 ? Catalog.FoldPlain(line[..colon]) : "";
        return label is "thesis" or "tez" or "tez konusu" or "dissertation" or "supervisor" or "advisor" or "danisman"
            or "funding" or "gpa" or "grade" or "not ortalamasi" or "honours" or "honors" or "courses" or "dersler";
    }

    private static string AfterColon(string line) => line[(line.IndexOf(':') + 1)..].Trim();

    private static readonly HashSet<string> Places = new(StringComparer.Ordinal)
    {
        "turkey", "turkiye", "uk", "united kingdom", "england", "usa", "us", "united states", "germany", "netherlands", "france",
        "italy", "spain", "canada", "japan", "almanya", "ingiltere", "abd", "hollanda", "fransa",
    };

    private static bool IsPlace(string part)
    {
        var f = Catalog.FoldPlain(part);
        if (Places.Contains(f)) return true;
        if (Catalog.Cities.Any(c => Catalog.FoldPlain(c) == f)) return true;
        // "Istanbul & UK", "Istanbul, Turkey"
        var words = f.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length > 0 && words.All(w => Places.Contains(w) || Catalog.Cities.Any(c => Catalog.FoldPlain(c) == w));
    }

    private static (int? Start, int? StartMonth, int? End, int? EndMonth, bool Now) ReadRange(Match m)
    {
        int? Month(Group name, Group num) =>
            name.Success && MonthNames.TryGetValue(name.Value, out var v) ? v
            : num.Success && int.TryParse(num.Value, out var n) && n is >= 1 and <= 12 ? n : null;
        var start = int.TryParse(m.Groups["y1"].Value, out var y1) ? y1 : (int?)null;
        var end = m.Groups["y2"].Success && int.TryParse(m.Groups["y2"].Value, out var y2) ? y2 : (int?)null;
        var now = m.Groups["now"].Success;
        start ??= end; // "Ağu - Eyl 2026"
        if (start is int s && end is int e && e < s) end = null;
        return (start, Month(m.Groups["m1"], m.Groups["n1"]), end, Month(m.Groups["m2"], m.Groups["n2"]), now);
    }

    /// <summary>Tarih aralığından önceki ve sonraki metin.</summary>
    private static (string Before, string After) Sides(string line, Match range)
    {
        var start = Math.Min(range.Index, line.Length);
        var end = Math.Min(range.Index + range.Length, line.Length);
        static string T(string x) => Regex.Replace(x, @"\(\s*(?:expected|beklenen)?\s*\)", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
            .Trim(' ', ',', '-', '–', '—', '|', ':', '(');
        return (T(line[..start]), T(line[end..]));
    }

    /// <summary>Satırdan tarih aralığı çıkarılır. Katlanmış metindeki konum özgün satırda da aynıdır (harf sayısı korunur).</summary>
    private static string Without(string line, Match range)
    {
        var start = Math.Min(range.Index, line.Length);
        var end = Math.Min(range.Index + range.Length, line.Length);
        var s = (line[..start] + " " + line[end..]).Trim();
        s = Regex.Replace(s, @"\(\s*(?:expected|beklenen)?\s*\)", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        s = s.Trim(' ', ',', '-', '–', '—', '|', ':');
        // Dengesiz kalan parantez atılır; "Product Owner (AI/Health Tech)" olduğu gibi kalır.
        if (s.EndsWith('(')) s = s[..^1].TrimEnd();
        if (s.StartsWith(')')) s = s[1..].TrimStart();
        if (s.Count(c => c == '(') > s.Count(c => c == ')')) s += ")";
        return s;
    }

    /// <summary>Küçük harf, Türkçe harfler aksansız; uzunluk özgün metinle aynı kalır.</summary>
    private static string Fold(string raw)
    {
        var chars = raw.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            var c = chars[i] is 'İ' or 'I' ? 'i' : char.ToLowerInvariant(chars[i]);
            chars[i] = c switch
            {
                'ç' => 'c', 'ğ' => 'g', 'ı' => 'i', 'ö' => 'o', 'ş' => 's', 'ü' => 'u', 'â' => 'a', 'î' => 'i', 'û' => 'u',
                _ => c,
            };
        }
        return new string(chars);
    }

    private static string Cap(string s, int max) => s.Length <= max ? s : s[..max].TrimEnd();
}
