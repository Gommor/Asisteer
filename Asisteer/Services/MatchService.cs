using Asisteer.Data;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Services;

public record MatchEvaluation(bool Eligible, bool PassesFilters, double Score, List<string> Reasons, string? BlockReason);

/// <summary>
/// Kural tabanlı eşleştirme. Sert filtre (seviye, bölüm, çalışma şekli, şehir) sonra puan
/// (beceri, ilgi örtüşmesi, konum, saat). Sonuçlar hesaplanıp MatchResults tablosunda saklanır;
/// gerekçeler yalnızca profil ve ilan verisinden üretilir.
/// </summary>
public class MatchService(AppDbContext db)
{
    public static MatchEvaluation Evaluate(StudentProfile s, Listing l)
    {
        var reasons = new List<string>();

        // Başvuru uygunluğu: seviye ve bölüm.
        if (l.CandidateLevels.Count > 0 && !l.CandidateLevels.Contains(s.LevelKey))
            return new(false, false, 0, reasons, "İlan senin seviyene açık değil.");
        if (l.DepartmentIds.Count > 0 && (s.DepartmentId is null || !l.DepartmentIds.Contains(s.DepartmentId.Value)))
            return new(false, false, 0, reasons, "İlan bölümüne açık değil.");

        reasons.Add($"{Labels.LevelLabel(s.Stage, s.Status)} adaylara açık");
        if (l.DepartmentIds.Count > 0) reasons.Add("Bölümün ilanın bölüm kriterine uyuyor");

        // Sert filtre: çalışma şekli ve şehir.
        if (!s.AcceptedModes.HasFlag(l.WorkMode.ToFlag()))
            return new(true, false, 0, reasons, $"{l.WorkMode.Label()} çalışmayı kabul etmiyorsun.");

        var sameCity = TextUtil.NormalizeCity(s.City) == TextUtil.NormalizeCity(l.City);
        if (l.WorkMode != WorkMode.Remote && !sameCity && !s.CanRelocate)
            return new(true, false, 0, reasons, $"İlan {l.City} şehrinde ve taşınmaya açık değilsin.");

        double score = 0;

        // Beceri örtüşmesi (40).
        if (l.Skills.Count > 0)
        {
            var common = l.Skills.Where(ls => s.Skills.Any(ss => SkillMatch(ss, ls))).ToList();
            score += 40.0 * common.Count / l.Skills.Count;
            if (common.Count > 0)
                reasons.Add($"{common.Count} ortak beceri: {string.Join(", ", common.Take(4))}");
        }
        else score += 20;

        // İlgi ve metin örtüşmesi (20).
        var studentTokens = TextUtil.Tokens($"{s.Goal} {s.Bio} {string.Join(' ', s.Skills)}");
        var listingTokens = TextUtil.Tokens($"{l.Title} {l.Description} {string.Join(' ', l.Skills)}");
        var shared = studentTokens.Intersect(listingTokens).OrderBy(x => x).ToList();
        score += Math.Min(20, shared.Count * 4);
        if (shared.Count >= 2) reasons.Add($"İlgi alanın ilanla örtüşüyor: {string.Join(", ", shared.Take(4))}");

        // Çalışma şekli ve konum (30).
        if (l.WorkMode == WorkMode.Remote)
        {
            score += 30;
            reasons.Add("Uzaktan çalışmaya uygun");
        }
        else if (sameCity)
        {
            score += 30;
            reasons.Add($"Aynı şehir: {l.City}");
        }
        else
        {
            score += 12;
            reasons.Add($"{l.City} şehrine taşınmaya açıksın");
        }

        // Haftalık saat (10).
        if (l.HoursPerWeek > 0)
        {
            if (s.HoursPerWeek >= l.HoursPerWeek)
            {
                score += 10;
                reasons.Add($"Haftada {l.HoursPerWeek} saat ayırabiliyorsun");
            }
            else
            {
                score += 10.0 * s.HoursPerWeek / l.HoursPerWeek;
                reasons.Add($"İlan haftada {l.HoursPerWeek} saat istiyor, sen {s.HoursPerWeek} saat ayırabiliyorsun");
            }
        }
        else score += 10;

        return new(true, true, Math.Round(score, 1), reasons, null);
    }

    private static bool SkillMatch(string studentSkill, string listingSkill) =>
        studentSkill == listingSkill
        || (studentSkill.Length >= 4 && listingSkill.Contains(studentSkill))
        || (listingSkill.Length >= 4 && studentSkill.Contains(listingSkill));

    /// <summary>Öğrencinin tüm yayındaki ilanlarla eşleşmelerini yeniden hesaplar ve saklar.</summary>
    public async Task RecomputeForStudentAsync(Guid studentId)
    {
        var old = await db.MatchResults.Where(m => m.StudentId == studentId).ToListAsync();
        db.MatchResults.RemoveRange(old);

        var student = await db.StudentProfiles.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == studentId);
        if (student?.PublishedAt is not null)
        {
            var listings = await db.Listings.AsNoTracking().Where(l => l.Status == ListingStatus.Published).ToListAsync();
            foreach (var l in listings)
            {
                var ev = Evaluate(student, l);
                if (!ev.PassesFilters) continue;
                db.MatchResults.Add(new MatchResult { StudentId = studentId, ListingId = l.Id, Score = ev.Score, Reasons = ev.Reasons });
            }
        }
        await db.SaveChangesAsync();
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
