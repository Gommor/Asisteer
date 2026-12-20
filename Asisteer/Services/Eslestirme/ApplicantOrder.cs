using Asisteer.Data;

namespace Asisteer.Services;

/// <summary>
/// Bir adayın ilana uyumu: öğrenciye gösterilen raporun aynısı (etiket, puan, "Gerekli 3/3, Tercih edilen 1/2").
/// Akademisyen puanı ve dağılımını da görür.
/// </summary>
public sealed record ApplicantFit(int Band, double Score, FitReport? Report)
{
    public string CountsText => Report?.ShortCounts ?? "";

    /// <summary>Profili olmayan (silinmiş ya da yarım) aday: en sona.</summary>
    public static readonly ApplicantFit None = new(FitScale.None, 0, null);

    public static ApplicantFit From(FitReport r) => new(r.Eligible ? r.Band : FitScale.None, r.Score, r);
}

/// <summary>
/// Akademisyenin başvuru listesinin sırası. Durum grupları korunur (bekleyen, yedek, kabul, diğerleri); grup içinde
/// varsayılan sıra uyumdur: eşleştirme puanı (<see cref="FitEngine"/>), sonra başvuru tarihi.
/// Yapay zekâ kullanılmaz: sıralama açıklanabilir ve öğrencinin onayına bağlı değildir.
/// Uyum öğrencinin şu anki profilinden hesaplanır.
/// </summary>
public static class ApplicantOrder
{
    public const string ByFit = "uyum";
    public const string ByDate = "tarih";

    /// <summary>Adres parametresinden sıra: yalnızca "tarih" tarih sırasıdır, geri kalan her şey uyum sırası.</summary>
    public static string Normalize(string? value) => value == ByDate ? ByDate : ByFit;

    public static int StatusGroup(ApplicationStatus status) => status switch
    {
        ApplicationStatus.Pending => 0,
        ApplicationStatus.Waitlisted => 1,
        ApplicationStatus.Accepted => 2,
        _ => 3,
    };

    public static List<Application> Sort(IEnumerable<Application> apps, IReadOnlyDictionary<Guid, ApplicantFit> fits, string order)
    {
        var grouped = apps.OrderBy(a => StatusGroup(a.Status));
        if (Normalize(order) == ByDate) return grouped.ThenBy(a => a.CreatedAt).ToList();
        ApplicantFit F(Application a) => fits.TryGetValue(a.Id, out var f) ? f : ApplicantFit.None;
        return grouped
            .ThenByDescending(a => F(a).Score)
            .ThenBy(a => a.CreatedAt)
            .ToList();
    }
}
