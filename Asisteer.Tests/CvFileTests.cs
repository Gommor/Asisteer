using System.IO.Compression;
using System.Text;
using Asisteer.Services;

namespace Asisteer.Tests;

public class CvFileTests
{
    private static byte[] Docx(params string[] paragraphs)
    {
        var xml = "<w:document><w:body>" + string.Concat(paragraphs.Select(p => $"<w:p><w:r><w:t>{p}</w:t></w:r></w:p>")) + "</w:body></w:document>";
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = zip.CreateEntry("word/document.xml");
            using var w = new StreamWriter(entry.Open(), new UTF8Encoding(false));
            w.Write(xml);
        }
        return ms.ToArray();
    }

    [Fact]
    public void Docx_text_keeps_line_breaks_so_labelled_lines_can_be_masked()
    {
        var bytes = Docx("Doğum Tarihi: 01.01.2000", "Beceriler: Python, SQL, veri analizi", "Adres: Örnek Mah. No 1");
        Assert.True(CvFile.TryRead("cv.docx", bytes, out _, out var text, out var error), error);

        Assert.Contains("\n", text);
        var masked = PiiMasker.Mask(text);
        Assert.DoesNotContain("01.01.2000", masked.Text);
        Assert.DoesNotContain("Örnek Mah", masked.Text);
        Assert.Contains("Beceriler: Python, SQL, veri analizi", masked.Text);
    }

    [Fact]
    public void Rejects_fake_pdf_wrong_extension_and_oversized_files()
    {
        Assert.False(CvFile.TryRead("cv.pdf", "bu pdf degil, düz metin"u8.ToArray(), out _, out _, out _));
        Assert.False(CvFile.TryRead("cv.exe", [1, 2, 3, 4, 5], out _, out _, out _));
        Assert.False(CvFile.TryRead("cv.pdf", new byte[CvFile.MaxBytes + 1], out _, out _, out _));
    }

    [Fact]
    public void Real_pdf_header_is_accepted_as_pdf_bytes()
    {
        var bytes = "%PDF-1.7\nsahte ama başlığı doğru"u8.ToArray();
        Assert.True(CvFile.TryRead("cv.pdf", bytes, out var pdf, out var text, out _));
        Assert.NotNull(pdf);
        Assert.Null(text);
    }
}
