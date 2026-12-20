using Asisteer.Data;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Services;

/// <summary>
/// İlan listesinin filtreleri. Hem ilan sayfası hem kayıtlı aramaların haftalık özeti aynı kuralı kullanır.
/// Metin araması: her kelime başlıkta, açıklamada ya da becerilerde geçmeli ("python veri" iki kelimeyi de arar);
/// ayrıca PostgreSQL'in Türkçe tam metin araması kök eşleşmesi yapar ("analizi" ile "analiz" bulunur).
/// </summary>
public static class ListingSearch
{
    public const int MaxTerms = 5;

    public static IReadOnlyList<string> Terms(string? q) =>
        string.IsNullOrWhiteSpace(q)
            ? []
            : q.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                .Select(t => t.Trim().Trim('"', '\'', ',', '.', ';'))
                .Where(t => t.Length >= 2)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(MaxTerms)
                .ToList();

    public static string LikePattern(string term) =>
        $"%{term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";

    public static IQueryable<Listing> Apply(IQueryable<Listing> query, string? q, string? city, WorkMode? mode, string? level, Compensation? pay, int? department = null)
    {
        var terms = Terms(q);
        if (terms.Count > 0)
        {
            var text = string.Join(' ', terms);
            var like = query;
            foreach (var term in terms)
            {
                var pattern = LikePattern(term);
                like = like.Where(l => EF.Functions.ILike(l.Title, pattern)
                    || EF.Functions.ILike(l.Description, pattern)
                    || EF.Functions.ILike(string.Join(" ", l.Skills), pattern));
            }
            var fullText = query.Where(l =>
                EF.Functions.ToTsVector("turkish", l.Title + " " + l.Description + " " + string.Join(" ", l.Skills))
                    .Matches(EF.Functions.PlainToTsQuery("turkish", text)));
            query = like.Union(fullText);
        }
        // Birden çok şehirli ilan: ana şehir ya da konum listesindeki herhangi bir şehir.
        if (!string.IsNullOrWhiteSpace(city))
        {
            var needle = System.Text.Json.JsonSerializer.Serialize(new[] { new { city } });
            query = query.Where(l => l.City == city || EF.Functions.JsonContains(l.LocationsJson, needle));
        }
        if (mode is not null) query = query.Where(l => l.WorkMode == mode);
        if (!string.IsNullOrWhiteSpace(level) && Labels.AllLevelKeys.Contains(level))
            query = query.Where(l => l.CandidateLevels.Contains(level));
        if (pay is not null) query = query.Where(l => l.Compensation == pay);
        // Bölüm seçmeyen ilan her bölüme açıktır.
        if (department is int d) query = query.Where(l => l.DepartmentIds.Count == 0 || l.DepartmentIds.Contains(d));
        return query;
    }

    public static bool HasAnyFilter(string? q, string? city, WorkMode? mode, string? level, Compensation? pay, int? department = null) =>
        Terms(q).Count > 0 || !string.IsNullOrWhiteSpace(city) || mode is not null || !string.IsNullOrWhiteSpace(level) || pay is not null || department is not null;

    /// <summary>Kayıtlı aramanın okunur özeti: "python veri · İzmir · Uzaktan".</summary>
    public static string Describe(SavedSearch s)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(s.Query)) parts.Add($"“{s.Query}”");
        if (!string.IsNullOrWhiteSpace(s.City)) parts.Add(s.City);
        if (s.Mode is WorkMode m) parts.Add(m.Label());
        if (!string.IsNullOrWhiteSpace(s.Level)) parts.Add(Labels.LevelLabel(s.Level));
        if (s.Pay is Compensation c) parts.Add(c.Label());
        if (s.DepartmentId is int d && Catalog.Departments.FirstOrDefault(x => x.Id == d) is { } dep) parts.Add(dep.Name);
        return parts.Count == 0 ? "Tüm ilanlar" : string.Join(" · ", parts);
    }
}
