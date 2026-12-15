using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;

namespace Asisteer.Services;

/// <summary>
/// ORCID: "ORCID ile bağlan" (OAuth, /authenticate kapsamı) doğrulanmış kimliği verir; yayın listesi ORCID'in
/// herkese açık API'sinden okunur ve 6 saat önbellekte tutulur. ORCID'e ulaşılamazsa liste boş döner.
/// </summary>
public sealed partial class OrcidService(HttpClient http, IMemoryCache cache, ILogger<OrcidService> log)
{
    public const string Scheme = "Orcid";
    public const string Claim = "orcid";
    public const int MaxWorks = 10;

    /// <summary>0000-0002-1825-0097 biçimi ve ISO 7064 11,2 denetim basamağı.</summary>
    public static bool IsValidId(string? id)
    {
        if (id is null || !IdRegex().IsMatch(id)) return false;
        var digits = id.Replace("-", "");
        var total = 0;
        for (var i = 0; i < 15; i++) total = (total + (digits[i] - '0')) * 2;
        var check = (12 - total % 11) % 11;
        var expected = check == 10 ? 'X' : (char)('0' + check);
        return digits[15] == expected;
    }

    public sealed record Work(string Title, int? Year, string? Url);

    public async Task<IReadOnlyList<Work>> WorksAsync(string orcidId, CancellationToken ct = default)
    {
        if (!IsValidId(orcidId)) return [];
        return await cache.GetOrCreateAsync("orcid-works:" + orcidId, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(6);
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"https://pub.orcid.org/v3.0/{orcidId}/works");
                req.Headers.Accept.ParseAdd("application/json");
                using var res = await http.SendAsync(req, ct);
                if (!res.IsSuccessStatusCode) return (IReadOnlyList<Work>)[];
                using var doc = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
                return ParseWorks(doc.RootElement);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                log.LogInformation("ORCID yayın listesi okunamadı: {Error}", ex.GetType().Name);
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
                return (IReadOnlyList<Work>)[];
            }
        }) ?? [];
    }

    /// <summary>ORCID /works cevabından başlık, yıl ve bağlantı; en yeni önce, en fazla 10.</summary>
    public static IReadOnlyList<Work> ParseWorks(JsonElement root)
    {
        var list = new List<Work>();
        if (!root.TryGetProperty("group", out var groups) || groups.ValueKind != JsonValueKind.Array) return list;
        foreach (var g in groups.EnumerateArray())
        {
            if (!g.TryGetProperty("work-summary", out var summaries) || summaries.GetArrayLength() == 0) continue;
            var w = summaries[0];
            var title = w.TryGetProperty("title", out var t) && t.ValueKind == JsonValueKind.Object
                && t.TryGetProperty("title", out var tt) && tt.TryGetProperty("value", out var tv) ? tv.GetString() : null;
            if (string.IsNullOrWhiteSpace(title)) continue;
            int? year = w.TryGetProperty("publication-date", out var pd) && pd.ValueKind == JsonValueKind.Object
                && pd.TryGetProperty("year", out var y) && y.ValueKind == JsonValueKind.Object
                && y.TryGetProperty("value", out var yv) && int.TryParse(yv.GetString(), out var yy) ? yy : null;
            string? url = w.TryGetProperty("url", out var u) && u.ValueKind == JsonValueKind.Object
                && u.TryGetProperty("value", out var uv) ? uv.GetString() : null;
            if (url is not null && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) url = null;
            list.Add(new Work(title.Trim(), year, url));
        }
        return list.OrderByDescending(w => w.Year ?? 0).Take(MaxWorks).ToList();
    }

    [GeneratedRegex(@"^\d{4}-\d{4}-\d{4}-\d{3}[\dX]$")]
    private static partial Regex IdRegex();
}
