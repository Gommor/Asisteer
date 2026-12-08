using System.Diagnostics;
using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Asisteer.Services;

public sealed record PdfTextResult(bool Success, string Text, int TotalPages, int PagesRead, bool Truncated, string? FailureReason)
{
    public IReadOnlyList<string> Links { get; init; } = [];

    public static PdfTextResult Fail(string reason, int totalPages = 0, IReadOnlyList<string>? links = null) =>
        new(false, "", totalPages, 0, false, reason) { Links = links ?? [] };
}

/// <summary>
/// PDF'ten metin ve tıklanabilir bağlantıları çıkarır; böylece kişisel veri maskelemesi ve talimat süzgeci PDF içeriğine de uygulanabilir.
/// Sınırlar: ilk 6 sayfa, 12.000 karakter, 5 sn. Başarısız veya metinsiz (taranmış) PDF'lerde çağıran taraf
/// ham PDF'e düşebilir; bu durumda maskeleme uygulanamaz ve kullanıcıya bildirilir.
/// </summary>
public static class PdfText
{
    public const int MaxPages = 6;
    public const int MaxChars = 12_000;
    public const int MinUsefulChars = 80;
    public const int MaxLinks = 30;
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
            var links = new List<string>();
            var seenLinks = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var read = 0;
            var truncated = total > MaxPages;
            var clock = Stopwatch.StartNew();

            for (var i = 1; i <= Math.Min(total, MaxPages); i++)
            {
                ct.ThrowIfCancellationRequested();
                if (clock.Elapsed > MaxTime) { truncated = true; break; }

                var page = doc.GetPage(i);
                CollectLinks(page, links, seenLinks);
                var text = ContentOrderTextExtractor.GetText(page);
                read++;
                if (!string.IsNullOrWhiteSpace(text)) sb.AppendLine(text.Trim());
                if (sb.Length >= MaxChars) { truncated = true; break; }
            }

            var result = sb.ToString().Trim();
            if (result.Length > MaxChars) { result = result[..MaxChars]; truncated = true; }
            if (result.Length < MinUsefulChars)
                return new PdfTextResult(false, "", total, read, truncated, "metin bulunamadı (taranmış olabilir)") { Links = links };
            return new PdfTextResult(true, result, total, read, truncated, null) { Links = links };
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

    private static void CollectLinks(UglyToad.PdfPig.Content.Page page, List<string> links, HashSet<string> seen)
    {
        if (links.Count >= MaxLinks) return;
        try
        {
            foreach (var h in page.GetHyperlinks())
            {
                var uri = h.Uri?.Trim();
                if (string.IsNullOrEmpty(uri) || uri.Length > 300) continue;
                if (seen.Add(uri))
                {
                    links.Add(uri);
                    if (links.Count >= MaxLinks) break;
                }
            }
        }
        catch (Exception)
        {
            // Bozuk annotation nesneleri metin çıkarımını durdurmasın.
        }
    }
}
