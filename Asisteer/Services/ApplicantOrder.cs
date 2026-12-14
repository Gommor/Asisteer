using Asisteer.Data;

namespace Asisteer.Services;

/// <summary>Bir adayın ilana uyumu: öğrenciye gösterilen hesabın aynısı (uyum etiketi, tutan beceri, kural puanı).</summary>
public sealed record ApplicantFit(int Band, int Matched, int Requested, double Score)
{
    public double Ratio => Requested == 0 ? 0 : (double)Matched / Requested;

    /// <summary>Tabloda görünen kısa açıklama: "4/5 beceri" ya da "İlan beceri istemiyor".</summary>
    public string SkillText => Requested == 0 ? "İlan beceri istemiyor" : $"{Matched}/{Requested} beceri";

    /// <summary>Profili olmayan (silinmiş ya da yarım) aday: en sona.</summary>
    public static readonly ApplicantFit None = new(FitScale.None, 0, 0, 0);
}

/// <summary>
/// Akademisyenin başvuru listesinin sırası. Durum grupları korunur (bekleyen, yedek, kabul, diğerleri); grup içinde
/// varsayılan sıra uyumdur: uyum etiketi, tutan beceri oranı, tutan beceri sayısı, kural puanı, sonra başvuru tarihi.
/// Yalnızca kurallarla hesaplanır, yapay zekâ kullanılmaz: sıralama açıklanabilir ve öğrencinin onayına bağlı değildir.
/// Uyum öğrencinin şu anki profilinden hesaplanır.
/// </summary>
public static class ApplicantOrder
{
    public const string ByFit = "uyum";
    public const string ByDate = "tarih";

    /// <summary>Adres parametresinden sıra: yalnızca "tarih" tarih sırasıdır, geri kalan her şey uyum sırası.</summary>
    public static string Normalize(string? value) => value == ByDate ? ByDate : ByFit;

    public static ApplicantFit FitOf(StudentProfile? student, Listing listing)
    {
        if (student is null) return ApplicantFit.None;
        var coverage = FitScale.Coverage(student.Skills, listing.Skills);
        var band = FitScale.FromSkills(student.Skills, listing.Skills);
        var score = MatchService.Evaluate(student, listing).Score;
        return new ApplicantFit(band, coverage.Matched, coverage.Requested, score);
    }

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
            .ThenBy(a => F(a).Band)
            .ThenByDescending(a => F(a).Ratio)
            .ThenByDescending(a => F(a).Matched)
            .ThenByDescending(a => F(a).Score)
            .ThenBy(a => a.CreatedAt)
            .ToList();
    }
}
