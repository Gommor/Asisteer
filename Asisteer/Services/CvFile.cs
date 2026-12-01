using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Asisteer.Services;

/// <summary>CV dosyasını bellekte doğrular. Profile eklenen PDF ayrıca saklanır.</summary>
public static partial class CvFile
{
    public const int MaxBytes = 5 * 1024 * 1024;

    public static bool TryRead(string fileName, byte[] bytes, out byte[]? pdf, out string? text, out string error)
    {
        pdf = null;
        text = null;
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
            if (!TryDocxText(bytes, out text))
            {
                error = "Bu Word dosyasından metin çıkmadı. PDF olarak kaydedip yeniden yükle.";
                return false;
            }
            return true;
        }

        error = "Yalnız PDF veya Word (.docx) yükle.";
        return false;
    }

    private static bool TryDocxText(byte[] bytes, out string text)
    {
        text = "";
        if (bytes.Length < 4 || bytes[0] != 0x50 || bytes[1] != 0x4B) return false;
        try
        {
            using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
            var entry = zip.GetEntry("word/document.xml");
            if (entry is null || entry.Length > 2_000_000) return false;
            using var reader = new StreamReader(entry.Open(), Encoding.UTF8);
            var buffer = new char[1_000_000];
            var read = reader.ReadBlock(buffer, 0, buffer.Length);
            var xml = new string(buffer, 0, read);
            xml = ParagraphRegex().Replace(xml, "\n");
            xml = TagRegex().Replace(xml, "");
            text = WebUtility.HtmlDecode(xml);
            // Satır sonları korunur: "Doğum tarihi: ..." gibi etiketli satırların maskelenmesi satıra dayanır.
            text = WhitespaceRegex().Replace(text, " ");
            text = BlankLinesRegex().Replace(text, "\n").Trim();
            if (text.Length > 12_000) text = text[..12_000];
            return text.Length >= 40;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    [GeneratedRegex("<w:p[ >]")]
    private static partial Regex ParagraphRegex();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex TagRegex();

    [GeneratedRegex(@"[ \t\f\v\u00A0]+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"\s*\n\s*")]
    private static partial Regex BlankLinesRegex();
}
