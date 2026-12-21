namespace Asisteer.Services;

/// <summary>"Profilini güçlendir" kartının bir satırı.</summary>
/// <param name="Skill">İlanların istediği beceri (ilandaki yazımıyla).</param>
/// <param name="Missing">true: profilde hiç karşılığı yok; false: yakın bir beceri ya da ifade var (kısmen).</param>
/// <param name="Near">Kısmen karşılayan öğrenci becerisi (ontoloji); metinden gelen anlamsal kanıtta null.</param>
/// <param name="Count">Bu beceriyi isteyen ilan sayısı.</param>
/// <param name="Total">Öğrencinin başvurabileceği ilan sayısı.</param>
public sealed record SkillGap(string Skill, bool Missing, string? Near, int Count, int Total);

/// <summary>
/// Öğrencinin başvurabileceği ilanlarda en sık eksik kalan ya da yalnızca kısmen karşılanan becerileri bulur.
/// Saklanan raporlardan çalışır (dil modeli çağrılmaz). Gerekli gereksinim, tercih edilenden iki kat ağır sayılır.
/// </summary>
public static class SkillGaps
{
    public const int MaxShown = 3;

    public static IReadOnlyList<SkillGap> From(IReadOnlyCollection<FitReport> reports)
    {
        // Yalnızca başvurulabilir ve en az "Kısmen uyumlu" ilanlar: düşük uyumlu ilanların eksikleri öğrenciye yol göstermez.
        var eligible = reports.Where(r => r.Eligible && r.Band is FitScale.VeryGood or FitScale.Good or FitScale.Weak).ToList();
        var total = eligible.Count;
        if (total == 0) return [];
        // Az ilan varken tek ilanın isteği de gösterilir; çok ilan varken en az iki ilanda geçen.
        var minCount = total < 4 ? 1 : 2;

        var groups = eligible
            .SelectMany(rep => rep.Requirements
                .Where(r => r.Mark != FitKind.Yes)
                .GroupBy(r => r.Skill.Trim().ToLowerInvariant())
                .Select(g => g.OrderBy(r => r.Mark == FitKind.No ? 0 : 1).First()))
            .GroupBy(r => r.Skill.Trim().ToLowerInvariant())
            .Select(g =>
            {
                var lines = g.ToList();
                // Bir ilanda bile kısmen karşılanıyorsa öğrencinin yakın bir becerisi vardır: "kısmen" satırı.
                var partial = lines.FirstOrDefault(r => r.Mark == FitKind.Partial);
                var weight = lines.Sum(r => r.Importance == Importance.Required ? 2 : 1);
                return (Gap: new SkillGap(lines[0].Skill, partial is null, partial?.Source, lines.Count, total), Weight: weight);
            })
            .Where(x => x.Gap.Count >= minCount)
            .OrderByDescending(x => x.Gap.Missing)
            .ThenByDescending(x => x.Weight)
            .ThenBy(x => x.Gap.Skill, StringComparer.CurrentCulture)
            .Select(x => x.Gap)
            .ToList();
        // Alt beceri üstüyle birlikte önerilmez (SQL varken PostgreSQL ayrıca yazılmaz; 2.7).
        return groups.Where(g => !groups.Any(o => !ReferenceEquals(o, g) && SkillOntology.IsNarrowerThan(g.Skill, o.Skill)))
            .Take(MaxShown).ToList();
    }
}
