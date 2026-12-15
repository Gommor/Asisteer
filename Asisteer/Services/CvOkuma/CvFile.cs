using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Asisteer.Services;

/// <summary>CV dosyasını bellekte doğrular. Profile eklenen PDF ayrıca saklanır.</summary>
public static partial class CvFile
{
    public const int MaxBytes = 5 * 1024 * 1024;

    /// <summary>
    /// Metni okunamayan (taranmış ya da görsel olarak kaydedilmiş) PDF için kullanıcıya gösterilen ileti. Böyle bir dosya
    /// maskelenemeyeceği için yapay zekâya gönderilmez ve profile eklenmez.
    /// </summary>
    public static string UnreadablePdfMessage(string document = "CV") =>
        $"{document} PDF'inin metni okunamadı; dosya taranmış ya da görsel olarak kaydedilmiş olabilir. Dosya yapay zekâya gönderilmedi. Metni okunabilen (metni seçilebilen) bir PDF ya da Word (.docx) dosyası yükle.";

    /// <summary>PDF'ten metin çıkıyor mu? Word dosyaları ve PDF olmayanlar için true.</summary>
    public static bool PdfHasText(byte[]? pdf) => pdf is not { Length: > 0 } || PdfText.TryExtract(pdf).Success;

    public static bool TryRead(string fileName, byte[] bytes, out byte[]? pdf, out string? text, out string error) =>
        TryRead(fileName, bytes, out pdf, out text, out _, out error);

    public static bool TryRead(string fileName, byte[] bytes, out byte[]? pdf, out string? text, out IReadOnlyList<string> links, out string error)
    {
        pdf = null;
        text = null;
        links = [];
        error = "";
        if (bytes.Length == 0 || bytes.Length > MaxBytes)
        {
            error = "PDF veya Word dosyası yükle. En fazla 5 MB.";
            return false;
        }

        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (ext == ".pdf")
        {
            if (bytes.Length < 5 || bytes[0] != (byte)'%' || bytes[1] != (byte)'P' || bytes[2] != (byte)'D' || bytes[3] != (byte)'F')
            {
                error = "Bu dosya PDF değil.";
                return false;
            }
            pdf = bytes;
            return true;
        }

        if (ext == ".docx")
        {
            if (!TryDocxText(bytes, out text, out links))
            {
                error = "Bu Word dosyasından metin çıkmadı. PDF olarak kaydedip yeniden yükle.";
                return false;
            }
            return true;
        }

        error = "Yalnız PDF veya Word (.docx) yükle.";
        return false;
    }

    private static bool TryDocxText(byte[] bytes, out string text, out IReadOnlyList<string> links)
    {
        text = "";
        links = [];
        if (bytes.Length < 4 || bytes[0] != 0x50 || bytes[1] != 0x4B) return false;
        try
        {
            using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
            var docEntry = zip.GetEntry("word/document.xml");
            if (docEntry is null || docEntry.Length > 2_000_000) return false;

            var parts = new List<string>();
            var xmlEntries = zip.Entries
                .Where(e => e.FullName.StartsWith("word/header", StringComparison.OrdinalIgnoreCase)
                            && e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                .OrderBy(e => e.FullName, StringComparer.OrdinalIgnoreCase)
                .Append(docEntry)
                .Concat(zip.Entries
                    .Where(e => e.FullName.StartsWith("word/footer", StringComparison.OrdinalIgnoreCase)
                                && e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(e => e.FullName, StringComparer.OrdinalIgnoreCase));

            foreach (var entry in xmlEntries)
            {
                if (entry.Length > 2_000_000) continue;
                var partText = ExtractXmlText(entry);
                if (!string.IsNullOrWhiteSpace(partText)) parts.Add(partText);
            }

            text = string.Join('\n', parts).Trim();
            if (text.Length > 12_000) text = text[..12_000];

            var extractedLinks = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var rels in zip.Entries.Where(e =>
                e.FullName.StartsWith("word/_rels/", StringComparison.OrdinalIgnoreCase)
                && e.FullName.EndsWith(".rels", StringComparison.OrdinalIgnoreCase)
                && e.Length <= 512_000))
            {
                using var reader = new StreamReader(rels.Open(), Encoding.UTF8);
                var xml = reader.ReadToEnd();
                foreach (Match m in RelTargetRegex().Matches(xml))
                {
                    var target = WebUtility.HtmlDecode(m.Groups[1].Value).Trim();
                    if (target.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                        || target.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                        || target.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
                    {
                        if (seen.Add(target)) extractedLinks.Add(target);
                        if (extractedLinks.Count >= 30) break;
                    }
                }
                if (extractedLinks.Count >= 30) break;
            }
            links = extractedLinks;

            return text.Length >= 40;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    private static string ExtractXmlText(ZipArchiveEntry entry)
    {
        using var reader = new StreamReader(entry.Open(), Encoding.UTF8);
        var buffer = new char[1_000_000];
        var read = reader.ReadBlock(buffer, 0, buffer.Length);
        var xml = new string(buffer, 0, read);
        xml = BreakRegex().Replace(xml, "\n");
        xml = CellOrTabRegex().Replace(xml, " ");
        xml = ParagraphRegex().Replace(xml, "\n");
        xml = TagRegex().Replace(xml, "");
        var decoded = WebUtility.HtmlDecode(xml);
        // Satır sonları korunur: "Doğum tarihi: ..." gibi etiketli satırların maskelenmesi satıra dayanır.
        decoded = WhitespaceRegex().Replace(decoded, " ");
        return BlankLinesRegex().Replace(decoded, "\n").Trim();
    }

    [GeneratedRegex("<w:p[ >]")]
    private static partial Regex ParagraphRegex();

    [GeneratedRegex("<w:br[^>]*/?>")]
    private static partial Regex BreakRegex();

    [GeneratedRegex("</w:tc>|<w:tab[^>]*/?>")]
    private static partial Regex CellOrTabRegex();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex TagRegex();

    [GeneratedRegex(@"[ \t\f\v\u00A0]+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"\s*\n\s*")]
    private static partial Regex BlankLinesRegex();

    [GeneratedRegex(@"Target=""([^""]+)""", RegexOptions.CultureInvariant)]
    private static partial Regex RelTargetRegex();
}
