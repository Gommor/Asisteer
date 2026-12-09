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
    NoValidIds,
}

/// <summary>Çıktı doğrulamasında yapılan düzeltmelerin ve reddin sayıları. Metin içeriği tutulmaz.</summary>
public sealed class OutputReport
{
    public GuardReport Guard { get; } = new();
    public MaskReport Pii { get; } = new();
    public int MarkupRemoved { get; set; }
    public int PlaceholdersRemoved { get; set; }
    public int UngroundedItems { get; set; }
    public int InvalidIds { get; set; }
    public int TruncatedChars { get; set; }
    public bool GroundingSkipped { get; set; }
    public OutputReject Reject { get; set; }

    /// <summary>Günlüğe yazılacak, yalnızca sayılardan oluşan satır.</summary>
    public string ToLogString()
        => $"reject={Reject} pii={Pii.Total} markup={MarkupRemoved} placeholders={PlaceholdersRemoved} guard={Guard.Total} ungrounded={UngroundedItems} invalidIds={InvalidIds} groundingSkipped={GroundingSkipped}";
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
        return tokens.All(t => Corpus.Contains(Stem(t), StringComparison.Ordinal));
    }

    // Türkçe ekler nedeniyle "analiz" / "analizi" gibi biçimleri eşlemek için uç harfler atılır.
    private static string Stem(string token) => token.Length >= 6 ? token[..^2] : token.Length >= 4 ? token[..^1] : token;

    private static readonly Regex TokenRx = new(@"[a-z0-9+#.]+", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
}

/// <summary>
/// Model çıktısını ekrana ve profile gitmeden önce doğrular: JSON/şema, uzunluk, kişisel veri sızıntısı,
/// HTML ve bağlantı, karar dili, uydurma beceri ve sıralamada yabancı kimlik. Başarısız çıktı reddedilir.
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

    /// <param name="cvText">CV metni; null ise (ham PDF) dayanak kontrolü atlanır.</param>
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

        return new Validated<CvSuggestion>(new CvSuggestion(fullName, university, department, skills, goal)
        {
            Stage = stage,
            Status = status,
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
        var ongoing = HasWord(corpus, "devam ediyor") || HasWord(corpus, "devam etmektedir") || HasWord(corpus, "devam etmekte")
            || HasWord(corpus, "halen") || HasWord(corpus, "gunumuz") || HasWord(corpus, "present") || HasWord(corpus, "current");
        var graduateWord = HasWord(corpus, "mezun") || HasWord(corpus, "mezunu") || HasWord(corpus, "mezunuyum") || HasWord(corpus, "graduated");

        var today = DateTime.Today;
        var ongoingRange = false;
        int? latestEnd = null;
        foreach (Match match in EducationYear.Matches(corpus))
        {
            var windowStart = Math.Max(0, match.Index - 80);
            var window = corpus.Substring(windowStart, match.Index - windowStart);
            if (!EducationHint.IsMatch(window) && !EducationHint.IsMatch(match.Value)) continue;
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

    // ---------------------------------------------------------------- sıralama

    /// <summary>Yalnızca gönderilen ilan kimliklerinden oluşan sıra döner; yabancı ve tekrar eden kimlikler atılır.</summary>
    public static Validated<IReadOnlyList<Guid>> ValidateRank(string? raw, IReadOnlyCollection<Guid> allowed)
    {
        var report = new OutputReport();
        using var doc = ParseObject(raw);
        if (doc is null) return Fail<IReadOnlyList<Guid>>(report, OutputReject.NotJson);
        if (!doc.RootElement.TryGetProperty("order", out var arr) || arr.ValueKind != JsonValueKind.Array)
            return Fail<IReadOnlyList<Guid>>(report, OutputReject.Schema);

        var allowedSet = allowed.ToHashSet();
        var seen = new HashSet<Guid>();
        var ordered = new List<Guid>();
        foreach (var item in arr.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String || !Guid.TryParse(item.GetString(), out var id) || !allowedSet.Contains(id) || !seen.Add(id))
            {
                report.InvalidIds++;
                continue;
            }
            ordered.Add(id);
        }
        if (ordered.Count == 0) return Fail<IReadOnlyList<Guid>>(report, OutputReject.NoValidIds);
        return new Validated<IReadOnlyList<Guid>>(ordered, report);
    }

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
