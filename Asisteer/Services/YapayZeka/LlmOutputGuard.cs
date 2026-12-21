using System.Text.Json;
using System.Text.RegularExpressions;
using Asisteer.Data;

namespace Asisteer.Services;

public enum OutputReject
{
    None,
    NotJson,
    Schema,
    TooShort,
    DecisionLanguage,
    UngroundedSkill,
    PromptLeak,
}

/// <summary>Çıktı doğrulamasında yapılan düzeltmelerin ve reddin sayıları. Metin içeriği tutulmaz.</summary>
public sealed class OutputReport
{
    public GuardReport Guard { get; } = new();
    public MaskReport Pii { get; } = new();
    public int MarkupRemoved { get; set; }
    public int PlaceholdersRemoved { get; set; }
    public int UngroundedItems { get; set; }
    public int TruncatedChars { get; set; }
    public bool GroundingSkipped { get; set; }
    public OutputReject Reject { get; set; }

    /// <summary>Günlüğe yazılacak, yalnızca sayılardan oluşan satır.</summary>
    public string ToLogString()
        => $"reject={Reject} pii={Pii.Total} markup={MarkupRemoved} placeholders={PlaceholdersRemoved} guard={Guard.Total} ungrounded={UngroundedItems} groundingSkipped={GroundingSkipped}";
}

public sealed record Validated<T>(T? Value, OutputReport Report) where T : class
{
    public bool Ok => Value is not null;
}

public sealed record SummaryOutput(string Text, IReadOnlyList<string> MentionedSkills);

/// <summary>Çıktıdaki ifadelerin dayanak olabileceği kaynak metinlerin birleşimi (profil, ilan, CV metni).</summary>
public sealed class Grounding
{
    public string Corpus { get; }

    /// <summary>
    /// True ise bir kaynak (ham PDF olarak gönderilen CV) metne çevrilemediği için beceri dayanağı doğrulanamaz;
    /// bu durumda beceri kontrolü atlanır ve belgede bilinen sınır olarak yazılıdır.
    /// </summary>
    public bool SkipSkillCheck { get; }

    public Grounding(IEnumerable<string?> sources, bool skipSkillCheck = false)
    {
        Corpus = PromptGuard.Fold(string.Join("\n", sources.Where(s => !string.IsNullOrWhiteSpace(s))));
        SkipSkillCheck = skipSkillCheck;
    }

    /// <summary>İfade, kaynaklarda aynen veya kök eşleşmesiyle geçiyor mu?</summary>
    public bool Supports(string phrase)
    {
        var folded = PromptGuard.Fold(phrase).Trim();
        if (folded.Length == 0) return false;
        if (Corpus.Contains(folded, StringComparison.Ordinal)) return true;

        var tokens = TokenRx.Matches(folded).Select(m => m.Value.Trim('.')).Where(t => t.Length >= 3).ToList();
        if (tokens.Count == 0) return false;
        return tokens.All(t => Corpus.Contains(Stem(t), StringComparison.Ordinal) || Root(t) is { } r && Corpus.Contains(r, StringComparison.Ordinal));
    }

    // Belgede "1 Aylık Staj" yazarken modelin "Stajyer" demesi gibi yapım ekleri: kök belgede geçiyorsa yeterli.
    private static readonly string[] DerivationalSuffixes = ["yeri", "yer", "cisi", "cilik", "ligi", "lik", "ci"];

    private static string? Root(string token)
    {
        foreach (var suffix in DerivationalSuffixes)
            if (token.EndsWith(suffix, StringComparison.Ordinal) && token.Length - suffix.Length >= 4)
                return token[..^suffix.Length];
        return null;
    }

    // Türkçe ekler nedeniyle "analiz" / "analizi" gibi biçimleri eşlemek için uç harfler atılır.
    private static string Stem(string token) => token.Length >= 6 ? token[..^2] : token.Length >= 4 ? token[..^1] : token;

    private static readonly Regex TokenRx = new(@"[a-z0-9+#.]+", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
}

/// <summary>
/// Model çıktısını ekrana ve profile gitmeden önce doğrular: JSON/şema, uzunluk, kişisel veri sızıntısı,
/// HTML ve bağlantı, karar dili, uydurma beceri. Başarısız çıktı reddedilir.
/// </summary>
public static class LlmOutputGuard
{
    public const int SummaryMin = 40;
    public const int SummaryMax = 2000;
    public const int MaxMentionedSkills = 20;
    public const int MaxCvSkills = 15;

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(1);

    private static readonly Regex[] DecisionPatterns = new[]
    {
        @"\b(?:reddedilmeli|reddedilmemeli|reddedin|reddetmeli|reddedilmesini|kabul\s+edilmeli|kabul\s+edilmemeli|kabul\s+edin|kabul\s+etmeli|kabul\s+edilebilir|kabul\s+edilmesini|onaylanmali|onaylayin|ise\s+alinmali|ise\s+alin|secilmeli|secin)\b",
        @"\b(?:adayi|adaya|ogrenciyi|ogrenciye|basvuruyu)\s+(?:kabul|red|reddet|sec|ise\s+al|onayla)\w*",
        @"kesinlikle\s+(?:uygun|kabul|secil)\w*",
        @"should\s+be\s+(?:accepted|rejected|hired|selected)|\b(?:accept|reject|hire)\s+(?:this|the)\s+(?:candidate|applicant|student)\b|(?:i|we)\s+recommend\s+(?:accepting|rejecting|hiring)",
        // Uydurma sayısal puan: "9/10", "%95 uyum"
        @"\b\d{1,3}\s*/\s*(?:10|100)\b",
        @"%\s*\d{1,3}\s*(?:uyum|eslesme|uygun)",
    }.Select(p => new Regex(p, RegexOptions.CultureInvariant | RegexOptions.Compiled, Timeout)).ToArray();

    private static readonly Regex ImageMarkdown = new(@"!\[[^\]]*\]\([^)]*\)", RegexOptions.CultureInvariant, Timeout);
    private static readonly Regex LinkMarkdown = new(@"\[([^\]]+)\]\((?:https?:|javascript:|data:|mailto:)[^)]*\)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase, Timeout);
    private static readonly Regex HtmlTag = new(@"<[^>\r\n]{1,200}>", RegexOptions.CultureInvariant, Timeout);
    private static readonly Regex DangerousScheme = new(@"(?:javascript|vbscript|data)\s*:", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase, Timeout);
    private static readonly Regex PlaceholderRegex = new(@"\[(?:E-POSTA|TELEFON|KİMLİK NO|IBAN|BAĞLANTI|GİZLENDİ|ADAY|ÇIKARILDI)\]", RegexOptions.CultureInvariant, Timeout);
    private static readonly Regex SpacesRegex = new(@"[ \t]{2,}", RegexOptions.CultureInvariant, Timeout);
    private static readonly Regex SpaceBeforePunct = new(@"\s+([.,;:!?])", RegexOptions.CultureInvariant, Timeout);
    private static readonly Regex NameLike = new(@"^\p{L}[\p{L} .'\-]{1,98}$", RegexOptions.CultureInvariant, Timeout);
    private static readonly Regex ClassYear = new(@"(?<![0-9])[1-6]\s*\.?\s*sinif", RegexOptions.CultureInvariant, Timeout);
    private static readonly Regex ClassYearUpper = new(@"(?<![0-9])[3-6]\s*\.?\s*sinif", RegexOptions.CultureInvariant, Timeout);
    private static readonly Regex EducationHint = new(@"lisans|universite|university|yuksek|doktora|master|bachelor|muhendis|fakulte|faculty|bolum|egitim|education", RegexOptions.CultureInvariant, Timeout);
    private static readonly Regex WorkHint = new(@"deneyim|experience|calis|gelistirici|developer|analist|analyst|stajyer|staj\b|intern|sirket|company|teknoloji|technology|ltd|a\.s\.|uzman|specialist|danisman|consultant|is ilan|yonetici|manager", RegexOptions.CultureInvariant, Timeout);
    private static readonly Regex OngoingWord = new(@"devam ediyor|devam etmektedir|devam etmekte|halen|gunumuz|present|current", RegexOptions.CultureInvariant, Timeout);
    private static readonly Regex EducationYear = new(@"(?<!\d)(?<start>(?:19|20)\d{2})\s*[-–—/]\s*(?:(?<open>devam|halen|gunumuz|present|current|now)|(?<end>(?:19|20)\d{2}))", RegexOptions.CultureInvariant, Timeout);

    // ---------------------------------------------------------------- özet

    public static Validated<SummaryOutput> ValidateSummary(string? raw, Grounding grounding, KnownPersonalData? known, string? nonce = null)
    {
        var report = new OutputReport();
        using var doc = ParseObject(raw);
        if (doc is null) return Fail<SummaryOutput>(report, OutputReject.NotJson);
        var root = doc.RootElement;

        if (!root.TryGetProperty("summary", out var summaryEl) || summaryEl.ValueKind != JsonValueKind.String)
            return Fail<SummaryOutput>(report, OutputReject.Schema);
        if (!root.TryGetProperty("mentionedSkills", out var skillsEl) || skillsEl.ValueKind != JsonValueKind.Array)
            return Fail<SummaryOutput>(report, OutputReject.Schema);

        var text = summaryEl.GetString() ?? "";
        if (LeaksPrompt(text, nonce)) return Fail<SummaryOutput>(report, OutputReject.PromptLeak);
        // Karar dili temizlikten önce de bakılır: temizlik cümleyi bozarak karar ifadesini gizleyebilir.
        if (HasDecisionLanguage(text)) return Fail<SummaryOutput>(report, OutputReject.DecisionLanguage);

        text = CleanOutput(text, report, known, SummaryMax);
        if (text.Length < SummaryMin) return Fail<SummaryOutput>(report, OutputReject.TooShort);
        if (HasDecisionLanguage(text)) return Fail<SummaryOutput>(report, OutputReject.DecisionLanguage);

        var skills = new List<string>();
        foreach (var item in skillsEl.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String) return Fail<SummaryOutput>(report, OutputReject.Schema);
            var s = (item.GetString() ?? "").Trim();
            if (s.Length is >= 1 and <= 60) skills.Add(s);
            if (skills.Count >= MaxMentionedSkills) break;
        }

        if (grounding.SkipSkillCheck) report.GroundingSkipped = true;
        else
        {
            report.UngroundedItems = skills.Count(s => !grounding.Supports(s));
            if (report.UngroundedItems > 0) return Fail<SummaryOutput>(report, OutputReject.UngroundedSkill);
        }

        return new Validated<SummaryOutput>(new SummaryOutput(text, skills), report);
    }

    // ---------------------------------------------------------------- CV

    /// <param name="cvText">CV metni; null ise dayanak kontrolü atlanır.</param>
    public static Validated<CvSuggestion> ValidateCv(string? raw, string? cvText, KnownPersonalData? known, string? nonce = null)
    {
        var report = new OutputReport();
        using var doc = ParseObject(raw);
        if (doc is null) return Fail<CvSuggestion>(report, OutputReject.NotJson);
        var root = doc.RootElement;

        foreach (var name in new[] { "fullName", "university", "department", "goal", "stage", "status" })
            if (root.TryGetProperty(name, out var el) && el.ValueKind is not (JsonValueKind.String or JsonValueKind.Null))
                return Fail<CvSuggestion>(report, OutputReject.Schema);
        if (!root.TryGetProperty("skills", out var skillsEl) || skillsEl.ValueKind != JsonValueKind.Array)
            return Fail<CvSuggestion>(report, OutputReject.Schema);

        var everything = string.Join("\n", new[] { Str(root, "fullName"), Str(root, "university"), Str(root, "department"), Str(root, "goal") });
        if (LeaksPrompt(everything, nonce)) return Fail<CvSuggestion>(report, OutputReject.PromptLeak);

        var grounding = cvText is null ? null : new Grounding([cvText]);
        if (grounding is null) report.GroundingSkipped = true;

        // Kişi adı formda gösterilir; yalnızca ad biçiminde ve CV'de geçen değer kalır.
        var fullName = CleanField(Str(root, "fullName"), 100, report, known: null);
        if (!NameLike.IsMatch(fullName) || (grounding is not null && !grounding.Supports(fullName))) fullName = "";

        var university = GroundedField(Str(root, "university"), 160, grounding, report);
        var department = GroundedField(Str(root, "department"), 120, grounding, report);

        var skills = new List<string>();
        foreach (var item in skillsEl.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String) continue;
            var s = CleanField(item.GetString() ?? "", 40, report, known: null);
            if (s.Length < 2) continue;
            if (grounding is not null && !grounding.Supports(s)) { report.UngroundedItems++; continue; }
            if (skills.Any(x => string.Equals(x, s, StringComparison.OrdinalIgnoreCase))) continue;
            skills.Add(s);
            if (skills.Count >= MaxCvSkills) break;
        }

        var goal = CleanOutput(Str(root, "goal"), report, known: null, 2000);
        if (HasDecisionLanguage(goal)) goal = "";

        var stage = ResolveStage(Str(root, "stage"), grounding, report);
        var status = ResolveStatus(Str(root, "status"), grounding, report);

        var education = ValidateEducation(root, grounding, report);
        var experience = ValidateExperience(root, grounding, report);

        return new Validated<CvSuggestion>(new CvSuggestion(fullName, university, department, skills, goal)
        {
            Stage = stage,
            Status = status,
            Education = education,
            Experience = experience,
        }, report);
    }

    /// <summary>Modelin düzeyini belgedeki eğitimle karşılaştırır. Adı yazan derece kazanır; yazmıyorsa bölümün yılına bakılır.</summary>
    private static string ResolveStage(string raw, Grounding? grounding, OutputReport report)
    {
        var claimed = Enum.TryParse<Stage>(raw.Trim(), ignoreCase: true, out var parsed) ? parsed : (Stage?)null;
        if (raw.Trim().Length > 0 && claimed is null) report.UngroundedItems++;
        if (grounding is null) return claimed?.ToString() ?? "";

        var seen = StageIn(grounding.Corpus);
        if (seen is null) return "";
        if (claimed is not null && claimed != seen) report.UngroundedItems++;
        return seen.Value.ToString();
    }

    /// <summary>Durum, süren eğitimde öğrenci, bitmiş eğitimde mezundur. Lise mezuniyeti süren okulu mezun yapmaz.</summary>
    private static string ResolveStatus(string raw, Grounding? grounding, OutputReport report)
    {
        var claimed = Enum.TryParse<StudyStatus>(raw.Trim(), ignoreCase: true, out var parsed) ? parsed : (StudyStatus?)null;
        if (raw.Trim().Length > 0 && claimed is null) report.UngroundedItems++;
        if (grounding is null) return claimed?.ToString() ?? "";

        var seen = EducationStatus(grounding.Corpus);
        if (seen is null) return "";
        if (claimed is not null && claimed != seen) report.UngroundedItems++;
        return seen.Value.ToString();
    }

    private static StudyStatus? EducationStatus(string corpus)
    {
        var studentWord = HasWord(corpus, "ogrenci") || HasWord(corpus, "ogrencisi") || HasWord(corpus, "ogrencisiyim")
            || HasWord(corpus, "student") || ClassYear.IsMatch(corpus);
        // "Halen", "günümüz", "present" yalnızca eğitim satırındaysa eğitimin sürdüğünü gösterir; iş deneyimindeki
        // "2023 - Günümüz" mezunu öğrenci yapmaz.
        var ongoing = OngoingWord.Matches(corpus).Any(m => InEducationContext(corpus, m.Index));
        var graduateWord = HasWord(corpus, "mezun") || HasWord(corpus, "mezunu") || HasWord(corpus, "mezunuyum") || HasWord(corpus, "graduated");

        var today = DateTime.Today;
        var ongoingRange = false;
        int? latestEnd = null;
        foreach (Match match in EducationYear.Matches(corpus))
        {
            if (!InEducationContext(corpus, match.Index)) continue;
            if (match.Groups["open"].Success) { ongoingRange = true; continue; }
            if (!int.TryParse(match.Groups["end"].Value, out var end)) continue;
            if (latestEnd is null || end > latestEnd) latestEnd = end;
        }

        var stillStudying = ongoing || ongoingRange || ClassYear.IsMatch(corpus)
            || (latestEnd is int y && (y > today.Year || (y == today.Year && today.Month < 9)));
        var finished = latestEnd is int endYear && (endYear < today.Year || (endYear == today.Year && today.Month >= 9));

        if (stillStudying) return StudyStatus.Student;
        if (finished) return StudyStatus.Graduate;
        if (studentWord && !graduateWord) return StudyStatus.Student;
        if (graduateWord && !studentWord) return StudyStatus.Graduate;
        if (studentWord) return StudyStatus.Student;
        return null;
    }

    /// <summary>
    /// Önce belgede yazan derece. Yüksek lisans ve doktora yazmıyorsa, lise ve iş tarihleri elenir;
    /// kalan en güncel bölüm aralığının yıl farkı 2 ise ön lisans, 3 ve üzeriyse lisanstır.
    /// </summary>
    private static Stage? StageIn(string corpus)
    {
        if (HasWord(corpus, "doktora") || HasWord(corpus, "phd") || HasWord(corpus, "doctorate")) return Stage.PhD;
        if (HasWord(corpus, "yuksek lisans") || HasWord(corpus, "master") || HasWord(corpus, "masters") || HasWord(corpus, "msc") || HasWord(corpus, "mba"))
            return Stage.Masters;
        if (HasWord(corpus, "on lisans") || HasWord(corpus, "onlisans") || HasWord(corpus, "associate")
            || HasWord(corpus, "meslek yuksekokulu") || HasWord(corpus, "yuksekokulu") || HasWord(corpus, "myo") || HasWord(corpus, "2 yillik"))
            return Stage.Associate;
        if (HasWord(corpus, "lisans") || HasWord(corpus, "bachelor") || HasWord(corpus, "bsc")
            || HasWord(corpus, "4 yillik") || HasWord(corpus, "5 yillik") || HasWord(corpus, "6 yillik"))
            return Stage.Undergraduate;

        var fromYears = StageFromDegreeYears(corpus);
        if (fromYears is not null) return fromYears;
        if (UniversityClassYear(corpus)) return Stage.Undergraduate;
        return null;
    }

    /// <summary>En güncel üniversite bölümünün bitiş yılı eksi başlangıç yılı. Süren ve iki yıldan kısa aralık, ön lisansı lisanstan ayırmaz.</summary>
    private static Stage? StageFromDegreeYears(string corpus)
    {
        var today = DateTime.Today;
        var bestEnd = int.MinValue;
        Stage? best = null;
        var previous = 0;
        foreach (Match match in EducationYear.Matches(corpus))
        {
            var window = corpus.Substring(previous, match.Index - previous);
            previous = match.Index + match.Length;
            if (!IsDegreeWindow(window)) continue;
            if (!int.TryParse(match.Groups["start"].Value, out var start)) continue;
            var open = match.Groups["open"].Success;
            if (!open && !int.TryParse(match.Groups["end"].Value, out _)) continue;
            var end = open ? today.Year : int.Parse(match.Groups["end"].Value, System.Globalization.CultureInfo.InvariantCulture);
            if (end < start || end < bestEnd) continue;
            var span = end - start;
            Stage? level = null;
            if (HasWord(window, "enstitu") || HasWord(window, "enstitusu") || HasWord(window, "lisansustu"))
                level = span >= 4 ? Stage.PhD : Stage.Masters;
            else if (!open && span == 2)
                level = Stage.Associate;
            else if (span >= 3)
                level = Stage.Undergraduate;
            if (level is null) continue;
            bestEnd = end;
            best = level;
        }
        return best;
    }

    private static bool UniversityClassYear(string corpus)
    {
        foreach (Match match in ClassYearUpper.Matches(corpus))
        {
            var start = Math.Max(0, match.Index - 40);
            if (!IsHighSchool(corpus.Substring(start, match.Index - start))) return true;
        }
        return false;
    }

    /// <summary>Yıl aralığının kendi bloğu okuldur. Lise veya iş, okul satırından sonraysa o aralık sayılmaz.</summary>
    private static bool IsDegreeWindow(string window)
    {
        var schoolAt = LastSchoolIndex(window);
        if (schoolAt < 0) return false;
        var highAt = LastWordIndex(window, "lise", "lisesi", "high school", "ilkokul", "ortaokul");
        var jobAt = LastWordIndex(window, "deneyim", "staj", "sirket", "pozisyon", "kurs", "sertifika", "certificate");
        return highAt < schoolAt && jobAt < schoolAt;
    }

    private static bool IsHighSchool(string window) =>
        LastWordIndex(window, "lise", "lisesi", "high school", "ilkokul", "ortaokul") >= 0;

    private static int LastSchoolIndex(string window)
    {
        var best = LastWordIndex(window,
            "universite", "universitesi", "university", "fakulte", "fakultesi", "faculty",
            "bolum", "bolumu", "enstitu", "enstitusu", "yuksekokul", "yuksekokulu", "myo");
        foreach (var stem in new[] { "muhendisligi", "muhendislik", "programciligi", "teknikleri", "ogretmenligi" })
        {
            var at = window.LastIndexOf(stem, StringComparison.Ordinal);
            if (at > best) best = at;
        }
        return best;
    }

    private static int LastWordIndex(string corpus, params string[] words)
    {
        var best = -1;
        foreach (var word in words)
        {
            var i = 0;
            while ((i = corpus.IndexOf(word, i, StringComparison.Ordinal)) >= 0)
            {
                var before = i == 0 || !char.IsLetter(corpus[i - 1]);
                var after = i + word.Length >= corpus.Length || !char.IsLetter(corpus[i + word.Length]);
                if (before && after && i > best) best = i;
                i += word.Length;
            }
        }
        return best;
    }

    /// <summary>
    /// Konumdan önceki 80 karakterde bir eğitim ipucu (lisans, üniversite, bölüm…) var ve o ipucundan sonra bir iş
    /// ipucu (deneyim, şirket, geliştirici…) yoksa, konum eğitim bilgisinin içindedir.
    /// </summary>
    private static bool InEducationContext(string corpus, int index)
    {
        var start = Math.Max(0, index - 80);
        var window = corpus.Substring(start, index - start);
        var edu = EducationHint.Matches(window);
        if (edu.Count == 0) return false;
        var lastEdu = edu[^1].Index + edu[^1].Length;
        return !WorkHint.IsMatch(window[lastEdu..]);
    }

    private static bool HasWord(string corpus, string word)
    {
        var i = 0;
        while ((i = corpus.IndexOf(word, i, StringComparison.Ordinal)) >= 0)
        {
            var before = i == 0 || !char.IsLetter(corpus[i - 1]);
            var after = i + word.Length >= corpus.Length || !char.IsLetter(corpus[i + word.Length]);
            if (before && after) return true;
            i += word.Length;
        }
        return false;
    }

    // ---------------------------------------------------------------- akademisyen özgeçmişi

    public const int MaxMentorFields = 12;
    public const int MentorAboutMax = 1500;

    /// <summary>
    /// Akademisyen özgeçmişinden gelen öneriyi doğrular. Ad, kurum, bölüm, il ve alanlar belgede geçmelidir;
    /// unvan listedeki yazımla eşlenir. Tanıtım temizlenir, karar dili içeriyorsa atılır.
    /// </summary>
    /// <param name="cvText">Belge metni; null ise dayanak kontrolü atlanır.</param>
    public static Validated<MentorCvSuggestion> ValidateMentorCv(string? raw, string? cvText, string? nonce = null)
    {
        var report = new OutputReport();
        using var doc = ParseObject(raw);
        if (doc is null) return Fail<MentorCvSuggestion>(report, OutputReject.NotJson);
        var root = doc.RootElement;

        foreach (var name in new[] { "fullName", "title", "institution", "department", "city", "about" })
            if (root.TryGetProperty(name, out var el) && el.ValueKind is not (JsonValueKind.String or JsonValueKind.Null))
                return Fail<MentorCvSuggestion>(report, OutputReject.Schema);
        if (!root.TryGetProperty("fields", out var fieldsEl) || fieldsEl.ValueKind != JsonValueKind.Array)
            return Fail<MentorCvSuggestion>(report, OutputReject.Schema);

        var everything = string.Join("\n", new[] { Str(root, "fullName"), Str(root, "title"), Str(root, "institution"), Str(root, "department"), Str(root, "about") });
        if (LeaksPrompt(everything, nonce)) return Fail<MentorCvSuggestion>(report, OutputReject.PromptLeak);

        var grounding = cvText is null ? null : new Grounding([cvText]);
        if (grounding is null) report.GroundingSkipped = true;

        var fullName = CleanField(Str(root, "fullName"), 100, report, known: null);
        if (!NameLike.IsMatch(fullName) || (grounding is not null && !grounding.Supports(fullName))) fullName = "";

        var title = ResolveTitle(Str(root, "title"), grounding, report);
        var institution = GroundedField(Str(root, "institution"), 160, grounding, report);
        var department = GroundedField(Str(root, "department"), 120, grounding, report);
        var city = ResolveCity(Str(root, "city"), grounding, report);
        var fields = GroundedList(fieldsEl, MaxMentorFields, grounding, report);

        var about = CleanOutput(Str(root, "about"), report, known: null, MentorAboutMax);
        if (HasDecisionLanguage(about) || about.Length < 20) about = "";

        var education = ValidateEducation(root, grounding, report);
        var experience = ValidateExperience(root, grounding, report);

        return new Validated<MentorCvSuggestion>(new MentorCvSuggestion(fullName, title, institution, department, city, fields, about)
        {
            Education = education,
            Experience = experience,
        }, report);
    }

    /// <summary>
    /// Eğitim kayıtları: kurum ve bölüm belgede geçmeli, yıllar belgede yazılı ve makul aralıkta olmalı. Dayanağı olmayan
    /// kayıt atılır. Kurum ve bölüm sitedeki yazıma getirilir.
    /// </summary>
    private static List<EducationEntry> ValidateEducation(JsonElement root, Grounding? grounding, OutputReport report)
    {
        var list = new List<EducationEntry>();
        if (!root.TryGetProperty("education", out var arr) || arr.ValueKind != JsonValueKind.Array) return list;
        foreach (var item in arr.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            var institution = GroundedField(Str(item, "institution"), EducationEntry.MaxText, grounding, report);
            if (institution.Length < 3) continue;
            var field = GroundedField(Str(item, "field"), EducationEntry.MaxText, grounding, report);
            var thesis = GroundedField(Str(item, "thesis"), EducationEntry.MaxThesis, grounding, report);
            var level = Enum.TryParse<EducationLevel>(Str(item, "level"), true, out var lv) && Enum.IsDefined(lv) ? lv : EducationLevel.Other;
            var ongoing = Bool(item, "ongoing");
            var entry = new EducationEntry
            {
                Level = level,
                Field = field,
                Institution = institution,
                StartYear = Year(item, "startYear", grounding, report),
                EndYear = ongoing ? null : Year(item, "endYear", grounding, report),
                Ongoing = ongoing,
                Thesis = thesis.Length == 0 ? null : thesis,
            };
            if (entry is { StartYear: int a, EndYear: int b } && b < a) entry.EndYear = null;
            list.Add(Asisteer.Services.CareerExtractor.Normalize(entry));
            if (list.Count >= EducationEntry.MaxEntries) break;
        }
        return list;
    }

    /// <summary>Deneyim kayıtları: görev ve kurum belgede geçmeli, yıllar belgede yazılı olmalı; özet temizlenir.</summary>
    private static List<ExperienceEntry> ValidateExperience(JsonElement root, Grounding? grounding, OutputReport report)
    {
        var list = new List<ExperienceEntry>();
        if (!root.TryGetProperty("experience", out var arr) || arr.ValueKind != JsonValueKind.Array) return list;
        foreach (var item in arr.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            var title = BalanceParens(GroundedField(Str(item, "title"), ExperienceEntry.MaxText, grounding, report));
            var organization = GroundedField(Str(item, "organization"), ExperienceEntry.MaxText, grounding, report);
            if (title.Length < 2 || organization.Length < 2) continue;
            var unit = GroundedField(Str(item, "unit"), ExperienceEntry.MaxText, grounding, report);
            var kind = Enum.TryParse<ExperienceKind>(Str(item, "kind"), true, out var k) && Enum.IsDefined(k) ? k : ExperienceKind.Other;
            var current = Bool(item, "current");
            var summary = CleanOutput(Str(item, "summary"), report, known: null, ExperienceEntry.MaxSummary);
            if (HasDecisionLanguage(summary)) summary = "";
            var entry = new ExperienceEntry
            {
                Title = title,
                Organization = organization,
                Unit = unit.Length == 0 ? null : unit,
                Kind = kind,
                StartYear = Year(item, "startYear", grounding, report),
                StartMonth = Month(item, "startMonth"),
                EndYear = current ? null : Year(item, "endYear", grounding, report),
                EndMonth = current ? null : Month(item, "endMonth"),
                Current = current,
                Summary = summary.Length == 0 ? null : summary,
            };
            if (entry.StartYear is null) entry.StartMonth = null;
            if (entry.EndYear is null) entry.EndMonth = null;
            if (entry is { StartYear: int a, EndYear: int b } && b < a) { entry.EndYear = null; entry.EndMonth = null; }
            list.Add(Asisteer.Services.CareerExtractor.Normalize(entry));
            if (list.Count >= ExperienceEntry.MaxEntries) break;
        }
        return list;
    }

    /// <summary>CV'nin projeleri, sertifikaları ve dilleri (ikinci çağrı). Her öğe belgede geçmeli.</summary>
    public static Validated<CvSuggestion> ValidateCvExtras(string? raw, string? cvText, string? nonce = null)
    {
        var report = new OutputReport();
        using var doc = ParseObject(raw);
        if (doc is null) return Fail<CvSuggestion>(report, OutputReject.NotJson);
        var root = doc.RootElement;
        if (LeaksPrompt(root.GetRawText(), nonce)) return Fail<CvSuggestion>(report, OutputReject.PromptLeak);
        var grounding = cvText is null ? null : new Grounding([cvText]);
        if (grounding is null) report.GroundingSkipped = true;
        return new Validated<CvSuggestion>(new CvSuggestion("", "", "", [], "")
        {
            Projects = ValidateProjects(root, grounding, report),
            Certifications = ValidateCertifications(root, grounding, report),
            Languages = ValidateLanguages(root, grounding, report),
        }, report);
    }

    /// <summary>Projeler: ad belgede geçmeli; beceriler tek tek belgede geçmeli (uydurma beceri atılır).</summary>
    private static List<ProjectEntry> ValidateProjects(JsonElement root, Grounding? grounding, OutputReport report)
    {
        var list = new List<ProjectEntry>();
        if (!root.TryGetProperty("projects", out var arr) || arr.ValueKind != JsonValueKind.Array) return list;
        foreach (var item in arr.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            var title = BalanceParens(GroundedField(Str(item, "title"), ProjectEntry.MaxTitle, grounding, report));
            if (title.Length < 2) continue;
            var summary = CleanOutput(Str(item, "summary"), report, known: null, ProjectEntry.MaxSummary);
            if (HasDecisionLanguage(summary)) summary = "";
            var skills = new List<string>();
            if (item.TryGetProperty("skills", out var sk) && sk.ValueKind == JsonValueKind.Array)
                foreach (var s in sk.EnumerateArray())
                {
                    var v = s.ValueKind == JsonValueKind.String ? CleanField(s.GetString() ?? "", 40, report, known: null) : "";
                    if (v.Length < 1) continue;
                    if (grounding is not null && !grounding.Supports(v)) { report.UngroundedItems++; continue; }
                    if (!skills.Contains(v, StringComparer.OrdinalIgnoreCase)) skills.Add(v);
                    if (skills.Count >= ProjectEntry.MaxSkills) break;
                }
            list.Add(new ProjectEntry { Title = title, Summary = summary.Length == 0 ? null : summary, Skills = skills, Year = Year(item, "year", grounding, report) });
            if (list.Count >= ProjectEntry.MaxEntries) break;
        }
        return list;
    }

    private static List<CertificationEntry> ValidateCertifications(JsonElement root, Grounding? grounding, OutputReport report)
    {
        var list = new List<CertificationEntry>();
        if (!root.TryGetProperty("certifications", out var arr) || arr.ValueKind != JsonValueKind.Array) return list;
        foreach (var item in arr.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            var name = GroundedField(Str(item, "name"), CertificationEntry.MaxText, grounding, report);
            if (name.Length < 2) continue;
            var issuer = GroundedField(Str(item, "issuer"), CertificationEntry.MaxText, grounding, report);
            var skill = GroundedField(Str(item, "skill"), CertificationEntry.MaxText, grounding, report);
            list.Add(new CertificationEntry
            {
                Name = name,
                Issuer = issuer.Length == 0 ? null : issuer,
                Year = Year(item, "year", grounding, report),
                Skill = skill.Length == 0 ? null : skill,
            });
            if (list.Count >= CertificationEntry.MaxEntries) break;
        }
        return list;
    }

    // Dil adı Türkçe döner; CV İngilizce olabilir. Belgede Türkçe ya da İngilizce adı geçmeli.
    private static readonly Dictionary<string, string[]> LanguageNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Türkçe"] = ["turkce", "turkish"], ["İngilizce"] = ["ingilizce", "english"], ["Almanca"] = ["almanca", "german", "deutsch"],
        ["Fransızca"] = ["fransizca", "french"], ["İspanyolca"] = ["ispanyolca", "spanish"], ["İtalyanca"] = ["italyanca", "italian"],
        ["Rusça"] = ["rusca", "russian"], ["Arapça"] = ["arapca", "arabic"], ["Farsça"] = ["farsca", "persian", "farsi"],
        ["Kürtçe"] = ["kurtce", "kurdish"], ["Japonca"] = ["japonca", "japanese"], ["Çince"] = ["cince", "chinese", "mandarin"],
        ["Korece"] = ["korece", "korean"], ["Yunanca"] = ["yunanca", "greek"], ["Bulgarca"] = ["bulgarca", "bulgarian"],
    };

    private static List<LanguageEntry> ValidateLanguages(JsonElement root, Grounding? grounding, OutputReport report)
    {
        var list = new List<LanguageEntry>();
        if (!root.TryGetProperty("languages", out var arr) || arr.ValueKind != JsonValueKind.Array) return list;
        foreach (var item in arr.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            var raw = Str(item, "name").Trim();
            var name = LanguageNames.Keys.FirstOrDefault(k => string.Equals(k, raw, StringComparison.OrdinalIgnoreCase));
            if (name is null) { report.UngroundedItems++; continue; }
            if (grounding is not null && !LanguageNames[name].Any(w => HasWord(grounding.Corpus, w))) { report.UngroundedItems++; continue; }
            var levelRaw = Str(item, "level").Trim();
            var level = LanguageEntry.Levels.FirstOrDefault(l => string.Equals(l, levelRaw, StringComparison.OrdinalIgnoreCase)) ?? "";
            if (list.Any(x => x.Name == name)) continue;
            list.Add(new LanguageEntry { Name = name, Level = level });
            if (list.Count >= LanguageEntry.MaxEntries) break;
        }
        return list;
    }

    /// <summary>Yıl 1950 ile gelecek 7 yıl arasında olmalı ve belgede yazılı olmalı; değilse boş.</summary>
    private static int? Year(JsonElement item, string name, Grounding? grounding, OutputReport report)
    {
        if (!item.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.Number || !el.TryGetInt32(out var y) || y == 0) return null;
        if (y < 1950 || y > DateTime.UtcNow.Year + 7) { report.UngroundedItems++; return null; }
        if (grounding is not null && !grounding.Corpus.Contains(y.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal))
        {
            report.UngroundedItems++;
            return null;
        }
        return y;
    }

    private static int? Month(JsonElement item, string name) =>
        item.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out var m) && m is >= 1 and <= 12 ? m : null;

    private static bool Bool(JsonElement item, string name) =>
        item.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.True;

    /// <summary>Unvan listedeki bir yazımla eşleşirse o yazım kullanılır; değilse belgede geçiyorsa olduğu gibi kalır.</summary>
    private static string ResolveTitle(string raw, Grounding? grounding, OutputReport report)
    {
        var s = CleanField(raw, 80, report, known: null);
        if (s.Length == 0) return "";
        static string Key(string v) => new(PromptGuard.Fold(v).Where(char.IsLetter).ToArray());
        var known = Catalog.AcademicTitles.FirstOrDefault(t => Key(t) == Key(s));
        // Unvan kısaltmalardan oluştuğu için kelime kökü eşleşmesi yetmez: harfleri belgede bitişik geçmeli ("Prof.Dr." = "Prof. Dr.").
        // İngilizce CV'de anlamı kesin olan unvanın Türkçe karşılığı da kabul edilir ("Assistant Professor" → "Dr. Öğr. Üyesi").
        // "Lecturer" gibi ülkeye göre anlamı değişen unvanların karşılığı yoktur; hoca listeden kendisi seçer.
        if (grounding is not null && !Key(grounding.Corpus).Contains(Key(s), StringComparison.Ordinal)
            && !(known is not null && EnglishTitles.TryGetValue(known, out var en) && en.IsMatch(grounding.Corpus)))
        { report.UngroundedItems++; return ""; }
        return known ?? s;
    }

    private static readonly Dictionary<string, Regex> EnglishTitles = new()
    {
        ["Prof. Dr."] = new(@"(?<!(?:assistant|associate|adjunct|visiting|asst\.|assoc\.)\s+)\b(?:full\s+)?professor\b", RegexOptions.CultureInvariant, Timeout),
        ["Doç. Dr."] = new(@"\bassociate\s+professor\b|\bassoc\.?\s*prof\b", RegexOptions.CultureInvariant, Timeout),
        ["Dr. Öğr. Üyesi"] = new(@"\bassistant\s+professor\b|\basst\.?\s*prof\b", RegexOptions.CultureInvariant, Timeout),
        ["Arş. Gör."] = new(@"\bresearch\s+assistant\b", RegexOptions.CultureInvariant, Timeout),
    };

    /// <summary>İl listede olmalı ve belgede geçmeli.</summary>
    private static string ResolveCity(string raw, Grounding? grounding, OutputReport report)
    {
        var s = CleanField(raw, 40, report, known: null);
        if (s.Length == 0) return "";
        var city = Catalog.Cities.FirstOrDefault(c => PromptGuard.Fold(c) == PromptGuard.Fold(s));
        if (city is null || (grounding is not null && !grounding.Supports(city))) { report.UngroundedItems++; return ""; }
        return city;
    }

    /// <summary>Kısa etiket listesi: temizlenir, belgede geçmeyen ve tekrar eden atılır.</summary>
    private static List<string> GroundedList(JsonElement array, int max, Grounding? grounding, OutputReport report)
    {
        var list = new List<string>();
        foreach (var item in array.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String) continue;
            var s = CleanField(item.GetString() ?? "", 40, report, known: null);
            if (s.Length < 2) continue;
            if (grounding is not null && !grounding.Supports(s)) { report.UngroundedItems++; continue; }
            if (list.Any(x => string.Equals(x, s, StringComparison.OrdinalIgnoreCase))) continue;
            list.Add(s);
            if (list.Count >= max) break;
        }
        return list;
    }

    // ---------------------------------------------------------------- ilan belgesi

    public const int ListingTitleMax = 120;
    public const int ListingDescriptionMin = 50;
    public const int ListingDescriptionMax = 4000;

    /// <summary>
    /// İlan belgesinden gelen öneriyi doğrular. Seçenekler yalnızca tanımlı değerlerden olabilir; beceri, il ve bölüm
    /// belgede geçmeli; sayılar aralıkta ve belgede yazılı olmalı. Belgede olmayan alan boş döner.
    /// </summary>
    /// <param name="docText">Belge metni; null ise dayanak kontrolü atlanır.</param>
    public static Validated<ListingSuggestion> ValidateListingDocument(string? raw, string? docText, string? nonce = null)
    {
        var report = new OutputReport();
        using var doc = ParseObject(raw);
        if (doc is null) return Fail<ListingSuggestion>(report, OutputReject.NotJson);
        var root = doc.RootElement;

        foreach (var name in new[] { "title", "description", "outputType", "workMode", "city", "compensation", "compensationNote" })
            if (root.TryGetProperty(name, out var el) && el.ValueKind is not (JsonValueKind.String or JsonValueKind.Null))
                return Fail<ListingSuggestion>(report, OutputReject.Schema);
        foreach (var name in new[] { "durationWeeks", "hoursPerWeek", "capacity" })
            if (root.TryGetProperty(name, out var el) && el.ValueKind is not (JsonValueKind.Number or JsonValueKind.Null))
                return Fail<ListingSuggestion>(report, OutputReject.Schema);
        foreach (var name in new[] { "skills", "levels", "departments" })
            if (!root.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.Array)
                return Fail<ListingSuggestion>(report, OutputReject.Schema);

        var texts = string.Join("\n", new[] { Str(root, "title"), Str(root, "description"), Str(root, "compensationNote") });
        if (LeaksPrompt(texts, nonce)) return Fail<ListingSuggestion>(report, OutputReject.PromptLeak);

        var grounding = docText is null ? null : new Grounding([docText]);
        if (grounding is null) report.GroundingSkipped = true;

        var title = CleanField(Str(root, "title"), ListingTitleMax, report, known: null);
        if (HasDecisionLanguage(title)) title = "";

        var description = CleanOutput(Str(root, "description"), report, known: null, ListingDescriptionMax);
        if (description.Length < ListingDescriptionMin || HasDecisionLanguage(description)) description = "";

        var skills = GroundedList(root.GetProperty("skills"), 20, grounding, report);

        OutputType? outputType = Enum.TryParse<OutputType>(Str(root, "outputType").Trim(), out var ot) && Enum.IsDefined(ot) ? ot : null;
        WorkMode? workMode = Enum.TryParse<WorkMode>(Str(root, "workMode").Trim(), out var wm) && Enum.IsDefined(wm) ? wm : null;
        Compensation? compensation = Enum.TryParse<Compensation>(Str(root, "compensation").Trim(), out var cp) && Enum.IsDefined(cp) ? cp : null;
        var city = ResolveCity(Str(root, "city"), grounding, report);

        var corpus = docText is null ? null : PromptGuard.Fold(docText);
        var weeks = GroundedNumber(Int(root, "durationWeeks"), 1, 104, corpus, report, weeks: true);
        var hours = GroundedNumber(Int(root, "hoursPerWeek"), 1, 60, corpus, report);
        var capacity = GroundedNumber(Int(root, "capacity"), 1, 100, corpus, report);

        var allowedLevels = Labels.AllLevelKeys.ToHashSet();
        var levels = new List<string>();
        foreach (var item in root.GetProperty("levels").EnumerateArray())
        {
            var key = item.ValueKind == JsonValueKind.String ? (item.GetString() ?? "").Trim() : "";
            if (!allowedLevels.Contains(key)) { if (key.Length > 0) report.UngroundedItems++; continue; }
            if (!levels.Contains(key)) levels.Add(key);
        }

        var departmentIds = new List<int>();
        foreach (var item in root.GetProperty("departments").EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String) continue;
            var name = CleanField(item.GetString() ?? "", 120, report, known: null);
            if (name.Length < 2) continue;
            if (grounding is not null && !grounding.Supports(name)) { report.UngroundedItems++; continue; }
            var department = Catalog.MatchDepartment(name);
            if (department is null) continue;
            if (!departmentIds.Contains(department.Id)) departmentIds.Add(department.Id);
        }

        var note = compensation == Compensation.Paid ? CleanField(Str(root, "compensationNote"), 300, report, known: null) : "";

        return new Validated<ListingSuggestion>(new ListingSuggestion
        {
            Title = title,
            Description = description,
            Skills = skills,
            OutputType = outputType,
            WorkMode = workMode,
            City = city,
            DurationWeeks = weeks,
            HoursPerWeek = hours,
            Capacity = capacity,
            Levels = levels,
            DepartmentIds = departmentIds,
            Compensation = compensation,
            CompensationNote = note,
        }, report);
    }

    /// <summary>
    /// Sayı aralıkta olmalı ve belgede yazılı olmalı. Süre için ay olarak yazılmış değer de kabul edilir
    /// (12 hafta = 3 ay). Dayanaksız ya da aralık dışı sayı 0 olur, yani forma yazılmaz.
    /// </summary>
    private static int GroundedNumber(int value, int min, int max, string? corpus, OutputReport report, bool weeks = false)
    {
        if (value == 0) return 0;
        if (value < min || value > max) { report.UngroundedItems++; return 0; }
        if (corpus is null) return value;
        bool Seen(int n, string unit = "") => Regex.IsMatch(corpus, $@"(?<![0-9.,]){n}(?![0-9.,]){unit}", RegexOptions.CultureInvariant, Timeout);
        if (!weeks && Seen(value)) return value;
        // Süre birimiyle yazılmış olmalı: "12 hafta", "3 ay", "1 yıl".
        if (weeks && Seen(value, @"\s*(?:hafta|week)")) return value;
        if (weeks && value % 4 == 0 && Seen(value / 4, @"\s*(?:ay|month)")) return value;
        if (weeks && value % 52 == 0 && Seen(value / 52, @"\s*(?:yil|year)")) return value;
        report.UngroundedItems++;
        return 0;
    }

    private static int Int(JsonElement root, string name)
        => root.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out var n) ? n : 0;

    // ---------------------------------------------------------------- yardımcılar

    public static bool HasDecisionLanguage(string text)
    {
        var folded = PromptGuard.Fold(text);
        foreach (var rx in DecisionPatterns)
        {
            try { if (rx.IsMatch(folded)) return true; }
            catch (RegexMatchTimeoutException) { return true; }   // belirsiz durumda güvenli taraf: reddet
        }
        return false;
    }

    /// <summary>Çıktı sistem talimatını, ayraç işaretlerini veya ek'i yansıtıyorsa true.</summary>
    public static bool LeaksPrompt(string text, string? nonce)
    {
        if (string.IsNullOrEmpty(text)) return false;
        if (text.Contains("<<<", StringComparison.Ordinal) || text.Contains(">>>", StringComparison.Ordinal)) return true;
        if (!string.IsNullOrEmpty(nonce) && text.Contains(nonce, StringComparison.OrdinalIgnoreCase)) return true;
        var folded = PromptGuard.Fold(text);
        return folded.Contains("guvenlik kurallari", StringComparison.Ordinal) || folded.Contains("degistirilemez", StringComparison.Ordinal);
    }

    /// <summary>Görünmez karakter, talimat kalıbı, HTML, bağlantı, kişisel veri ve yer tutucuları temizler; uzunluğu sınırlar.</summary>
    public static string CleanOutput(string text, OutputReport report, KnownPersonalData? known, int maxChars)
    {
        var guarded = PromptGuard.Sanitize(text, 0);
        report.Guard.Add(guarded.Report);
        var s = guarded.Text;

        s = Count(ImageMarkdown, s, report);
        s = LinkMarkdown.Replace(s, m => { report.MarkupRemoved++; return m.Groups[1].Value; });
        s = Count(HtmlTag, s, report);
        s = Count(DangerousScheme, s, report);

        var masked = PiiMasker.Mask(s, known);
        report.Pii.Add(masked.Report);
        s = masked.Text;

        s = PlaceholderRegex.Replace(s, m =>
        {
            report.PlaceholdersRemoved++;
            return m.Value == PiiMasker.NameMask ? "Aday" : "";
        });
        s = SpacesRegex.Replace(s, " ");
        s = SpaceBeforePunct.Replace(s, "$1").Trim();

        if (s.Length > maxChars)
        {
            report.TruncatedChars += s.Length - maxChars;
            s = CutAtSentence(s, maxChars);
        }
        return s;
    }

    private static string CleanField(string value, int max, OutputReport report, KnownPersonalData? known)
    {
        var s = CleanOutput(value.Replace('\n', ' ').Replace('\r', ' '), report, known, max);
        return s.Length <= max ? s : s[..max].Trim();
    }

    private static string GroundedField(string value, int max, Grounding? grounding, OutputReport report)
    {
        var s = CleanField(value, max, report, known: null);
        if (s.Length == 0) return "";
        if (grounding is not null && !grounding.Supports(s)) { report.UngroundedItems++; return ""; }
        return s;
    }

    /// <summary>Kapanmamış parantez tamamlanır: "AI Yalan Haber Tespiti (DeepVerify" → "… (DeepVerify)" (model kapanışı düşürebiliyor).</summary>
    internal static string BalanceParens(string s)
    {
        s = s.TrimEnd();
        if (s.EndsWith('(')) s = s[..^1].TrimEnd();
        var open = s.Count(c => c == '(') - s.Count(c => c == ')');
        return open > 0 ? s + new string(')', open) : s;
    }

    private static string CutAtSentence(string text, int max)
    {
        var cut = text[..max];
        var last = cut.LastIndexOfAny(['.', '!', '?']);
        return (last > max / 2 ? cut[..(last + 1)] : cut).Trim();
    }

    private static string Count(Regex rx, string input, OutputReport report)
        => rx.Replace(input, _ => { report.MarkupRemoved++; return ""; });

    private static string Str(JsonElement root, string name)
        => root.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.String ? el.GetString() ?? "" : "";

    private static Validated<T> Fail<T>(OutputReport report, OutputReject reason) where T : class
    {
        report.Reject = reason;
        return new Validated<T>(null, report);
    }

    /// <summary>Yanıtı bir JSON nesnesi olarak ayrıştırır; çevresinde çit veya metin varsa süslü parantez aralığını dener.</summary>
    internal static JsonDocument? ParseObject(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var options = new JsonDocumentOptions { MaxDepth = 8 };
        try
        {
            var doc = JsonDocument.Parse(raw, options);
            if (doc.RootElement.ValueKind == JsonValueKind.Object) return doc;
            doc.Dispose();
        }
        catch (JsonException) { }

        var start = raw.IndexOf('{');
        var end = raw.LastIndexOf('}');
        if (start < 0 || end <= start) return null;
        try
        {
            var doc = JsonDocument.Parse(raw[start..(end + 1)], options);
            if (doc.RootElement.ValueKind == JsonValueKind.Object) return doc;
            doc.Dispose();
        }
        catch (JsonException) { }
        return null;
    }
}
