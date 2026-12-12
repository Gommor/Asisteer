using System.Text.Json;
using Asisteer.Data;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Services;

public record MatchEvaluation(bool Eligible, bool PassesFilters, double Score, List<string> Reasons, string? BlockReason);

/// <summary>Eşleşme açıklamasının bir satırı: ölçüt tam, kısmen ya da hiç karşılanmıyor.</summary>
public enum FitKind { Yes, Partial, No }

public sealed record FitLine(FitKind Kind, string Text)
{
    public string Mark => Kind switch { FitKind.Yes => "✓", FitKind.Partial => "~", _ => "✗" };
    public string Css => Kind switch { FitKind.Yes => "fit-yes", FitKind.Partial => "fit-partial", _ => "fit-no" };
}

public enum RankOutcome
{
    Rules,
    Llm,
    Unavailable,
}

/// <summary>
/// Sert filtre (seviye, bölüm, çalışma şekli, şehir) kuraldır. Geçen ilanlar, öğrenci yapay zekâ ile işlemeye
/// onay verdiyse Gemini ile sıralanır; model yalnızca ilan kimliklerinin sırasını döndürür. Anahtar, onay yoksa
/// veya çağrı düşerse kural puanı durur.
/// Gerekçe, eşleşen beceri ve ifadelerden kurulmuş sabit bir edilgen cümledir; modelden gelmez.
/// Sayfa açılışında yeniden hesaplanmaz.
/// </summary>
public class MatchService(AppDbContext db, GeminiClient gemini, LlmThrottle throttle, ILogger<MatchService> log)
{
    public static MatchEvaluation Evaluate(StudentProfile s, Listing l)
    {
        var reasons = new List<string>();

        // Başvuru uygunluğu: seviye ve bölüm.
        if (l.CandidateLevels.Count > 0 && !l.CandidateLevels.Contains(s.LevelKey))
            return new(false, false, 0, reasons, "İlan senin seviyene açık değil.");
        if (l.DepartmentIds.Count > 0 && (s.DepartmentId is null || !l.DepartmentIds.Contains(s.DepartmentId.Value)))
            return new(false, false, 0, reasons, "İlan bölümüne açık değil.");

        // Sert filtre: çalışma şekli ve şehir.
        if (!s.AcceptedModes.HasFlag(l.WorkMode.ToFlag()))
            return new(true, false, 0, reasons, $"{l.WorkMode.Label()} çalışmayı kabul etmiyorsun.");

        var sameCity = TextUtil.NormalizeCity(s.City) == TextUtil.NormalizeCity(l.City);
        if (l.WorkMode != WorkMode.Remote && !sameCity && !s.CanRelocate)
            return new(true, false, 0, reasons, $"İlan {l.City} şehrinde ve taşınmaya açık değilsin.");

        double score = 0;

        // Beceri örtüşmesi (40). Karşılaştırma harf büyüklüğünden bağımsızdır; cümle istenen becerilerin hepsini sayar.
        var common = l.Skills.Where(ls => s.Skills.Any(ss => SkillsMatch(ss, ls))).ToList();
        if (l.Skills.Count > 0)
            score += 40.0 * common.Count / l.Skills.Count;
        else score += 20;

        // İlgi ve metin örtüşmesi (20). Ortak beceriler cümlede ayrıca sayıldığı için çıkarılır.
        var studentTokens = TextUtil.Tokens($"{s.Goal} {s.Bio} {string.Join(' ', s.Skills)}");
        var listingTokens = TextUtil.Tokens($"{l.Title} {l.Description} {string.Join(' ', l.Skills)}");
        var skillWords = common.Select(x => x.ToLower(Catalog.Tr)).ToList();
        var shared = studentTokens.Intersect(listingTokens)
            .Where(t => !skillWords.Any(skill => skill.Contains(t, StringComparison.Ordinal)))
            .OrderBy(t => t, StringComparer.Create(Catalog.Tr, false))
            .Take(4)
            .ToList();
        score += Math.Min(20, studentTokens.Intersect(listingTokens).Count() * 4);

        // Çalışma şekli ve konum (30).
        if (l.WorkMode == WorkMode.Remote || sameCity) score += 30;
        else score += 12;
  
        // Haftalık saat (10).
        if (l.HoursPerWeek > 0)
            score += s.HoursPerWeek >= l.HoursPerWeek ? 10 : 10.0 * s.HoursPerWeek / l.HoursPerWeek;
        else score += 10;

        return new(true, true, Math.Round(score, 1), [FitSentence(common, l.Skills.Count, shared)], null);
    }

    /// <summary>
    /// Öğrenciye gösterilen açıklama: sayı yerine ölçüt başına bir satır. Beceri, eksik beceri, konu, konum ve
    /// haftalık saat. Kural puanının parçalarıyla aynı hesaptan gelir; modelden gelmez, her seferinde aynıdır.
    /// Filtreyi geçmeyen ilan için boş döner (o durumda engel cümlesi gösterilir).
    /// </summary>
    public static IReadOnlyList<FitLine> Explain(StudentProfile s, Listing l)
    {
        var lines = new List<FitLine>();
        if (!Evaluate(s, l).PassesFilters) return lines;

        var common = l.Skills.Where(ls => s.Skills.Any(ss => SkillsMatch(ss, ls))).ToList();
        var missing = l.Skills.Where(ls => !common.Contains(ls)).ToList();
        if (l.Skills.Count > 0)
        {
            if (common.Count == l.Skills.Count)
                lines.Add(new(FitKind.Yes, $"İstenen becerilerin hepsi sende var: {JoinTr(common)}"));
            else if (common.Count * 2 >= l.Skills.Count)
                lines.Add(new(FitKind.Yes, $"İstenen becerilerin çoğu sende var: {JoinTr(common)}"));
            else if (common.Count > 0)
                lines.Add(new(FitKind.Partial, $"İstenen becerilerin bir kısmı sende var: {JoinTr(common)}"));
            if (missing.Count > 0)
                lines.Add(new(FitKind.No, $"Eksik beceri: {JoinTr(missing.Take(3).ToList())}{(missing.Count > 3 ? " ve diğerleri" : "")}"));
        }

        var studentTokens = TextUtil.Tokens($"{s.Goal} {s.Bio} {string.Join(' ', s.Skills)}");
        var listingTokens = TextUtil.Tokens($"{l.Title} {l.Description} {string.Join(' ', l.Skills)}");
        var skillWords = common.Select(x => x.ToLower(Catalog.Tr)).ToList();
        var shared = studentTokens.Intersect(listingTokens)
            .Where(t => !skillWords.Any(skill => skill.Contains(t, StringComparison.Ordinal)))
            .OrderBy(t => t, StringComparer.Create(Catalog.Tr, false))
            .Take(3)
            .ToList();
        if (shared.Count > 0)
            lines.Add(new(FitKind.Yes, $"Yazdığın hedef ilanın konusuyla örtüşüyor: {JoinTr(shared)}"));

        var sameCity = TextUtil.NormalizeCity(s.City) == TextUtil.NormalizeCity(l.City);
        if (l.WorkMode == WorkMode.Remote)
            lines.Add(new(FitKind.Yes, "İlan uzaktan, şehir sorun değil"));
        else if (sameCity)
            lines.Add(new(FitKind.Yes, $"İlan senin şehrinde: {l.City}"));
        else
            lines.Add(new(FitKind.Partial, $"İlan {l.City} şehrinde; taşınmaya açık olduğunu belirttin"));

        if (l.HoursPerWeek > 0)
            lines.Add(s.HoursPerWeek >= l.HoursPerWeek
                ? new(FitKind.Yes, "Haftalık ayırabileceğin süre yetiyor")
                : new(FitKind.Partial, $"İlan haftada {l.HoursPerWeek} saat istiyor, sen {s.HoursPerWeek} saat ayırabiliyorsun"));

        return lines;
    }

    /// <summary>Aynı profil ve ilan için her seferinde aynı cümle. Örtüşen her beceri ve oranı yazılır.</summary>
    private static string FitSentence(IReadOnlyList<string> matched, int requested, IReadOnlyList<string> words)
    {
        if (requested == 0)
        {
            if (words.Count == 0) return "Düzey, bölüm ve çalışma koşulları üzerinden uygunluk sağlanmıştır.";
            var wordText = words.Count == 1 ? $"{words[0]} ifadesi" : $"{JoinTr(words)} ifadeleri";
            return $"Profil ve ilan metnindeki {wordText} üzerinden örtüşme kurulmuştur.";
        }
        if (matched.Count == 0) return "İstenen becerilerden hiçbiri örtüşmemektedir.";
        var names = JoinTr(matched);
        if (matched.Count == requested)
            return requested == 1
                ? $"İstenen beceri örtüşmektedir: {names}."
                : $"İstenen {requested} becerinin tamamı örtüşmektedir: {names}.";
        return $"İstenen {requested} beceriden {matched.Count} tanesi örtüşmektedir: {names}.";
    }

    private static string JoinTr(IReadOnlyList<string> items) =>
        items.Count <= 1
            ? items.FirstOrDefault() ?? ""
            : string.Join(", ", items.Take(items.Count - 1)) + " ve " + items[^1];

    internal static bool SkillsMatch(string studentSkill, string listingSkill)
    {
        var student = NormalizeSkill(studentSkill);
        var listing = NormalizeSkill(listingSkill);
        if (student.Length < 2 || listing.Length < 2) return false;
        if (student == listing) return true;
        if (student.Length >= 4 && listing.Contains(student, StringComparison.Ordinal)) return true;
        return listing.Length >= 4 && student.Contains(listing, StringComparison.Ordinal);
    }

    private static string NormalizeSkill(string value) =>
        string.Join(' ', value.Trim().ToLower(Catalog.Tr).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Öğrencinin tüm yayındaki ilanlarla eşleşmelerini yeniden hesaplar ve saklar.</summary>
    public async Task<RankOutcome> RecomputeForStudentAsync(Guid studentId)
    {
        var old = await db.MatchResults.Where(m => m.StudentId == studentId).ToListAsync();
        db.MatchResults.RemoveRange(old);

        var outcome = RankOutcome.Rules;
        var student = await db.StudentProfiles.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == studentId);
        if (student?.PublishedAt is not null)
        {
            var passing = new List<(Listing Listing, MatchEvaluation Eval)>();
            var listings = await db.Listings.AsNoTracking().Where(l => l.Status == ListingStatus.Published).ToListAsync();
            foreach (var l in listings)
            {
                var ev = Evaluate(student, l);
                if (ev.PassesFilters) passing.Add((l, ev));
            }
            var byScore = passing.OrderByDescending(x => x.Eval.Score).ToList();
            var forModel = byScore.Take(20).ToList();
            passing = byScore;

            IReadOnlyList<Guid>? ranked = null;
            // Onay yoksa profil metni modele gitmez; eşleşme yalnızca kuralla sıralanır.
            if (gemini.Enabled && passing.Count > 0 && await LlmConsent.HasAsync(db, studentId))
            {
                try
                {
                    if (!throttle.TryAcquire(studentId, out _))
                        throw new GeminiException(GeminiFailure.RateLimit);
                    var result = await gemini.RankAsync(
                        string.Join(", ", student.Skills),
                        student.Goal,
                        forModel.Select(x => (x.Listing.Id, x.Listing.Title, x.Listing.Description, string.Join(", ", x.Listing.Skills))).ToList(),
                        KnownPersonalData.ForStudent(student));
                    ranked = result.Value;
                    outcome = RankOutcome.Llm;
                }
                catch (GeminiException ex)
                {
                    log.LogWarning("Öğrenci sıralaması kurala düştü: {Failure}", ex.Failure);
                    outcome = RankOutcome.Unavailable;
                }
                catch (JsonException)
                {
                    log.LogWarning("Öğrenci sıralaması okunamadı.");
                    outcome = RankOutcome.Unavailable;
                }
            }

            var ordered = Order(passing, ranked);
            for (var i = 0; i < ordered.Count; i++)
            {
                var row = ordered[i];
                var score = ranked is null ? row.Eval.Score : 1000 - i;
                db.MatchResults.Add(new MatchResult
                {
                    StudentId = studentId,
                    ListingId = row.Listing.Id,
                    Score = score,
                    Reasons = row.Eval.Reasons,
                });
            }
        }
        await db.SaveChangesAsync();
        return outcome;
    }

    /// <summary>Model yalnızca sıra verir. Listede olmayan kimlikler atılır; eksik kalanlar kural sırasıyla sona eklenir.</summary>
    internal static List<(Listing Listing, MatchEvaluation Eval)> Order(
        List<(Listing Listing, MatchEvaluation Eval)> passing,
        IReadOnlyList<Guid>? ranked)
    {
        if (ranked is null) return passing.ToList();

        var byId = passing.ToDictionary(x => x.Listing.Id);
        var seen = new HashSet<Guid>();
        var ordered = new List<(Listing Listing, MatchEvaluation Eval)>();
        foreach (var id in ranked)
        {
            if (!byId.TryGetValue(id, out var row) || !seen.Add(id)) continue;
            ordered.Add(row);
        }
        foreach (var row in passing)
            if (seen.Add(row.Listing.Id))
                ordered.Add(row);
        return ordered;
    }

    /// <summary>İlanın yayındaki öğrencilerle eşleşmelerini yeniden hesaplar. İlan yayında değilse eşleşmeler silinir.</summary>
    public async Task RecomputeForListingAsync(Guid listingId)
    {
        var old = await db.MatchResults.Where(m => m.ListingId == listingId).ToListAsync();
        db.MatchResults.RemoveRange(old);

        var listing = await db.Listings.AsNoTracking().FirstOrDefaultAsync(l => l.Id == listingId);
        if (listing is { Status: ListingStatus.Published })
        {
            var students = await db.StudentProfiles.AsNoTracking().Where(s => s.PublishedAt != null).ToListAsync();
            foreach (var s in students)
            {
                var ev = Evaluate(s, listing);
                if (!ev.PassesFilters) continue;
                db.MatchResults.Add(new MatchResult { StudentId = s.UserId, ListingId = listingId, Score = ev.Score, Reasons = ev.Reasons });
            }
        }
        await db.SaveChangesAsync();
    }
}
