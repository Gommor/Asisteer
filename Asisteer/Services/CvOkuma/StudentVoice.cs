using System.Text.RegularExpressions;

namespace Asisteer.Services;

/// <summary>
/// Kısa tanıtım: CV'deki okul, beceri, proje ve stajdan beş ile sekiz cümle.
/// Model düzgün bir metin yazdıysa o durur. Adres, telefon, doğum bilgisi ve bağlantı yazılmaz.
/// </summary>
public static partial class StudentVoice
{
    public static string Intro(string? university, string? department, IReadOnlyList<string>? skills, string? modelGoal, string? cvText)
    {
        var spoken = new List<string>();
        foreach (var sentence in ModelSentences(modelGoal, cvText))
            Add(spoken, sentence, "");

        if (spoken.Count < MinSentences && !string.IsNullOrWhiteSpace(cvText))
        {
            foreach (var sentence in SplitSentences(About(cvText)).Where(s => HasPersonVoice(s) && !IsPrivate(s)).Take(MinSentences))
                Add(spoken, sentence, "");
            foreach (var sentence in Opening(university, department, skills))
                Add(spoken, sentence, "");
            foreach (var sentence in WorkSentences(cvText))
                Add(spoken, sentence, "");
        }

        if (spoken.Count == 0)
            foreach (var sentence in Opening(university, department, skills))
                Add(spoken, sentence, "");

        if (spoken.Count > MaxSentences) spoken.RemoveRange(MaxSentences, spoken.Count - MaxSentences);
        return string.Join(' ', spoken).Trim();
    }

    /// <summary>CV Oku: kısa tanıtım, belgenin kendi metninden yazılır.</summary>
    public static string FromDocument(string? documentText, string? university, string? department, IReadOnlyList<string>? skills)
    {
        if (string.IsNullOrWhiteSpace(documentText)) return "";
        var guarded = PromptGuard.Sanitize(documentText, PdfText.MaxChars);
        return Intro(university, department, skills, null, guarded.Text);
    }

    private static void Add(List<string> sentences, string sentence, string about)
    {
        sentence = EnsurePeriod(Collapse(sentence));
        if (sentence.Length < 20 || IsPrivate(sentence)) return;
        if (about.Length > 0 && (Covered(sentence, about) || Repeats(sentence, about))) return;
        if (sentences.Any(existing => Covered(sentence, existing) || Repeats(sentence, existing))) return;
        sentences.RemoveAll(existing => Covered(existing, sentence) && !Covered(sentence, existing));
        if (IsSkillPitch(sentence) && sentences.Any(IsSkillPitch)) return;
        sentences.Add(sentence);
        if (sentences.Count > MaxSentences) sentences.RemoveRange(MaxSentences, sentences.Count - MaxSentences);
    }

    private const int MinSentences = 5;
    private const int MaxSentences = 8;

    private static bool Repeats(string sentence, string earlier)
    {
        var core = sentence.Trim().TrimEnd('.', '!', '?');
        return core.Length >= 24 && PromptGuard.Fold(earlier).Contains(PromptGuard.Fold(core), StringComparison.Ordinal);
    }

    private static IEnumerable<string> Opening(string? university, string? department, IReadOnlyList<string>? skills)
    {
        var school = string.Join(' ', new[] { university, department }.Where(s => !string.IsNullOrWhiteSpace(s))).Trim();
        if (school.Length >= 2 && !IsPrivate(school)) yield return school + " öğrencisiyim.";
        var areas = Join(skills ?? []);
        if (areas.Length >= 2) yield return areas + " alanlarında çalışmaktayım.";
    }

    private static IEnumerable<string> ModelSentences(string? modelGoal, string? cvText)
    {
        foreach (var sentence in SplitSentences(modelGoal))
        {
            if (!HasPersonVoice(sentence) || IsPrivate(sentence)) continue;
            if (!string.IsNullOrWhiteSpace(cvText) && !Grounded(sentence, cvText)) continue;
            yield return sentence;
        }
    }

    private static IEnumerable<string> WorkSentences(string cv)
    {
        var section = Section.None;
        var seen = false;
        foreach (var raw in cv.Split('\n'))
        {
            var line = raw.Trim().TrimStart('-', '*', '•', '·', '–').Trim();
            if (line.Length == 0) continue;
            var folded = PromptGuard.Fold(line);

            if (IsAboutHeader(folded)) { section = Section.About; continue; }
            if (IsAddressHeader(folded) || IsPersonal(folded)) { section = Section.Skip; continue; }
            if (section == Section.Skip)
            {
                if (!Resumes(folded)) continue;
                section = Section.Other;
            }
            if (IsHeader(folded))
            {
                section = IsWorkHeader(folded) ? Section.Work : Section.Other;
                continue;
            }
            if (section == Section.About)
            {
                if (!IsSectionBreak(folded)) continue;
                section = Section.Other;
            }
            if (!seen)
            {
                seen = true;
                if (LooksLikeName(line)) continue;
            }
            if (line.Length < 12 || IsPrivate(line) || IsSkillList(folded)) continue;
            if (section != Section.Work && !MentionsWork(folded)) continue;
            yield return ToSentence(line);
        }
    }

    /// <summary>CV'de hazır duran tanıtım. Başlıklı bölüm yoksa, tanıtım gibi duran paragraf.</summary>
    private static string About(string cv)
    {
        var headed = ProseAfterAboutHeader(cv);
        if (headed.Length > 0) return headed;
        return LooseProse(cv);
    }

    private static string ProseAfterAboutHeader(string cv)
    {
        var text = cv.Replace("\r\n", "\n").Replace('\r', '\n');
        var folded = PromptGuard.Fold(text);
        var start = -1;
        var keyLen = 0;
        foreach (var key in AboutKeys.OrderByDescending(key => key.Length))
        {
            var at = HeadingAt(folded, key, 0, allowMidLine: key.Length >= 8);
            if (at < 0 || (start >= 0 && at >= start)) continue;
            start = at;
            keyLen = key.Length;
        }
        if (start < 0) return "";

        var from = start + keyLen;
        while (from < text.Length && text[from] is ' ' or ':' or '-' or '–' or '\n') from++;
        var end = NextSection(folded, from);
        var slice = end > from ? text[from..end] : "";
        var prose = KeepProse(slice);
        return prose.Length > 900 ? Cut(prose, 900) : prose;
    }

    private static int NextSection(string folded, int from)
    {
        var end = InlineSection(folded, from);
        var line = from;
        for (var i = from; i <= folded.Length; i++)
        {
            if (i < folded.Length && folded[i] != '\n') continue;
            var content = folded[line..i].Trim();
            if (content.Length > 0 && IsSectionBreak(content)) return Math.Min(line, end);
            if (i == folded.Length) break;
            line = i + 1;
        }
        return end;
    }

    private static int InlineSection(string folded, int from)
    {
        var best = folded.Length;
        foreach (var key in new[] { "is deneyimi", "egitim", "deneyimler", "beceriler", "yetenekler", "projeler", "projects", "stajlar", "iletisim", "sertifikalar" })
        {
            var at = from;
            while (at < folded.Length)
            {
                at = folded.IndexOf(key, at, StringComparison.Ordinal);
                if (at < 0) break;
                var after = at + key.Length;
                var beforeOk = at == 0 || !char.IsLetter(folded[at - 1]);
                var afterOk = after >= folded.Length || folded[after] is ':' or '\n';
                if (beforeOk && afterOk && at < best) best = at;
                at += key.Length;
            }
        }
        return best;
    }

    private static int HeadingAt(string folded, string key, int from, bool allowMidLine)
    {
        var at = from;
        while (at >= 0 && at < folded.Length)
        {
            at = folded.IndexOf(key, at, StringComparison.Ordinal);
            if (at < 0) return -1;
            var beforeOk = at == 0 || !char.IsLetter(folded[at - 1]);
            var after = at + key.Length;
            var afterOk = after >= folded.Length || !char.IsLetter(folded[after]);
            var lineStart = at == 0 || folded[at - 1] == '\n';
            var colon = after < folded.Length && folded[after] == ':';
            if (beforeOk && afterOk && (lineStart || colon || allowMidLine)) return at;
            at += Math.Max(key.Length, 1);
        }
        return -1;
    }

    private static string LooseProse(string cv)
    {
        var best = "";
        var buf = new List<string>();
        void Flush()
        {
            var text = KeepProse(string.Join(' ', buf));
            if (text.Length > best.Length && IsLooseIntro(text)) best = text;
            buf.Clear();
        }

        foreach (var raw in cv.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            var line = raw.Trim().TrimStart('-', '*', '•', '·', '–').Trim();
            if (line.Length == 0)
            {
                if (KeepProse(string.Join(' ', buf)).Length >= 40) Flush();
                continue;
            }
            var folded = PromptGuard.Fold(line);
            if (IsHeader(folded) || IsAboutHeader(folded) || IsAddressHeader(folded) || IsPersonal(folded) || IsSkillList(folded) || IsTitleLine(line, folded))
            {
                Flush();
                continue;
            }
            if (buf.Count == 0 && LooksLikeName(line)) continue;
            buf.Add(line);
        }
        Flush();
        return best;
    }

    /// <summary>Modelin kopyaladığı tanıtım, CV metninde gerçekten geçiyorsa kullanılır.</summary>
    private static string QuotedAbout(string? modelAbout, string? cv)
    {
        if (string.IsNullOrWhiteSpace(modelAbout)) return "";
        var sentences = SplitSentences(modelAbout).Select(StripHeading).Where(sentence => sentence.Length >= 20 && !IsPrivate(sentence)).ToList();
        if (sentences.Count == 0) return "";
        if (!string.IsNullOrWhiteSpace(cv))
            sentences = sentences.Where(sentence => AppearsIn(sentence, cv)).ToList();
        return KeepProse(string.Join(' ', sentences));
    }

    private static string StripHeading(string sentence)
    {
        var folded = PromptGuard.Fold(sentence);
        foreach (var key in AboutKeys.OrderByDescending(key => key.Length))
        {
            if (!folded.StartsWith(key, StringComparison.Ordinal)) continue;
            if (folded.Length == key.Length) return "";
            if (folded[key.Length] is not (' ' or ':' or '-' or '–')) continue;
            return sentence[key.Length..].TrimStart(' ', ':', '-', '–').Trim();
        }
        return sentence;
    }

    private static bool AppearsIn(string sentence, string cv)
    {
        var needle = Collapse(PromptGuard.Fold(sentence)).TrimEnd('.', '!', '?');
        if (needle.Length < 24) return false;
        return Collapse(PromptGuard.Fold(cv)).Contains(needle, StringComparison.Ordinal);
    }

    private static string KeepProse(string text)
    {
        var kept = SplitSentences(text).Where(sentence => sentence.Length >= 20 && !IsPrivate(sentence)).ToList();
        return EnsurePeriod(Collapse(string.Join(' ', kept)));
    }

    private static bool IsLooseIntro(string text)
    {
        if (text.Length < 40 || !HasPersonVoice(text)) return false;
        var folded = PromptGuard.Fold(text);
        var count = SplitSentences(text).Count(sentence => sentence.Length >= 20);
        if (count >= 2) return true;
        return folded.Contains("ogrencisiyim", StringComparison.Ordinal)
            || folded.Contains("ogrenciyim", StringComparison.Ordinal)
            || folded.Contains("ilgilen", StringComparison.Ordinal)
            || folded.Contains("kendimi", StringComparison.Ordinal)
            || folded.Contains("hedefl", StringComparison.Ordinal)
            || folded.Contains("merak", StringComparison.Ordinal)
            || folded.Contains("odaklaniyorum", StringComparison.Ordinal)
            || folded.Contains("calisiyorum", StringComparison.Ordinal)
            || folded.Contains("calismaktayim", StringComparison.Ordinal);
    }

    private static bool HasPersonVoice(string text)
    {
        var folded = PromptGuard.Fold(text);
        return FirstPersonRegex().IsMatch(folded) || PersonEndingRegex().IsMatch(folded);
    }

    private static bool IsTitleLine(string line, string folded)
    {
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length >= 4 && words.All(word => word.Length == 1)) return true;
        if (IsWorkLabel(LabelOf(folded))) return true;
        var colon = line.IndexOf(':');
        if (colon is <= 0 or > 32) return false;
        return !HasPersonVoice(line);
    }

    private static string Cut(string text, int max)
    {
        if (text.Length <= max) return text;
        var slice = text[..max];
        var dot = slice.LastIndexOfAny(['.', '!', '?']);
        return (dot >= 40 ? slice[..(dot + 1)] : slice).Trim();
    }

    private static string ToSentence(string line)
    {
        var text = Collapse(line).Trim().TrimEnd('.', '!', '?');
        var label = "";
        var rawLabel = "";
        var colon = text.IndexOf(':');
        if (colon is > 0 and <= 40)
        {
            rawLabel = text[..colon].Trim();
            label = PromptGuard.Fold(rawLabel);
            var value = text[(colon + 1)..].Trim().TrimEnd('.', '!', '?');
            text = IsWorkLabel(label) ? value : rawLabel + " " + value;
        }
        if (text.Length > 280) text = text[..280].Trim();
        if (text.Length == 0 || IsPrivate(text)) return "";
        if (IsFirstPerson(text) || SoundsFinished(text)) return text;
        if (IsWorkLabel(label) && text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length >= 3)
            return rawLabel + " " + text + " üzerinde çalışmaktayım";
        return "";
    }

    private static bool IsSkillPitch(string sentence)
    {
        var folded = PromptGuard.Fold(sentence);
        return folded.Contains("alanlarinda calismaktayim", StringComparison.Ordinal)
            || folded.Contains("alaninda calismaktayim", StringComparison.Ordinal);
    }

    private static bool SoundsFinished(string text)
    {
        var last = PromptGuard.Fold(text).Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? "";
        return last.Length >= 5 && (last.EndsWith("dim", StringComparison.Ordinal) || last.EndsWith("dum", StringComparison.Ordinal)
            || last.EndsWith("tim", StringComparison.Ordinal) || last.EndsWith("tum", StringComparison.Ordinal)
            || last.EndsWith("yorum", StringComparison.Ordinal) || last.EndsWith("maktayim", StringComparison.Ordinal));
    }

    private static bool IsWorkLabel(string label)
    {
        if (label.Length == 0) return false;
        var first = label.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
        return first.StartsWith("proje", StringComparison.Ordinal)
            || first.StartsWith("staj", StringComparison.Ordinal)
            || first.StartsWith("bitirme", StringComparison.Ordinal)
            || first.StartsWith("deneyim", StringComparison.Ordinal);
    }

    private static bool Covered(string sentence, string existing)
    {
        var fresh = ContentTokens(sentence).ToList();
        if (fresh.Count == 0) return PromptGuard.Fold(existing).Contains(PromptGuard.Fold(sentence), StringComparison.Ordinal);
        var hay = PromptGuard.Fold(existing);
        return fresh.All(token => hay.Contains(token, StringComparison.Ordinal) || hay.Contains(Stem(token), StringComparison.Ordinal));
    }

    /// <summary>
    /// Cümle CV'ye dayanıyor mu? Deneyim ve beceri iddiası (geçmiş zaman, sayı, özel ad) kelimesi kelimesine
    /// CV'de geçmeli. İlgi ve hedef cümlesi ("... ilgi duyuyorum", "... çalışmak istiyorum") daha gevşek okunur:
    /// içerik kelimelerinin en az %70'i CV'de geçmeli ve CV'de olmayan kelimelerin hiçbiri özel ad ya da sayı olmamalı.
    /// Böylece modelin iyi kurduğu hedef cümleleri, CV'deki kelimelerle birebir aynı olmadığı için atılmaz.
    /// </summary>
    internal static bool Grounded(string sentence, string cvText)
    {
        var hay = PromptGuard.Fold(cvText);
        bool InCv(string token) => hay.Contains(token, StringComparison.Ordinal) || hay.Contains(Stem(token), StringComparison.Ordinal);
        // CV'de geçmeyen bir sayı ("5 yıl", "2019") uydurma iddiadır.
        foreach (Match number in NumberRegex().Matches(sentence))
            if (!cvText.Contains(number.Value, StringComparison.Ordinal)) return false;
        var tokens = ContentTokens(sentence).ToList();
        var missing = tokens.Where(t => !InCv(t)).ToList();
        if (missing.Count == 0) return true;
        if (!IsAspiration(sentence)) return false;
        if ((tokens.Count - missing.Count) < Math.Ceiling(tokens.Count * 0.7)) return false;
        var properNames = ProperNames(sentence).Select(PromptGuard.Fold).ToHashSet();
        return !missing.Any(m => properNames.Any(p => p.Contains(m, StringComparison.Ordinal)));
    }

    [GeneratedRegex(@"\d+")]
    private static partial Regex NumberRegex();

    private static readonly string[] AspirationMarks = ["istiyor", "ilgi duy", "ilgileniyor", "hedefliyor", "merak ediyor", "ogrenmek ist", "gelistirmek ist"];

    private static bool IsAspiration(string sentence)
    {
        var folded = PromptGuard.Fold(sentence);
        return AspirationMarks.Any(m => folded.Contains(m, StringComparison.Ordinal));
    }

    /// <summary>Cümle başı dışında büyük harfle başlayan kelimeler (kurum, ürün, kişi adları).</summary>
    private static IEnumerable<string> ProperNames(string sentence)
    {
        var words = sentence.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        for (var i = 1; i < words.Length; i++)
        {
            var w = words[i].Trim('.', ',', ';', ':', '!', '?', '"', '\'', '(', ')');
            if (w.Length > 1 && char.IsUpper(w[0])) yield return w;
        }
    }

    private static IEnumerable<string> ContentTokens(string text)
    {
        foreach (Match match in TokenRegex().Matches(PromptGuard.Fold(text)))
        {
            var token = match.Value;
            if (token.Length < 4 || Glue.Contains(token)) continue;
            yield return token;
        }
    }

    private static string Stem(string token) => token.Length >= 6 ? token[..^2] : token.Length >= 4 ? token[..^1] : token;

    private static bool MentionsWork(string folded)
    {
        foreach (Match match in TokenRegex().Matches(folded))
        {
            var token = match.Value;
            if (token.StartsWith("proje", StringComparison.Ordinal) || token.StartsWith("staj", StringComparison.Ordinal) || token.StartsWith("deneyim", StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    private static bool IsPrivate(string text)
    {
        var folded = PromptGuard.Fold(text);
        if (folded.Contains('@') || folded.Contains("http") || folded.Contains("www.")) return true;
        if (IsPersonal(folded) || IsAddressHeader(folded) || ResidenceRegex().IsMatch(folded)) return true;
        return StreetRegex().IsMatch(folded);
    }

    private static readonly string[] AboutKeys =
    [
        "hakkimda", "hakkinda", "kisisel profil", "profil ozeti", "profesyonel ozet", "kisa ozet",
        "kariyer hedefi", "kariyer hedefim", "about me", "about", "summary", "ozet", "profil", "profile",
        "tanitim", "kisa tanitim", "objective", "ben kimim", "ozet bilgi", "kisisel ozet", "kariyer ozeti",
        "amac", "hedef", "hedefim",
    ];

    private static bool IsAboutHeader(string folded)
    {
        var label = LabelOf(folded);
        var probe = (label.Length > 0 ? label : folded).Trim().TrimEnd(':', '.', '-', '–', ' ');
        return AboutKeys.Any(key => probe.Equals(key, StringComparison.Ordinal) || probe.StartsWith(key + " ", StringComparison.Ordinal));
    }

    private static bool IsAddressHeader(string folded)
    {
        var label = LabelOf(folded);
        var probe = label.Length > 0 ? label : folded.Trim().TrimEnd(':', '.', ' ');
        return probe is "adres" or "address" or "ikamet" or "ikametgah" or "konum" or "ev adresi";
    }

    private static bool Resumes(string folded)
        => IsHeader(folded) || IsAboutHeader(folded) || IsSkillList(folded) || IsWorkHeader(folded) || WorkLabels.Contains(LabelOf(folded));

    private static bool IsWorkHeader(string folded)
    {
        var text = folded.Trim().TrimEnd(':', '.', ' ');
        return text is "deneyim" or "deneyimler" or "proje" or "projeler" or "projects" or "staj" or "stajlar" or "is deneyimi";
    }

    private static bool IsSectionBreak(string folded)
        => IsHeader(folded) || IsSkillList(folded) || IsPersonal(folded) || IsAddressHeader(folded) || IsWorkHeader(folded) || IsWorkLabel(LabelOf(folded));

    private static bool IsHeader(string folded)
    {
        var text = folded.Trim().TrimEnd(':', '.', ' ');
        return Headers.Contains(text);
    }

    private static bool IsPersonal(string folded)
    {
        var label = LabelOf(folded);
        var probe = label.Length == 0 ? folded : label;
        return PersonalLabels.Any(key => probe.Contains(key, StringComparison.Ordinal));
    }

    private static bool IsSkillList(string folded)
    {
        var label = LabelOf(folded);
        return label.StartsWith("beceri", StringComparison.Ordinal)
            || label.StartsWith("yetenek", StringComparison.Ordinal)
            || label.StartsWith("skill", StringComparison.Ordinal)
            || label.StartsWith("teknoloji", StringComparison.Ordinal);
    }

    private static bool LooksLikeName(string line)
    {
        if (line.Length > 40 || line.Any(char.IsDigit) || line.Contains(':') || line.Contains('-')) return false;
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length is >= 2 and <= 3 && words.All(word => word.All(char.IsLetter));
    }

    private static string LabelOf(string folded)
    {
        var i = folded.IndexOf(':');
        if (i is <= 0 or > 40) return "";
        return folded[..i].Trim();
    }

    private static string ValueAfterLabel(string line)
    {
        var colon = line.IndexOf(':');
        if (colon is <= 0 or > 40) return "";
        return line[(colon + 1)..].Trim();
    }

    private static bool IsFirstPerson(string text) => FirstPersonRegex().IsMatch(PromptGuard.Fold(text));

    private static IEnumerable<string> SplitSentences(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) yield break;
        foreach (var part in SentenceRegex().Split(text.Trim()))
        {
            var sentence = part.Trim();
            if (sentence.Length > 0) yield return sentence;
        }
    }

    private static string Join(IReadOnlyList<string> skills)
    {
        var items = skills.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Take(8).ToList();
        if (items.Count == 0) return "";
        if (items.Count == 1) return items[0];
        return string.Join(", ", items.Take(items.Count - 1)) + " ve " + items[^1];
    }

    private static string EnsurePeriod(string text)
    {
        text = text.Trim();
        if (text.Length == 0) return "";
        return text[^1] is '.' or '!' or '?' ? text : text + ".";
    }

    private static string Collapse(string text) => SpaceRegex().Replace(text, " ").Trim();

    private enum Section { None, About, Skip, Work, Other }

    private static readonly HashSet<string> Glue = new(StringComparer.Ordinal)
    {
        "ile", "icin", "uzerinde", "uzerine", "olarak", "daha", "once", "sonra", "gibi", "olan",
        "bunu", "buna", "bir", "hem", "veya", "ama", "ancak", "ayrica", "ozellikle",
        "icinde", "hakkinda", "ilgili", "ben", "benim", "var", "yok", "cok", "her",
        "alan", "alanda", "alaninda", "alanlarda", "alanlarinda",
        "proje", "projede", "projem", "projemi", "projemde", "projeler", "projelerde", "projesi", "projesinde",
        "ders", "dersi", "dersler", "staj", "stajda", "stajim",
        "ogrenci", "ogrencisiyim", "ogrenciyim",
        "calismaktayim", "calisiyorum", "calismak", "calistim", "istiyorum", "yaptim", "yapiyorum",
        "aldim", "yazdim", "gelistirdim", "ilgileniyorum", "ogreniyorum", "kullaniyorum", "biliyorum",
        "deneyim", "deneyimim", "sirasinda", "boyunca",
    };

    private static readonly HashSet<string> Headers = new(StringComparer.Ordinal)
    {
        "egitim", "deneyim", "deneyimler", "beceriler", "yetenekler", "skills", "projeler", "projects",
        "iletisim", "contact", "ozet", "hakkinda", "hakkimda", "sertifikalar", "diller", "staj", "stajlar",
        "kurslar", "yayinlar", "referanslar", "hobiler", "is deneyimi", "adres", "address", "ikamet",
    };

    private static readonly HashSet<string> WorkLabels = new(StringComparer.Ordinal)
    {
        "deneyim", "deneyimler", "proje", "projeler", "project", "projects", "staj", "stajlar", "is deneyimi",
    };

    private static readonly string[] PersonalLabels =
    [
        "dogum", "telefon", "phone", "eposta", "e-posta", "mail", "medeni", "asker",
        "ehliyet", "uyruk", "kimlik", "cinsiyet", "referans",
    ];

    [GeneratedRegex(@"\b(?:oturuyorum|yasiyorum|ikamet)\w*", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ResidenceRegex();

    [GeneratedRegex(@"\bmah(?=\.|alle)|\bcad(?=\.|de)|\bsok(?=\.|ak)|\bbulvar\b|\bapartman\b|\bdaire\b|\bno\s*[:.]\s*\d|\b[a-z]{3,}/[a-z]{3,}", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex StreetRegex();

    [GeneratedRegex(@"\b(?:ogrencisiyim|ogrenciyim|calismaktayim|calisiyorum|calistim|istiyorum|yaptim|yapiyorum|ilgileniyorum|gelistirdim|ogreniyorum|kullaniyorum|biliyorum|yazdim|aldim|oturuyorum|yasiyorum)\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex FirstPersonRegex();

    [GeneratedRegex(@"\b[a-z0-9+#]{4,30}(?:yorum|yim)\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex PersonEndingRegex();

    [GeneratedRegex(@"[a-z0-9+#]+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TokenRegex();

    [GeneratedRegex(@"(?<=(?<!\d)[.!?])\s+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex SentenceRegex();

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex SpaceRegex();
}
