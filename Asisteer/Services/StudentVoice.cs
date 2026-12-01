using System.Text.RegularExpressions;

namespace Asisteer.Services;

/// <summary>
/// Kısa tanıtımı öğrencinin ağzından kurar. Modelin birinci kişi cümleleri CV'de geçiyorsa kalır.
/// Eksik kalan proje, staj ve deneyim satırları belgeden eklenir. Uydurma cümle ve kişisel satır yazılmaz.
/// </summary>
public static partial class StudentVoice
{
    public static string Intro(string? university, string? department, IReadOnlyList<string>? skills, string? modelGoal, string? cvText)
    {
        if (string.IsNullOrWhiteSpace(cvText))
        {
            var only = (modelGoal ?? "").Trim();
            if (only.Length >= 20 && IsFirstPerson(only)) return only;
            return Opening(university, department, skills);
        }

        var sentences = new List<string>();
        foreach (var sentence in SplitSentences(Opening(university, department, skills)))
            AddRicher(sentences, sentence);
        foreach (var sentence in SplitSentences(modelGoal))
        {
            if (!IsFirstPerson(sentence) || !Grounded(sentence, cvText)) continue;
            AddRicher(sentences, sentence);
        }

        var added = 0;
        foreach (var line in DetailLines(cvText))
        {
            var before = sentences.Count;
            foreach (var piece in SplitSentences(line))
                AddRicher(sentences, ToSentence(piece));
            if (sentences.Count > before) added++;
            if (added >= 4 || sentences.Count >= 8) break;
        }

        var about = About(cvText);
        if (about.Length > 0)
            sentences.RemoveAll(sentence => Covered(sentence, about));

        var ai = string.Join(' ', sentences).Trim();
        var text = about.Length > 0 && ai.Length > 0 ? about + "\n\n" + ai
            : about.Length > 0 ? about
            : ai;
        return text.Length <= 1900 ? text : Cut(text, 1900);
    }

    private static string Opening(string? university, string? department, IReadOnlyList<string>? skills)
    {
        var parts = new List<string>();
        var school = string.Join(' ', new[] { university, department }.Where(s => !string.IsNullOrWhiteSpace(s))).Trim();
        if (school.Length >= 2) parts.Add(school + " öğrencisiyim.");
        var areas = Join(skills ?? []);
        if (areas.Length >= 2) parts.Add(areas + " alanlarında çalışmaktayım.");
        return string.Join(' ', parts);
    }

    private static void AddRicher(List<string> sentences, string sentence)
    {
        sentence = EnsurePeriod(Collapse(sentence));
        if (sentence.Length < 20) return;

        for (var i = sentences.Count - 1; i >= 0; i--)
        {
            if (Covered(sentences[i], sentence) && !Covered(sentence, sentences[i]))
                sentences.RemoveAt(i);
        }
        if (sentences.Any(existing => Covered(sentence, existing))) return;
        sentences.Add(sentence);
    }

    private static bool Covered(string sentence, string existing)
    {
        var fresh = ContentTokens(sentence).ToList();
        if (fresh.Count == 0) return PromptGuard.Fold(existing).Contains(PromptGuard.Fold(sentence), StringComparison.Ordinal);
        var hay = PromptGuard.Fold(existing);
        return fresh.All(token => InText(token, hay));
    }

    private static bool InText(string token, string foldedHay)
    {
        if (foldedHay.Contains(token, StringComparison.Ordinal)) return true;
        var stem = token.Length >= 6 ? token[..^2] : token.Length >= 4 ? token[..^1] : token;
        return stem.Length >= 4 && foldedHay.Contains(stem, StringComparison.Ordinal);
    }

    private static bool Grounded(string sentence, string cvText)
    {
        var hay = PromptGuard.Fold(cvText);
        return ContentTokens(sentence).All(token => InText(token, hay));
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

    /// <summary>Hakkında bölümünün kendi metni. Başlık alınmaz; bölüm bir sonraki başlıkta biter.</summary>
    private static string About(string cv)
    {
        var parts = new List<string>();
        var collecting = false;
        foreach (var raw in cv.Split('\n'))
        {
            var line = raw.Trim();
            var folded = PromptGuard.Fold(line);
            if (!collecting)
            {
                if (!IsAboutHeader(folded)) continue;
                collecting = true;
                var rest = ValueAfterLabel(line);
                if (rest.Length > 0 && !IsContact(PromptGuard.Fold(rest))) parts.Add(rest);
                continue;
            }
            if (line.Length == 0) continue;
            if (IsSectionBreak(folded)) break;
            if (IsContact(folded)) continue;
            parts.Add(line.TrimStart('-', '*', '•', '·', '–').Trim());
        }
        return EnsurePeriod(Collapse(string.Join(' ', parts)));
    }

    private static IEnumerable<string> DetailLines(string cv)
    {
        var seen = false;
        var skipAbout = false;
        foreach (var raw in cv.Split('\n'))
        {
            var line = raw.Trim().TrimStart('-', '*', '•', '·', '–').Trim();
            if (line.Length == 0) continue;
            var folded = PromptGuard.Fold(line);
            if (IsAboutHeader(folded))
            {
                skipAbout = true;
                continue;
            }
            if (skipAbout)
            {
                if (!IsSectionBreak(folded)) continue;
                skipAbout = false;
            }
            if (!seen)
            {
                seen = true;
                if (LooksLikeName(line)) continue;
            }
            if (line.Length < 12) continue;
            if (IsContact(folded) || IsHeader(folded) || IsPersonal(folded) || IsSkillList(folded)) continue;
            yield return line;
        }
    }

    private static bool IsAboutHeader(string folded)
    {
        var text = folded.Trim().TrimEnd(':', '.', ' ');
        var label = LabelOf(folded);
        var probe = label.Length > 0 ? label : text;
        return probe is "hakkinda" or "hakkimda" or "about" or "ozet" or "summary";
    }

    private static bool IsSectionBreak(string folded)
        => IsHeader(folded) || IsSkillList(folded) || IsPersonal(folded) || GenericLabels.Contains(LabelOf(folded));

    private static bool IsContact(string folded)
        => folded.Contains('@') || folded.Contains("http") || folded.Contains("www.");

    private static string ValueAfterLabel(string line)
    {
        var colon = line.IndexOf(':');
        if (colon is <= 0 or > 40) return "";
        return line[(colon + 1)..].Trim();
    }

    private static string ToSentence(string line)
    {
        var text = Collapse(line).Trim().TrimEnd('.', '!', '?');
        var colon = text.IndexOf(':');
        if (colon is > 0 and <= 40)
        {
            var label = PromptGuard.Fold(text[..colon].Trim());
            text = GenericLabels.Contains(label)
                ? text[(colon + 1)..].Trim()
                : (text[..colon].Trim() + " " + text[(colon + 1)..].Trim());
            text = text.Trim().TrimEnd('.', '!', '?');
        }
        if (text.Length > 280) text = text[..280].Trim();
        if (text.Length == 0) return "";
        if (IsFirstPerson(text)) return text;
        return text + " üzerinde çalışmaktayım";
    }

    private static bool LooksLikeName(string line)
    {
        if (line.Length > 48 || line.Any(char.IsDigit) || line.Contains(':') || line.Contains('-')) return false;
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length is >= 2 and <= 4 && words.All(word => word.All(char.IsLetter));
    }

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
        if (label.Length == 0) return false;
        return label.StartsWith("beceri", StringComparison.Ordinal)
            || label.StartsWith("yetenek", StringComparison.Ordinal)
            || label.StartsWith("skill", StringComparison.Ordinal)
            || label.StartsWith("teknoloji", StringComparison.Ordinal)
            || label.StartsWith("arac", StringComparison.Ordinal);
    }

    private static string LabelOf(string folded)
    {
        var i = folded.IndexOf(':');
        if (i is <= 0 or > 40) return "";
        return folded[..i].Trim();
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

    private static string Cut(string text, int max)
    {
        var cut = text[..max];
        var last = cut.LastIndexOf('.');
        return (last > max / 2 ? cut[..(last + 1)] : cut).Trim();
    }

    private static readonly HashSet<string> Glue = new(StringComparer.Ordinal)
    {
        "ile", "icin", "uzerinde", "uzerine", "olarak", "daha", "once", "sonra", "gibi", "olan",
        "bunu", "buna", "bir", "hem", "veya", "ama", "ancak", "ayrica", "ozellikle", "baslica",
        "icinde", "hakkinda", "ilgili", "ben", "benim", "var", "yok", "cok", "her", "ayni", "zamanda",
        "alan", "alanda", "alaninda", "alanlarda", "alanlarinda",
        "proje", "projede", "projem", "projemi", "projemde", "projeler", "projelerde", "projelerimde", "projesi", "projesinde",
        "ders", "dersi", "dersler", "derslerde", "derslerinde", "dersini",
        "staj", "stajda", "stajim", "stajimi", "stajimda",
        "ogrenci", "ogrencisiyim", "ogrenciyim",
        "calismaktayim", "calisiyorum", "calismak", "calistim", "istiyorum", "yapmak", "yaptim", "yapiyorum",
        "aldim", "aliyorum", "yazdim", "gelistirdim", "gelistiriyorum", "ilgileniyorum", "ogreniyorum", "ogrendim",
        "kullaniyorum", "kullandim", "biliyorum", "tamamladim", "bitirdim", "edindim", "katildim",
        "surduruyorum", "okuyorum", "okumaktayim",
        "deneyim", "deneyimim", "deneyimlerim", "sirasinda", "boyunca", "kapsaminda", "birlikte", "kendi", "kendimi",
    };

    private static readonly HashSet<string> Headers = new(StringComparer.Ordinal)
    {
        "egitim", "deneyim", "deneyimler", "beceriler", "yetenekler", "skills", "projeler", "projects",
        "iletisim", "contact", "ozet", "hakkinda", "sertifikalar", "diller", "staj", "stajlar", "kurslar",
        "yayinlar", "referanslar", "hobiler", "is deneyimi",
    };

    private static readonly HashSet<string> GenericLabels = new(StringComparer.Ordinal)
    {
        "deneyim", "deneyimler", "proje", "projeler", "project", "projects", "staj", "stajlar", "internship",
        "egitim", "education", "ozet", "summary", "hakkinda", "about", "dersler", "kurslar", "yayinlar",
        "aktiviteler", "gorevler", "is deneyimi",
    };

    private static readonly string[] PersonalLabels =
    [
        "dogum", "adres", "address", "telefon", "phone", "eposta", "e-posta", "mail", "medeni", "asker",
        "ehliyet", "uyruk", "kimlik", "cinsiyet", "contact", "iletisim", "referans",
    ];

    [GeneratedRegex(@"\b(?:ogrencisiyim|ogrenciyim|calismaktayim|calisiyorum|calistim|istiyorum|yaptim|yapiyorum|ilgileniyorum|gelistirdim|gelistiriyorum|ogreniyorum|ogrendim|kullaniyorum|kullandim|biliyorum|yazdim|aldim|aliyorum|tamamladim|bitirdim|edindim|katildim|surduruyorum|okuyorum|okumaktayim)\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex FirstPersonRegex();

    [GeneratedRegex(@"[a-z0-9+#]+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TokenRegex();

    [GeneratedRegex(@"(?<=[.!?])\s+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex SentenceRegex();

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex SpaceRegex();
}
