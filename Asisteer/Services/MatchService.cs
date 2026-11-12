using System.Text.Json;
using Asisteer.Data;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Services;

public record MatchEvaluation(bool Eligible, bool PassesFilters, double Score, List<string> Reasons, string? BlockReason);

public enum RankOutcome
{
    Rules,
    Llm,
    Unavailable,
}

/// <summary>
/// Sert filtre (seviye, bölüm, çalışma şekli, şehir) kuraldır. Geçen ilanlar Gemini ile
/// sıralanır ve gerekçesi saklanır. Anahtar yoksa veya çağrı düşerse kural puanı durur.
/// Gerekçe, eşleşen beceri ve ifadelerden kurulmuş sabit bir edilgen cümledir.
/// Sayfa açılışında yeniden hesaplanmaz.
/// </summary>
public class MatchService(AppDbContext db, GeminiClient gemini, ILogger<MatchService> log)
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

        // Beceri örtüşmesi (40).
        var common = new List<string>();
        if (l.Skills.Count > 0)
        {
            common = l.Skills.Where(ls => s.Skills.Any(ss => SkillsMatch(ss, ls))).Take(4).ToList();
            score += 40.0 * l.Skills.Count(ls => s.Skills.Any(ss => SkillsMatch(ss, ls))) / l.Skills.Count;
        }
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

        return new(true, true, Math.Round(score, 1), [FitSentence(common, shared)], null);
    }

    /// <summary>Aynı profil ve ilan için her seferinde aynı cümle. Edilgen, eşleşen beceri ve ifadelerden kurulur.</summary>
    private static string FitSentence(IReadOnlyList<string> skills, IReadOnlyList<string> words)
    {
        var skillText = skills.Count switch
        {
            0 => null,
            1 => $"{skills[0]} becerisi",
            _ => $"{JoinTr(skills)} becerileri",
        };
        var wordText = words.Count switch
        {
            0 => null,
            1 => $"{words[0]} ifadesi",
            _ => $"{JoinTr(words)} ifadeleri",
        };

        if (skillText is not null && wordText is not null)
            return $"{skillText} eşleştirilmiş, {wordText} üzerinden örtüşme kurulmuştur.";
        if (skillText is not null)
            return $"{skillText} üzerinden eşleşme sağlanmıştır.";
        if (wordText is not null)
            return $"Profil ve ilan metnindeki {wordText} üzerinden örtüşme kurulmuştur.";
        return "Düzey, bölüm ve çalışma koşulları üzerinden uygunluk sağlanmıştır.";
    }

    private static string JoinTr(IReadOnlyList<string> items) =>
        items.Count <= 1
            ? items.FirstOrDefault() ?? ""
            : string.Join(", ", items.Take(items.Count - 1)) + " ve " + items[^1];

    internal static bool SkillsMatch(string studentSkill, string listingSkill) =>
        studentSkill == listingSkill
        || (studentSkill.Length >= 4 && listingSkill.Contains(studentSkill))
        || (listingSkill.Length >= 4 && studentSkill.Contains(listingSkill));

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
            passing = passing.OrderByDescending(x => x.Eval.Score).Take(20).ToList();

            IReadOnlyList<RankedItem>? ranked = null;
            if (gemini.Enabled && passing.Count > 0)
            {
                try
                {
                    ranked = await gemini.RankAsync(
                        string.Join(", ", student.Skills),
                        student.Goal,
                        passing.Select(x => (x.Listing.Id, x.Listing.Title, x.Listing.Description, string.Join(", ", x.Listing.Skills))).ToList());
                    outcome = ranked.Count == 0 ? RankOutcome.Unavailable : RankOutcome.Llm;
                    if (ranked.Count == 0) ranked = null;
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
                var reasons = row.Eval.Reasons;
                var score = ranked is null ? row.Eval.Score : 1000 - i;
                db.MatchResults.Add(new MatchResult
                {
                    StudentId = studentId,
                    ListingId = row.Listing.Id,
                    Score = score,
                    Reasons = reasons,
                });
            }
        }
        await db.SaveChangesAsync();
        return outcome;
    }

    private static List<(Listing Listing, MatchEvaluation Eval, string? Reason)> Order(
        List<(Listing Listing, MatchEvaluation Eval)> passing,
        IReadOnlyList<RankedItem>? ranked)
    {
        if (ranked is null)
            return passing.Select(x => (x.Listing, x.Eval, (string?)null)).ToList();

        var byId = passing.ToDictionary(x => x.Listing.Id);
        var seen = new HashSet<Guid>();
        var ordered = new List<(Listing Listing, MatchEvaluation Eval, string? Reason)>();
        foreach (var item in ranked)
        {
            if (!byId.TryGetValue(item.Id, out var row) || !seen.Add(item.Id)) continue;
            var reason = item.Reason.Length >= 8 ? item.Reason : null;
            ordered.Add((row.Listing, row.Eval, reason));
        }
        foreach (var row in passing)
            if (seen.Add(row.Listing.Id))
                ordered.Add((row.Listing, row.Eval, null));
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
