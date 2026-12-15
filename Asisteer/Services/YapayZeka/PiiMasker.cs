using System.Text;
using System.Text.RegularExpressions;
using Asisteer.Data;

namespace Asisteer.Services;

/// <summary>Modele gitmeden önce yakalanan kişisel veri sayıları. Değerler burada tutulmaz.</summary>
public sealed class MaskReport
{
    public int Emails { get; set; }
    public int Phones { get; set; }
    public int NationalIds { get; set; }
    public int Ibans { get; set; }
    public int Links { get; set; }
    public int PersonalLines { get; set; }
    public int NameHits { get; set; }

    public int Total => Emails + Phones + NationalIds + Ibans + Links + PersonalLines + NameHits;

    public void Add(MaskReport other)
    {
        Emails += other.Emails;
        Phones += other.Phones;
        NationalIds += other.NationalIds;
        Ibans += other.Ibans;
        Links += other.Links;
        PersonalLines += other.PersonalLines;
        NameHits += other.NameHits;
    }

    /// <summary>Kullanıcıya gösterilen kısa özet. Hiç gizleme yoksa boş döner.</summary>
    public string Describe()
    {
        var parts = new List<string>();
        if (Emails > 0) parts.Add($"{Emails} e-posta");
        if (Phones > 0) parts.Add($"{Phones} telefon");
        if (NationalIds > 0) parts.Add($"{NationalIds} kimlik numarası");
        if (Ibans > 0) parts.Add($"{Ibans} IBAN");
        if (Links > 0) parts.Add($"{Links} bağlantı");
        if (PersonalLines > 0) parts.Add($"{PersonalLines} kişisel satır");
        if (NameHits > 0) parts.Add($"{NameHits} ad geçişi");
        return string.Join(", ", parts);
    }
}

/// <summary>Profilden bilinen kişisel değerler. Metinde geçtikleri her yerde gizlenir.</summary>
public sealed record KnownPersonalData(string? FullName, IReadOnlyCollection<string?>? Emails = null, IReadOnlyCollection<string?>? Links = null)
{
    /// <summary>Öğrenci profilinden bilinen ad, e-posta ve bağlantılar. Hesap e-postası yüklüyse ayrıca verilir.</summary>
    public static KnownPersonalData ForStudent(StudentProfile profile, string? accountEmail = null)
        => new(profile.FullName,
            [profile.ContactEmail, accountEmail ?? profile.User?.Email],
            [profile.GithubUrl, .. profile.OtherLinkList]);

    /// <summary>Akademisyen profilinden bilinen ad, hesap e-postası ve bağlantılar.</summary>
    public static KnownPersonalData ForMentor(MentorProfile? profile, string? accountEmail = null)
        => new(string.IsNullOrWhiteSpace(profile?.FullName) ? null : profile.FullName,
            [accountEmail],
            profile is null ? [] : [.. profile.LinkList]);
}

public sealed record MaskResult(string Text, MaskReport Report);

/// <summary>
/// Kişisel veriyi modele gitmeden önce yer tutucuyla değiştirir: e-posta, telefon, T.C. kimlik no, IBAN,
/// bağlantılar, etiketli kişisel satırlar ve profilden bilinen ad. Serbest metindeki adres ve tanınmayan
/// adlar kuralla yakalanamaz; bu sınır belgede açıkça yazılıdır.
/// </summary>
public static partial class PiiMasker
{
    public const string EmailMask = "[E-POSTA]";
    public const string PhoneMask = "[TELEFON]";
    public const string NationalIdMask = "[KİMLİK NO]";
    public const string IbanMask = "[IBAN]";
    public const string LinkMask = "[BAĞLANTI]";
    public const string HiddenMask = "[GİZLENDİ]";
    public const string NameMask = "[ADAY]";

    /// <param name="maskKnownName">CV okumada ad forma yazılacağı için false verilir; diğer her şey yine gizlenir.</param>
    public static MaskResult Mask(string? text, KnownPersonalData? known = null, bool maskKnownName = true)
    {
        var report = new MaskReport();
        if (string.IsNullOrEmpty(text)) return new MaskResult("", report);
        var result = text;

        if (known is not null)
        {
            foreach (var email in known.Emails ?? [])
                result = ReplaceLiteral(result, email, EmailMask, () => report.Emails++);
            foreach (var link in known.Links ?? [])
                result = ReplaceLiteral(result, link, LinkMask, () => report.Links++);
        }

        result = LabeledLineRegex().Replace(result, m =>
        {
            report.PersonalLines++;
            return m.Groups["label"].Value + HiddenMask;
        });
        result = EmailRegex().Replace(result, _ => { report.Emails++; return EmailMask; });
        result = LinkRegex().Replace(result, _ => { report.Links++; return LinkMask; });
        result = IbanRegex().Replace(result, _ => { report.Ibans++; return IbanMask; });
        result = NationalIdRegex().Replace(result, m =>
        {
            if (!IsValidNationalId(m.Value)) return m.Value;
            report.NationalIds++;
            return NationalIdMask;
        });
        result = TrPhoneRegex().Replace(result, _ => { report.Phones++; return PhoneMask; });
        result = IntlPhoneRegex().Replace(result, _ => { report.Phones++; return PhoneMask; });

        // Ad en son gizlenir: e-posta, bağlantı ve etiketli satırlar zaten gitmiş olduğundan sayılar temiz kalır.
        if (known is not null && maskKnownName) result = MaskName(result, known.FullName, report);
        return new MaskResult(result, report);
    }

    /// <summary>T.C. kimlik numarası sağlama toplamı. Rastgele 11 haneli sayıları maskelememek için kullanılır.</summary>
    public static bool IsValidNationalId(string value)
    {
        if (value.Length != 11 || value[0] == '0' || !value.All(char.IsAsciiDigit)) return false;
        var d = value.Select(c => c - '0').ToArray();
        var odd = d[0] + d[2] + d[4] + d[6] + d[8];
        var even = d[1] + d[3] + d[5] + d[7];
        var tenth = ((odd * 7 - even) % 10 + 10) % 10;
        if (d[9] != tenth) return false;
        return d.Take(10).Sum() % 10 == d[10];
    }

    private static string ReplaceLiteral(string text, string? value, string mask, Action onHit)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length < 4) return text;
        var pattern = Regex.Escape(value.Trim());
        return Regex.Replace(text, pattern, _ => { onHit(); return mask; }, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
    }

    private static string MaskName(string text, string? fullName, MaskReport report)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return text;
        var result = text;
        foreach (var token in NameSplitRegex().Split(fullName).Where(t => t.Length >= 3).Distinct())
        {
            var pattern = $@"(?<![\p{{L}}\p{{N}}]){TurkishCaseInsensitive(token)}(?![\p{{L}}\p{{N}}])";
            result = Regex.Replace(result, pattern, _ => { report.NameHits++; return NameMask; }, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        }
        // Ad ve soyad yan yana geçtiğinde tek yer tutucu kalsın.
        return AdjacentNameMaskRegex().Replace(result, NameMask);
    }

    /// <summary>İ, I, ı, i dördünü birbirine eşler; diğer harflerde büyük ve küçük biçimi kabul eder.</summary>
    private static string TurkishCaseInsensitive(string token)
    {
        var sb = new StringBuilder();
        foreach (var c in token)
        {
            var set = new HashSet<char>
            {
                c, char.ToLower(c, Catalog.Tr), char.ToUpper(c, Catalog.Tr), char.ToLowerInvariant(c), char.ToUpperInvariant(c),
            };
            if (set.Overlaps(['i', 'İ', 'ı', 'I'])) set.UnionWith(['i', 'İ', 'ı', 'I']);
            if (set.Count == 1) sb.Append(Regex.Escape(c.ToString()));
            else sb.Append('[').Append(string.Concat(set.Select(ch => Regex.Escape(ch.ToString())))).Append(']');
        }
        return sb.ToString();
    }

    [GeneratedRegex(@"[^\p{L}]+")]
    private static partial Regex NameSplitRegex();

    // Yalnızca aynı satırdaki bitişik yer tutucuları birleştirir; satır sonunu yutmaz.
    [GeneratedRegex(@"\[ADAY\](?:[ \t]+\[ADAY\])+")]
    private static partial Regex AdjacentNameMaskRegex();

    [GeneratedRegex(@"[\p{L}\p{N}._%+\-]+@[\p{L}\p{N}.\-]+\.\p{L}{2,}", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"(?:https?://|www\.)[^\s<>""')\]]+|\b(?:linkedin|github|gitlab|twitter|instagram|facebook|medium|kaggle|behance|orcid|researchgate|scholar\.google)\.[a-z.]{2,}/[^\s<>""')\]]*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex LinkRegex();

    [GeneratedRegex(@"\bTR\d{2}(?:\s?\d{4}){5}\s?\d{2}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex IbanRegex();

    [GeneratedRegex(@"(?<!\d)[1-9]\d{10}(?!\d)", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex NationalIdRegex();

    [GeneratedRegex(@"(?<![\d+])(?:(?:\+90|0090|90)[\s.\-]?)?\(?0?[2-5]\d{2}\)?[\s.\-]?\d{3}[\s.\-]?\d{2}[\s.\-]?\d{2}(?!\d)", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TrPhoneRegex();

    [GeneratedRegex(@"(?<![\w+])(?:\+|00)\d{1,3}[\s.\-]?\(?\d{1,4}\)?(?:[\s.\-]?\d{2,4}){2,4}(?!\d)", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex IntlPhoneRegex();

    /// <summary>"Doğum tarihi: ...", "Adres: ..." gibi etiketli satırların değerini gizler. Etiket kalır.</summary>
    [GeneratedRegex(
        @"(?<label>^[ \t]*(?:do[ğg]um[ \t]+(?:tar[iİıI]h[iİıI]|yer[iİıI])|do[ğg]um|adres|[iİ]kamet(?:gah)?|meden[iİıI][ \t]+(?:hal|durum)\w*|uyru[kğ]\w*|m[iİıI]ll[iİıI]yet|askerl[iİıI]k(?:[ \t]+durumu)?|ehl[iİıI]yet|s[uü]r[uü]c[uü][ \t]+belges[iİıI]|t\.?[ \t]?c\.?[ \t]*(?:k[iİıI]ml[iİıI]k)?[ \t]*(?:no|numaras[ıIiİ])?|k[iİıI]ml[iİıI]k[ \t]+(?:no|numaras[ıIiİ])|c[iİıI]ns[iİıI]yet|date[ \t]+of[ \t]+b[iİıI]rth|b[iİıI]rth[ \t]+(?:date|place)|address|nat[iİıI]onal[iİıI]ty|mar[iİıI]tal[ \t]+status|gender)[ \t]*[:：\-–][ \t]*)[^\r\n]{1,160}",
        RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex LabeledLineRegex();
}
