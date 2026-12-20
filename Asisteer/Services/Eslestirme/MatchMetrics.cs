using Asisteer.Data;

namespace Asisteer.Services;

/// <summary>Bir uyum etiketinin hunisi: öneri listesinde gösterilen (öğrenci, ilan) çiftlerinden kaçı açıldı, kaydedildi, başvuruldu, kabul edildi.</summary>
public sealed record FunnelRow(int Band, int Shown, int Opened, int Saved, int Applied, int Accepted, int Liked, int Disliked)
{
    public static double Rate(int part, int whole) => whole == 0 ? 0 : (double)part / whole;
}

/// <summary>Sıraya göre açılma: öneri listesindeki konum (1, 2, 3, 4, 5+) ve o konumda gösterilip açılan çift oranı.</summary>
public sealed record RankRow(string Rank, int Shown, int Opened);

/// <summary>
/// Çevrim içi değerlendirme göstergeleri. Kaynak MatchEvents: gösterilme anındaki etiket (Band) ile sonraki olaylar
/// aynı (öğrenci, ilan) çifti üzerinden birleştirilir. Kişisel veri kullanılmaz; yalnızca sayılar.
/// "Çok uyumlu" önerilerin başvuru oranı "az uyumlu"lardan yüksekse etiketler kullanıcı davranışıyla tutarlıdır.
/// </summary>
public static class MatchMetrics
{
    public sealed record Result(IReadOnlyList<FunnelRow> Funnel, IReadOnlyList<RankRow> Ranks, int Pairs, int Events);

    /// <summary>Bütün etiketler: huni satırları toplamı, gösterilen çift sayısına eşit olsun (uyumsuz öneriler de sayılır).</summary>
    public static readonly int[] AllBands = [FitScale.VeryGood, FitScale.Good, FitScale.Weak, FitScale.NoSkillsRequested, FitScale.None];

    public static Result Compute(IReadOnlyCollection<MatchEvent> events)
    {
        // Çiftin etiketi: ilk gösterildiği andaki etiket (öneri o etiketle sunuldu).
        var shown = events.Where(e => e.Kind == MatchEventKind.Shown && e.Band is not null)
            .GroupBy(e => (e.StudentId, e.ListingId))
            .ToDictionary(g => g.Key, g => g.OrderBy(e => e.At).First());
        var byPair = events.GroupBy(e => (e.StudentId, e.ListingId)).ToDictionary(g => g.Key, g => g.ToList());

        bool Has(List<MatchEvent> list, MatchEventKind kind, DateTimeOffset after) => list.Any(e => e.Kind == kind && e.At >= after);
        // Geri bildirimde son olay geçerli.
        MatchEventKind? LastFeedback(List<MatchEvent> list) => list
            .Where(e => e.Kind is MatchEventKind.Liked or MatchEventKind.Disliked or MatchEventKind.FeedbackCleared)
            .OrderBy(e => e.At).ThenBy(e => e.Id).LastOrDefault()?.Kind;

        var funnel = new List<FunnelRow>();
        foreach (var band in AllBands)
        {
            var pairs = shown.Where(kv => kv.Value.Band == band).ToList();
            int opened = 0, saved = 0, applied = 0, accepted = 0, liked = 0, disliked = 0;
            foreach (var (key, first) in pairs)
            {
                var list = byPair[key];
                if (Has(list, MatchEventKind.Opened, first.At)) opened++;
                if (Has(list, MatchEventKind.Saved, first.At)) saved++;
                if (Has(list, MatchEventKind.Applied, first.At)) applied++;
                if (Has(list, MatchEventKind.Accepted, first.At)) accepted++;
                var fb = LastFeedback(list);
                if (fb == MatchEventKind.Liked) liked++;
                if (fb == MatchEventKind.Disliked) disliked++;
            }
            funnel.Add(new FunnelRow(band, pairs.Count, opened, saved, applied, accepted, liked, disliked));
        }

        var ranks = shown.Values
            .Where(e => e.Rank is not null)
            .GroupBy(e => e.Rank >= 5 ? "5+" : e.Rank!.Value.ToString())
            .OrderBy(g => g.Key)
            .Select(g => new RankRow(g.Key, g.Count(), g.Count(e => Has(byPair[(e.StudentId, e.ListingId)], MatchEventKind.Opened, e.At))))
            .ToList();

        return new Result(funnel, ranks, shown.Count, events.Count);
    }
}
