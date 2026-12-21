using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Asisteer.Services;

/// <summary>
/// İngilizce arayüz: sayfa çıktısındaki Türkçe arayüz metinlerini sözlükle İngilizceye çevirir.
/// Görünümlere dokunmaz; Türkçe site hiç değişmez. Yalnızca dil seçimi İngilizce olan isteklerde çalışır
/// (bkz. <see cref="ArayuzDili"/>). Çevrilenler: metin düğümleri, placeholder/title/aria-label gibi öznitelikler,
/// doğrulama mesajları (data-val-*) ve betiklerdeki dizgeler. Kullanıcı içeriği, motorun gerekçe cümleleri ve
/// yapay zekâ çıktıları sözlükte olmadığı için Türkçe kalır. translate="no" işaretli öğelere dokunulmaz.
/// Sözlük: Resources/arayuz_en.json. Anahtardaki {0}, {1} herhangi bir değeri yakalar (ör. "{0} gün kaldı").
/// </summary>
public sealed partial class ArayuzCeviri
{
    private readonly Dictionary<string, string> exact = new(StringComparer.Ordinal);
    private readonly List<Kalip> patterns = [];

    /// <summary>Geliştirmede: sözlükte bulunamayan Türkçe metinler (eksikleri bulmak için).</summary>
    public ConcurrentDictionary<string, int>? Misses { get; init; }

    /// <summary>Seçenek listelerinde çevrilmeyecek katalog değerleri (bölüm, şehir): "İletişim" bölümü arayüzdeki "İletişim" ile karışmasın.</summary>
    public IReadOnlySet<string> KeepOptions { get; init; } = new HashSet<string>();

    private sealed record Kalip(Regex Re, string En, string Anchor, int[] Order);

    public ArayuzCeviri(IReadOnlyDictionary<string, string> sozluk)
    {
        foreach (var (k0, v) in sozluk)
        {
            var k = Norm(k0);
            if (k.Length == 0 || string.IsNullOrWhiteSpace(v)) continue;
            if (!PlaceholderRx().IsMatch(k)) { exact[k] = v; continue; }
            // Kalıp: her {n} bir grup; İngilizce şablondaki {n} aynı numaralı grubun değeriyle doldurulur.
            var order = new List<int>();
            var sb = new StringBuilder("^");
            var last = 0;
            foreach (Match m in PlaceholderRx().Matches(k))
            {
                sb.Append(Regex.Escape(k[last..m.Index]));
                sb.Append("(.+?)");
                order.Add(int.Parse(m.Groups[1].Value));
                last = m.Index + m.Length;
            }
            sb.Append(Regex.Escape(k[last..])).Append('$');
            var anchor = PlaceholderRx().Split(k).Where((_, i) => i % 2 == 0).OrderByDescending(s => s.Length).First();
            patterns.Add(new Kalip(new Regex(sb.ToString(), RegexOptions.CultureInvariant), v, anchor, [.. order]));
        }
        // Uzun ve belirgin kalıplar önce denensin.
        patterns.Sort((a, b) => b.Anchor.Length.CompareTo(a.Anchor.Length));
    }

    public static Dictionary<string, string> ReadEmbedded()
    {
        using var s = typeof(ArayuzCeviri).Assembly.GetManifestResourceStream("Asisteer.arayuz_en.json")
            ?? throw new InvalidOperationException("arayuz_en.json gömülü kaynak olarak bulunamadı.");
        return JsonSerializer.Deserialize<Dictionary<string, string>>(s) ?? [];
    }

    public int Count => exact.Count + patterns.Count;

    private static string Norm(string s) => WhitespaceRx().Replace(s, " ").Trim();

    /// <summary>Tek bir metni çevirir (boşluklar sadeleştirilmiş). Bulunamazsa null.</summary>
    public string? Text(string s)
    {
        var t = Core(s);
        if (t is not null) return t;
        // "3. Eğitim", "✓ Temel bilgiler", "○ Hesap e-postanı doğrula" gibi ön ekler
        var pre = PrefixRx().Match(s);
        if (pre.Success && Core(pre.Groups[2].Value) is { } rest) return pre.Groups[1].Value + rest;
        // "Silinmiş kullanıcı ·" gibi sonda ya da başta kalan ayraç
        foreach (var sep in new[] { " ·", ":", " –" })
            if (s.Length > sep.Length && s.EndsWith(sep, StringComparison.Ordinal) && Core(s[..^sep.Length].TrimEnd()) is { } head) return head + sep;
        if (s.StartsWith("· ", StringComparison.Ordinal) && Core(s[2..]) is { } tail) return "· " + tail;
        // "Profil · Asisteer" gibi parçalı metinler: parçalardan en az biri çevrilirse
        if (s.Contains(" · ", StringComparison.Ordinal))
        {
            var parts = s.Split(" · ");
            var any = false;
            for (var i = 0; i < parts.Length; i++)
            {
                var pt = parts[i].Length > 0 ? Core(parts[i]) : null;
                if (pt is not null) { parts[i] = pt; any = true; }
            }
            if (any) return string.Join(" · ", parts);
        }
        return null;
    }

    private string? Core(string s)
    {
        if (s.Length == 0) return null;
        if (exact.TryGetValue(s, out var en)) return en;
        foreach (var p in patterns)
        {
            if (p.Anchor.Length > 0 && !s.Contains(p.Anchor, StringComparison.Ordinal)) continue;
            var m = p.Re.Match(s);
            if (!m.Success) continue;
            var values = new Dictionary<int, string>();
            for (var i = 0; i < p.Order.Length; i++)
            {
                var v = m.Groups[i + 1].Value;
                values.TryAdd(p.Order[i], exact.TryGetValue(v.Trim(), out var tv) ? tv : Dates(v) ?? v);
            }
            return PlaceholderRx().Replace(p.En, x => values.TryGetValue(int.Parse(x.Groups[1].Value), out var r) ? r : x.Value);
        }
        return Dates(s);
    }

    private static readonly string[] MonthsTr = ["Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık"];
    private static readonly string[] MonthsEn = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];
    private static readonly string[] ShortTr = ["Oca", "Şub", "Mar", "Nis", "May", "Haz", "Tem", "Ağu", "Eyl", "Eki", "Kas", "Ara"];
    private static readonly string[] ShortEn = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

    /// <summary>Tarihlerdeki Türkçe ay adları: "21 Aralık 2026", "Ağu 2022 – Şub 2023". Değişiklik yoksa null.</summary>
    private static string? Dates(string s)
    {
        var r = LongDateRx().Replace(s, m => m.Groups[1].Value + MonthsEn[Array.IndexOf(MonthsTr, m.Groups[2].Value)]);
        r = ShortDateRx().Replace(r, m => ShortEn[Array.IndexOf(ShortTr, m.Groups[1].Value)] + m.Groups[2].Value);
        return r == s ? null : r;
    }

    private string? TextOrMiss(string core)
    {
        var t = Text(core);
        if (t is null && Misses is not null && TurkishRx().IsMatch(core) && core.Length < 600) Misses.AddOrUpdate(core, 1, (_, n) => n + 1);
        return t;
    }

    // ---------------- HTML ----------------

    private static readonly HashSet<string> Void = new(StringComparer.OrdinalIgnoreCase)
        { "area", "base", "br", "col", "embed", "hr", "img", "input", "link", "meta", "source", "track", "wbr" };

    /// <summary>Bütün bir HTML belgesini (ya da parçasını) çevirir.</summary>
    public string Html(string html)
    {
        var sb = new StringBuilder(html.Length + html.Length / 8);
        var i = 0;
        string? skipTag = null;
        var skipDepth = 0;
        while (i < html.Length)
        {
            var lt = html.IndexOf('<', i);
            if (lt < 0) lt = html.Length;
            if (lt > i)
            {
                var text = html.AsSpan(i, lt - i);
                if (skipTag is null) AppendText(sb, text); else sb.Append(text);
                i = lt;
                if (i >= html.Length) break;
            }
            if (html.AsSpan(i).StartsWith("<!--"))
            {
                var end = html.IndexOf("-->", i + 4, StringComparison.Ordinal);
                end = end < 0 ? html.Length : end + 3;
                sb.Append(html, i, end - i);
                i = end;
                continue;
            }
            var close = TagEnd(html, i);
            var tag = html[i..close];
            i = close;
            var nm = TagNameRx().Match(tag);
            if (!nm.Success) { sb.Append(tag); continue; }
            var isClose = nm.Groups[1].Value == "/";
            var name = nm.Groups[2].Value.ToLowerInvariant();

            if (skipTag is not null)
            {
                sb.Append(tag);
                if (name == skipTag && !Void.Contains(name))
                {
                    if (isClose) { if (--skipDepth == 0) skipTag = null; }
                    else if (!tag.EndsWith("/>")) skipDepth++;
                }
                continue;
            }
            if (isClose) { sb.Append(tag); continue; }

            if (NoTranslateRx().IsMatch(tag))
            {
                sb.Append(tag);
                if (!Void.Contains(name) && !tag.EndsWith("/>")) { skipTag = name; skipDepth = 1; }
                continue;
            }

            sb.Append(Attributes(tag, name));
            if (name == "option")
            {
                var next = html.IndexOf('<', i);
                if (next < 0) next = html.Length;
                var opt = Norm(WebUtility.HtmlDecode(html[i..next]));
                if (KeepOptions.Contains(opt)) { sb.Append(html, i, next - i); i = next; }
                else if (Array.IndexOf(ShortTr, opt) is var mi and >= 0) { sb.Append(ShortEn[mi]); i = next; } // ay seçimi: "Ara" → "Dec"
                continue;
            }
            if (name is "script" or "style" or "textarea")
            {
                var endTag = html.IndexOf("</" + name, i, StringComparison.OrdinalIgnoreCase);
                if (endTag < 0) endTag = html.Length;
                var content = html[i..endTag];
                if (name == "script" && !tag.Contains("src=", StringComparison.OrdinalIgnoreCase)
                    && !tag.Contains("application/ld+json", StringComparison.OrdinalIgnoreCase)
                    && !tag.Contains("application/json", StringComparison.OrdinalIgnoreCase))
                    content = Js(content);
                sb.Append(content);
                i = endTag;
            }
        }
        return sb.ToString();
    }

    private static int TagEnd(string html, int start)
    {
        char q = '\0';
        for (var j = start + 1; j < html.Length; j++)
        {
            var c = html[j];
            if (q != '\0') { if (c == q) q = '\0'; continue; }
            if (c is '"' or '\'') q = c;
            else if (c == '>') return j + 1;
        }
        return html.Length;
    }

    private void AppendText(StringBuilder sb, ReadOnlySpan<char> text)
    {
        var s = text.ToString();
        var core = s.Trim();
        if (core.Length == 0 || !LetterRx().IsMatch(core)) { sb.Append(s); return; }
        var t = TextOrMiss(Norm(WebUtility.HtmlDecode(core)));
        if (t is null) { sb.Append(s); return; }
        var lead = s.Length - s.TrimStart().Length;
        var trail = s.Length - s.TrimEnd().Length;
        sb.Append(s, 0, lead).Append(WebUtility.HtmlEncode(t)).Append(s, s.Length - trail, trail);
    }

    private string Attributes(string tag, string name)
    {
        if (name == "html") return LangRx().Replace(tag, "lang=\"en\"");
        if (name == "script")
            // site.js dile göre ayrı adresten gelir (tarayıcı önbelleği iki dili karıştırmasın).
            return SiteJsRx().Replace(tag, m => m.Value.Contains('?') ? m.Value + "&amp;dil=en" : m.Value + "?dil=en");
        var isButtonInput = name == "input" && ButtonTypeRx().IsMatch(tag);
        var isMeta = name == "meta";
        return AttrRx().Replace(tag, m =>
        {
            var attr = m.Groups[1].Value.ToLowerInvariant();
            if (attr == "value" && !isButtonInput) return m.Value;
            if (attr == "content" && !isMeta) return m.Value;
            var raw = m.Groups[3].Success ? m.Groups[3].Value : m.Groups[4].Value;
            if (!LetterRx().IsMatch(raw)) return m.Value;
            var t = TextOrMiss(Norm(WebUtility.HtmlDecode(raw)));
            if (t is null) return m.Value;
            return $"{m.Groups[1].Value}=\"{WebUtility.HtmlEncode(t)}\"";
        });
    }

    // ---------------- JS ----------------

    // Betikte karşılaştırmada kullanılan değerler (ör. "Diğer" seçeneği) çevrilirse mantık bozulur.
    private static readonly HashSet<string> JsKeep = new(StringComparer.Ordinal) { "Diğer", "diğer", "tr-TR", "Mentor", "Student" };

    /// <summary>Betikteki tırnaklı dizgelerden sözlükte birebir karşılığı olanları çevirir.</summary>
    public string Js(string js) => JsStringRx().Replace(js, m =>
    {
        var q = m.Groups[1].Value;
        var body = m.Groups[2].Value;
        if (!LetterRx().IsMatch(body) || body.Contains('\\')) return m.Value;
        var core = body.Trim();
        if (core.Length == 0 || JsKeep.Contains(core)) return m.Value;
        var t = TextOrMiss(Norm(core));
        if (t is null) return m.Value;
        var lead = body.Length - body.TrimStart().Length;
        var trail = body.Length - body.TrimEnd().Length;
        var esc = t.Replace("\\", "\\\\").Replace(q, "\\" + q);
        return q + body[..lead] + esc + body[(body.Length - trail)..] + q;
    });

    [GeneratedRegex(@"\{(\d)\}")] private static partial Regex PlaceholderRx();
    [GeneratedRegex(@"^(\d{1,2}\. |[✓○~≈✗•★☆←→↗] ?)(.+)$")] private static partial Regex PrefixRx();
    [GeneratedRegex(@"\s+")] private static partial Regex WhitespaceRx();
    [GeneratedRegex(@"[A-Za-zÇĞİÖŞÜçğıöşü]")] private static partial Regex LetterRx();
    [GeneratedRegex(@"[çğıöşüÇĞİÖŞÜâî]|\b(ve|ile|bir|ya da|yok|var|yeni|merhaba|kaydet|ekle|sil|ara|gerekli|hafta|saat|durum|mesaj|proje|profil|ilan|ilanlar|tamam|kapat|devam|onay|seviye|bilgi|sayfa|tarih|kabul|davet|soru|cevap|yaz|bak|gizli|konu|uyum|uyumlu|kaldi|kalan)\b", RegexOptions.IgnoreCase)] private static partial Regex TurkishRx();
    [GeneratedRegex(@"^<(/?)([A-Za-z][A-Za-z0-9-]*)")] private static partial Regex TagNameRx();
    [GeneratedRegex(@"\stranslate\s*=\s*[""']no[""']", RegexOptions.IgnoreCase)] private static partial Regex NoTranslateRx();
    [GeneratedRegex(@"lang=""tr""")] private static partial Regex LangRx();
    [GeneratedRegex(@"src=""/js/site\.js[^""]*", RegexOptions.IgnoreCase)] private static partial Regex SiteJsRx();
    [GeneratedRegex(@"\stype\s*=\s*[""']?(submit|button|reset)", RegexOptions.IgnoreCase)] private static partial Regex ButtonTypeRx();
    [GeneratedRegex(@"(?<=\s)(placeholder|title|aria-label|alt|value|content|data-confirm|data-loading-text|data-require-msg|data-doc-label|data-skill-noun|data-val-[a-z-]+)\s*=\s*(""([^""]*)""|'([^']*)')", RegexOptions.IgnoreCase)]
    private static partial Regex AttrRx();
    [GeneratedRegex(@"(['""])((?:(?!\1)[^\\\r\n]|\\.)*)\1")] private static partial Regex JsStringRx();
    [GeneratedRegex(@"(\d{1,2} )(Ocak|Şubat|Mart|Nisan|Mayıs|Haziran|Temmuz|Ağustos|Eylül|Ekim|Kasım|Aralık)\b")] private static partial Regex LongDateRx();
    [GeneratedRegex(@"\b(Oca|Şub|Mar|Nis|May|Haz|Tem|Ağu|Eyl|Eki|Kas|Ara)( \d{4})")] private static partial Regex ShortDateRx();
}
