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

    [Fact]
    public void Docx_reads_header_table_cells_and_relationship_hyperlinks()
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            var header = zip.CreateEntry("word/header1.xml");
            using (var w = new StreamWriter(header.Open(), new UTF8Encoding(false)))
                w.Write("<w:hdr><w:p><w:r><w:t>Ayşe Yılmaz</w:t></w:r></w:p></w:hdr>");

            var doc = zip.CreateEntry("word/document.xml");
            using (var w = new StreamWriter(doc.Open(), new UTF8Encoding(false)))
                w.Write("<w:document><w:body><w:tbl><w:tr><w:tc><w:p><w:r><w:t>Beceriler:</w:t></w:r></w:p></w:tc><w:tc><w:p><w:r><w:t>Python, SQL, Veri Analizi</w:t></w:r></w:p></w:tc></w:tr></w:tbl></w:body></w:document>");

            var rels = zip.CreateEntry("word/_rels/document.xml.rels");
            using (var w = new StreamWriter(rels.Open(), new UTF8Encoding(false)))
                w.Write("""<Relationships><Relationship Id="rId1" Target="https://github.com/ayse-ornek"/><Relationship Id="rId2" Target="mailto:ayse@example.com"/></Relationships>""");
        }

        Assert.True(CvFile.TryRead("cv.docx", ms.ToArray(), out _, out var text, out var links, out var error), error);
        Assert.Contains("Ayşe Yılmaz", text);
        Assert.Contains("Beceriler:", text);
        Assert.Contains("Python, SQL", text);
        Assert.Contains("https://github.com/ayse-ornek", links);
        Assert.Contains("mailto:ayse@example.com", links);
    }
}
