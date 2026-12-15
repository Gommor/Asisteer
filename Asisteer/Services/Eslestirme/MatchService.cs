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
/// Sert filtre (seviye, bölüm, çalışma şekli, gidip gelinemeyen şehir) kuraldır. Geçen ilanlar, öğrenci yapay zekâ ile işlemeye
/// onay verdiyse Gemini ile sıralanır; model yalnızca ilan kimliklerinin sırasını döndürür. Anahtar, onay yoksa
/// veya çağrı düşerse kural puanı durur.
/// Gerekçe, eşleşen beceri ve ifadelerden kurulmuş sabit bir edilgen cümledir; modelden gelmez.
/// Sayfa açılışında yeniden hesaplanmaz.
/// </summary>
public class MatchService(AppDbContext db, GeminiClient gemini, LlmThrottle throttle, ILogger<MatchService> log)
{
    /// <summary>
    /// Kural puanı (100): beceri 40, ilgi ve metin 20 (tanıtım, eğitim ve deneyim), konum ve çalışma şekli 30,
    /// haftalık saat 10. Önce sert filtreler: düzey, bölüm, çalışma şekli ve gidip gelinemeyen şehir.
    /// </summary>
    public static MatchEvaluation Evaluate(StudentProfile s, Listing l)
    {
        var reasons = new List<string>();

        // Başvuru uygunluğu: seviye ve bölüm.
        if (l.CandidateLevels.Count > 0 && !l.CandidateLevels.Contains(s.LevelKey))
            return new(false, false, 0, reasons, "İlan senin seviyene açık değil.");
        if (l.DepartmentIds.Count > 0 && (s.DepartmentId is null || !l.DepartmentIds.Contains(s.DepartmentId.Value)))
            return new(false, false, 0, reasons, "İlan bölümüne açık değil.");

        // Sert filtre: çalışma şekli ve şehir. Hibritte yakın şehir (150 km), yerinde günlük gidiş mesafesi (90 km) olur.
        if (!s.AcceptedModes.HasFlag(l.WorkMode.ToFlag()))
            return new(true, false, 0, reasons, $"{l.WorkMode.Label()} çalışmayı kabul etmiyorsun.");
        var place = Place(s, l);
        if (!place.Allowed)
            return new(true, false, 0, reasons, $"İlan {l.City} şehrinde ve taşınmaya açık değilsin.");

        double score = 0;

        // Beceri (40): istenen becerilerden kaçı öğrencide var.
        var common = l.Skills.Where(ls => s.Skills.Any(ss => SkillsMatch(ss, ls))).ToList();
        score += l.Skills.Count > 0 ? 40.0 * common.Count / l.Skills.Count : 20;

        // İlgi ve metin (20): tanıtım, eğitim ve deneyimdeki sözcüklerin ilan metniyle örtüşmesi. Beceri sözcükleri
        // beceri puanında sayıldığı için burada sayılmaz.
        var shared = SharedWords(s, l);
        score += Math.Min(20, shared.Count * 4);

        // Konum ve çalışma şekli (30): uzaktan ya da aynı şehir tam puan; yakınlık çalışma şekline göre puanlanır.
        score += place.Points;

        // Haftalık saat (10).
        if (l.HoursPerWeek > 0)
            score += s.HoursPerWeek >= l.HoursPerWeek ? 10 : 10.0 * s.HoursPerWeek / l.HoursPerWeek;
        else score += 10;

        return new(true, true, Math.Round(score, 1), [FitSentence(common, l.Skills.Count, shared.Take(4).ToList())], null);
    }

    /// <summary>Konum ve çalışma şekli: filtreyi geçiyor mu, kaç puan, şehirler ne kadar yakın.</summary>
    internal readonly record struct PlaceFit(bool Allowed, double Points, Proximity Proximity, double? Km);

    internal static PlaceFit Place(StudentProfile s, Listing l)
    {
        if (l.WorkMode == WorkMode.Remote) return new(true, 30, Proximity.Same, null);
        var proximity = CityDistance.Of(s.City, l.City);
        var km = CityDistance.Km(s.City, l.City);
        var reachable = Reachable(l.WorkMode, proximity, km);
        if (!reachable && !s.CanRelocate) return new(false, 0, proximity, km);
        double points = (l.WorkMode, proximity) switch
        {
            (_, Proximity.Same) => 30,
            (WorkMode.Hybrid, Proximity.Near) => 24,
            (WorkMode.Hybrid, Proximity.Region) => 16,
            (WorkMode.Hybrid, _) => 10,
            (_, Proximity.Near) => 18,
            (_, Proximity.Region) => 10,
            _ => 8,
        };
        return new(true, points, proximity, km);
    }

    /// <summary>Taşınmadan gidip gelinebilir mi: aynı şehir, hibritte yakın şehir (150 km), yerinde günlük gidiş mesafesi (90 km).</summary>
    private static bool Reachable(WorkMode mode, Proximity proximity, double? km) =>
        mode == WorkMode.Remote
        || proximity == Proximity.Same
        || (mode == WorkMode.Hybrid && proximity == Proximity.Near)
        || (mode == WorkMode.OnSite && km <= CityDistance.DailyCommuteKm);

    /// <summary>
    /// Uyum etiketini bir kademe düşüren durum: öğrencinin ayırabileceği süre ilanın istediğinin yarısından az ya da
    /// ilan için taşınması gerekiyor (taşınmaya açık olduğu için filtreden geçmiş). Yoksa null.
    /// </summary>
    public static string? FitPenalty(StudentProfile s, Listing l)
    {
        var hoursShort = l.HoursPerWeek > 0 && s.HoursPerWeek * 2 < l.HoursPerWeek;
        var needsMove = l.WorkMode != WorkMode.Remote
            && !Reachable(l.WorkMode, CityDistance.Of(s.City, l.City), CityDistance.Km(s.City, l.City));
        return (hoursShort, needsMove) switch
        {
            (true, true) => "ayırabileceğin süre istenenin yarısından az ve taşınman gerekiyor",
            (true, false) => "ayırabileceğin süre istenenin yarısından az",
            (false, true) => "ilan için taşınman gerekiyor",
            _ => null,
        };
    }

    /// <summary>
    /// Uyum etiketi: istenen becerilerin ne kadarının öğrencide olduğuna göre (<see cref="FitScale"/>); saat ya da konum
    /// ciddi yetersizse (<see cref="FitPenalty"/>) bir kademe düşer. Çok uyumlu → Uyumlu, Uyumlu → Az uyumlu.
    /// </summary>
    public static int FitBand(StudentProfile s, Listing l)
    {
        var band = FitScale.FromSkills(s.Skills, l.Skills);
        return FitPenalty(s, l) is null ? band : FitScale.Lower(band);
    }

    /// <summary>Eğitim (alan, tez) ve deneyim (görev, birim, özet) metni.</summary>
    private static string CareerText(StudentProfile s) => string.Join(' ',
        s.Education.Select(e => $"{e.Field} {e.Thesis}")
            .Concat(s.Experience.Select(x => $"{x.Title} {x.Unit} {x.Summary}")));

    /// <summary>Tanıtım, eğitim ve deneyim ile ilan metninin ortak sözcükleri; beceri sözcükleri hariç, alfabetik.</summary>
    private static List<string> SharedWords(StudentProfile s, Listing l)
    {
        var studentTokens = TextUtil.Tokens($"{s.Goal} {s.Bio} {CareerText(s)}");
        var listingTokens = TextUtil.Tokens($"{l.Title} {l.Description}");
        var skillWords = TextUtil.Tokens(string.Join(' ', s.Skills.Concat(l.Skills)));
        return studentTokens.Intersect(listingTokens)
            .Where(t => !skillWords.Contains(t))
            .OrderBy(t => t, StringComparer.Create(Catalog.Tr, false))
            .ToList();
    }

    /// <summary>İlanla ilgili ilk deneyim ya da eğitim kaydı: metni ilanın konusu ya da becerileriyle örtüşen.</summary>
    private static string? RelatedCareer(StudentProfile s, Listing l)
    {
        var listingWords = TextUtil.Tokens($"{l.Title} {l.Description} {string.Join(' ', l.Skills)}");
        foreach (var x in s.Experience.Ordered())
        {
            var words = TextUtil.Tokens($"{x.Title} {x.Unit} {x.Summary}");
            if (words.Overlaps(listingWords) || l.Skills.Any(sk => SkillMentioned($"{x.Title} {x.Unit} {x.Summary}", sk)))
                return $"İlgili deneyimin var: {x.Title}{(string.IsNullOrWhiteSpace(x.Organization) ? "" : ", " + x.Organization)}";
        }
        var deptNames = Catalog.Departments.Where(d => l.DepartmentIds.Contains(d.Id)).Select(d => d.Name).ToList();
        foreach (var e in s.Education.Ordered())
        {
            var words = TextUtil.Tokens($"{e.Field} {e.Thesis}");
            if (deptNames.Contains(e.Field) || words.Overlaps(listingWords))
                return $"İlgili eğitimin var: {e.Level.Label()}, {e.Field}";
        }
        return null;
    }

    private static bool SkillMentioned(string text, string skill)
    {
        var key = SkillMatch.Key(skill);
        return key.Length >= 3 && (" " + SkillMatch.Key(text) + " ").Contains(" " + key + " ", StringComparison.Ordinal);
    }

    /// <summary>
    /// Öğrenciye gösterilen açıklama: sayı yerine ölçüt başına bir satır. Beceri, eksik beceri, konu, ilgili deneyim,
    /// konum ve haftalık saat. Kural puanının parçalarıyla aynı hesaptan gelir; modelden gelmez, her seferinde aynıdır.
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

        var shared = SharedWords(s, l).Take(3).ToList();
        if (shared.Count > 0)
            lines.Add(new(FitKind.Yes, $"Profilin ilanın konusuyla örtüşüyor: {JoinTr(shared)}"));
        if (RelatedCareer(s, l) is string career)
            lines.Add(new(FitKind.Yes, career));

        var place = Place(s, l);
        var km = place.Km is double d ? $"yaklaşık {Math.Max(10, Math.Round(d / 10) * 10):0} km" : null;
        if (l.WorkMode == WorkMode.Remote)
            lines.Add(new(FitKind.Yes, "İlan uzaktan, şehir sorun değil"));
        else if (place.Proximity == Proximity.Same)
            lines.Add(new(FitKind.Yes, $"İlan senin şehrinde: {l.City}"));
        else if (l.WorkMode == WorkMode.Hybrid && place.Proximity == Proximity.Near)
            lines.Add(new(FitKind.Partial, $"İlan {l.City} şehrinde, {km} uzakta; hibrit çalışmada gidip gelinebilir"));
        else if (l.WorkMode == WorkMode.OnSite && place.Km <= CityDistance.DailyCommuteKm)
            lines.Add(new(FitKind.Partial, $"İlan {l.City} şehrinde, {km} uzakta; her gün gidip gelmen gerekir"));
        else
            lines.Add(new(FitKind.Partial, $"İlan {l.City} şehrinde{(km is null ? "" : $" ({km})")}; taşınmaya açık olduğunu belirttin"));

        if (l.HoursPerWeek > 0)
            lines.Add(s.HoursPerWeek >= l.HoursPerWeek
                ? new(FitKind.Yes, "Haftalık ayırabileceğin süre yetiyor")
                : new(FitKind.Partial, $"İlan haftada {l.HoursPerWeek} saat istiyor, sen {s.HoursPerWeek} saat ayırabiliyorsun"));

        var band = FitScale.FromSkills(s.Skills, l.Skills);
        if (FitPenalty(s, l) is string why && FitScale.Lower(band) != band)
            lines.Add(new(FitKind.Partial, $"Uyum etiketi beceriye göre bir kademe düşük gösteriliyor: {why}"));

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

    /// <summary>İki beceri aynı mı; kurallar <see cref="SkillMatch"/>'te.</summary>
    internal static bool SkillsMatch(string studentSkill, string listingSkill) => SkillMatch.Matches(studentSkill, listingSkill);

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
