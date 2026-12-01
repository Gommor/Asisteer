using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace Asisteer.Tests;

/// <summary>Testlerde kullanılan, tamamen uydurma içerikli PDF üretici.</summary>
internal static class TestPdf
{
    public static byte[] Make(params string[] pageTexts)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        foreach (var page in pageTexts)
        {
            var p = builder.AddPage(595, 842);
            var y = 780.0;
            foreach (var line in page.Split('\n'))
            {
                p.AddText(line, 11, new PdfPoint(40, y), font);
                y -= 16;
            }
        }
        return builder.Build();
    }

    /// <summary>Metni olmayan (taranmış gibi) tek sayfalık PDF.</summary>
    public static byte[] Blank()
    {
        var builder = new PdfDocumentBuilder();
        builder.AddPage(595, 842);
        return builder.Build();
    }
}
