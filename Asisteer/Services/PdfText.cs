using System.Diagnostics;
using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Asisteer.Services;

public sealed record PdfTextResult(bool Success, string Text, int TotalPages, int PagesRead, bool Truncated, string? FailureReason)
{
    public static PdfTextResult Fail(string reason, int totalPages = 0) => new(false, "", totalPages, 0, false, reason);
}

/// <summary>
/// PDF'ten metin çıkarır; böylece kişisel veri maskelemesi ve talimat süzgeci PDF içeriğine de uygulanabilir.
/// Sınırlar: ilk 6 sayfa, 12.000 karakter, 5 sn. Başarısız veya metinsiz (taranmış) PDF'lerde çağıran taraf
/// ham PDF'e düşebilir; bu durumda maskeleme uygulanamaz ve kullanıcıya bildirilir.
/// </summary>
public static class PdfText
{
    public const int MaxPages = 6;
    public const int MaxChars = 12_000;
    public const int MinUsefulChars = 80;
    public static readonly TimeSpan MaxTime = TimeSpan.FromSeconds(5);

    public static PdfTextResult TryExtract(byte[]? pdf) => TryExtract(pdf, MaxTime);

    public static PdfTextResult TryExtract(byte[]? pdf, TimeSpan timeout)
    {
        if (pdf is null || pdf.Length == 0) return PdfTextResult.Fail("boş dosya");

        using var cts = new CancellationTokenSource();
        var task = Task.Run(() => Extract(pdf, cts.Token), cts.Token);
        try
        {
            if (!task.Wait(timeout))
            {
                cts.Cancel();   // sayfa döngüsü bir sonraki turda durur; takılan ayrıştırıcı arka planda biter
                return PdfTextResult.Fail("zaman aşımı");
            }
            return task.Result;
        }
        catch (AggregateException)
        {
            return PdfTextResult.Fail("okunamadı");
        }
    }

    private static PdfTextResult Extract(byte[] pdf, CancellationToken ct)
    {
        try
        {
            using var doc = PdfDocument.Open(pdf, new ParsingOptions { UseLenientParsing = true, SkipMissingFonts = true });
            var total = doc.NumberOfPages;
            var sb = new StringBuilder();
            var read = 0;
            var truncated = total > MaxPages;
            var clock = Stopwatch.StartNew();

            for (var i = 1; i <= Math.Min(total, MaxPages); i++)
            {
                ct.ThrowIfCancellationRequested();
                if (clock.Elapsed > MaxTime) { truncated = true; break; }

                var page = doc.GetPage(i);
                var text = ContentOrderTextExtractor.GetText(page);
                read++;
                if (!string.IsNullOrWhiteSpace(text)) sb.AppendLine(text.Trim());
                if (sb.Length >= MaxChars) { truncated = true; break; }
            }

            var result = sb.ToString().Trim();
            if (result.Length > MaxChars) { result = result[..MaxChars]; truncated = true; }
            if (result.Length < MinUsefulChars) return new PdfTextResult(false, "", total, read, truncated, "metin bulunamadı (taranmış olabilir)");
            return new PdfTextResult(true, result, total, read, truncated, null);
        }
        catch (OperationCanceledException)
        {
            return PdfTextResult.Fail("zaman aşımı");
        }
        catch (Exception)
        {
            // PdfPig bozuk dosyalarda çok çeşitli istisnalar atabilir; ayrıntı içerik sızdırabileceğinden yutulur.
            return PdfTextResult.Fail("okunamadı");
        }
    }
}
