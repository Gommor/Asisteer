using System.Text.Json;
using Asisteer.Data;
using Asisteer.Models;
using Asisteer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

public class ListingsController(AppDbContext db, ApplicationService applications, GeminiClient gemini, LlmThrottle throttle, CvProtector cvs) : AppController
{
    private const int PageSize = 6;

    [HttpGet("/ilanlar")]
    public async Task<IActionResult> Index(string? q, string? sehir, WorkMode? mod, string? seviye, Compensation? ucret, int sayfa = 1)
    {
        var query = db.Listings.AsNoTracking().Where(l => l.Status == ListingStatus.Published || l.Status == ListingStatus.Full);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            var pattern = $"%{term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            query = query.Where(l => EF.Functions.ILike(l.Title, pattern)
                || EF.Functions.ILike(l.Description, pattern)
                || EF.Functions.ILike(string.Join(" ", l.Skills), pattern));
        }
        if (!string.IsNullOrWhiteSpace(sehir)) query = query.Where(l => l.City == sehir);
        if (mod is not null) query = query.Where(l => l.WorkMode == mod);
        if (!string.IsNullOrWhiteSpace(seviye) && Labels.AllLevelKeys.Contains(seviye))
            query = query.Where(l => l.CandidateLevels.Contains(seviye));
        if (ucret is not null) query = query.Where(l => l.Compensation == ucret);

        var total = await query.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        sayfa = Math.Clamp(sayfa, 1, pages);
        var items = await query
            .OrderBy(l => l.Status == ListingStatus.Published ? 0 : 1).ThenByDescending(l => l.PublishedAt)
            .Skip((sayfa - 1) * PageSize).Take(PageSize)
            .Include(l => l.Mentor).ThenInclude(u => u.MentorProfile)
            .ToListAsync();

        return View(new ListingIndexVm
        {
            Q = q, City = sehir, Mode = mod, Level = seviye, Pay = ucret,
            Page = sayfa, TotalPages = pages, TotalCount = total, Items = items,
        });
    }

    [HttpGet("/ilan/{slug}")]
    public async Task<IActionResult> Details(string slug)
    {
        var listing = await db.Listings.AsNoTracking()
            .Include(l => l.Mentor).ThenInclude(u => u.MentorProfile)
            .FirstOrDefaultAsync(l => l.Slug == slug);
        if (listing is null) return NotFound();

        var isOwner = User.Identity?.IsAuthenticated == true && listing.MentorId == CurrentUserId;
        if (listing.Status == ListingStatus.Draft) return isOwner ? RedirectToAction("Wizard", "MentorListings", new { id = listing.Id, step = 6 }) : NotFound();

        var vm = new ListingDetailVm
        {
            Listing = listing,
            Mentor = listing.Mentor.MentorProfile,
            DepartmentNames = Catalog.Departments.Where(d => listing.DepartmentIds.Contains(d.Id)).Select(d => d.Name).ToList(),
            MentorRating = await RatingAsync(listing.MentorId),
            IsOwner = isOwner,
            IsStudent = IsStudent,
        };

        if (IsStudent)
        {
            var uid = CurrentUserId;
            var profile = await db.StudentProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == uid);
            vm.StudentProfileReady = profile?.PublishedAt is not null;
            vm.Existing = await db.Applications.AsNoTracking().FirstOrDefaultAsync(a => a.ListingId == listing.Id && a.StudentId == uid);
            if (profile?.PublishedAt is not null)
            {
                var ev = MatchService.Evaluate(profile, listing);
                vm.Eligible = ev.Eligible;
                vm.BlockReason = ev.BlockReason;
                vm.Reasons = ev.Reasons;
                vm.FitLines = MatchService.Explain(profile, listing);
                if (ev.PassesFilters) vm.Fit = FitScale.FromSkills(profile.Skills, listing.Skills);
                vm.HasCv = await db.StudentCvs.AsNoTracking().AnyAsync(c => c.UserId == uid);
                vm.LlmConsent = await LlmConsent.HasAsync(db, uid);
                vm.Summary = await db.ListingSummaries.AsNoTracking()
                    .Where(s => s.StudentId == uid && s.ListingId == listing.Id)
                    .Select(s => s.Text)
                    .FirstOrDefaultAsync();
            }
        }
        return View(vm);
    }

    [Authorize(Roles = nameof(UserRole.Student)), HttpPost("/ilan/{slug}/ozet")]
    public async Task<IActionResult> Summary(string slug, string? llmonay)
    {
        var listing = await db.Listings.AsNoTracking().FirstOrDefaultAsync(l => l.Slug == slug && l.Status != ListingStatus.Draft);
        if (listing is null) return NotFound();

        var profile = await db.StudentProfiles.AsNoTracking().Include(p => p.Department)
            .FirstOrDefaultAsync(p => p.UserId == CurrentUserId && p.PublishedAt != null);
        if (profile is null)
        {
            FlashError("Özet için önce profilini yayınla.");
            return RedirectToAction(nameof(Details), new { slug });
        }
        if (!gemini.Enabled)
        {
            FlashError("Gemini anahtarı ayarlı değil. Özet çıkarılamadı.");
            return RedirectToAction(nameof(Details), new { slug });
        }
        if (!await LlmConsent.EnsureAsync(db, CurrentUserId, llmonay))
        {
            FlashError("Özet için verilerinin yapay zekâ ile işlenmesine onay vermelisin.");
            return RedirectToAction(nameof(Details), new { slug });
        }
        if (!throttle.TryAcquire(CurrentUserId, out var wait))
        {
            FlashError(LlmThrottle.Message(wait));
            return RedirectToAction(nameof(Details), new { slug });
        }

        var pdf = cvs.Unprotect(await db.StudentCvs.AsNoTracking()
            .Where(c => c.UserId == profile.UserId)
            .Select(c => c.Content)
            .FirstOrDefaultAsync());
        try
        {
            var result = await gemini.SummarizeListingAsync(
                pdf,
                new StudentBrief(
                    Labels.LevelLabel(profile.Stage, profile.Status),
                    profile.DepartmentLabel,
                    string.Join(", ", profile.Skills),
                    profile.Goal),
                listing.Title,
                listing.Description,
                string.Join(", ", listing.Skills),
                known: KnownPersonalData.ForStudent(profile));
            var text = result.Value;
            FlashNotice(result.Info.Notice());

            var row = await db.ListingSummaries.FirstOrDefaultAsync(s => s.StudentId == profile.UserId && s.ListingId == listing.Id);
            if (row is null)
            {
                db.ListingSummaries.Add(new ListingSummary
                {
                    StudentId = profile.UserId,
                    ListingId = listing.Id,
                    Text = text,
                });
            }
            else
            {
                row.Text = text;
                row.CreatedAt = DateTimeOffset.UtcNow;
            }
            await db.SaveChangesAsync();
        }
        catch (GeminiException ex) when (ex.Failure == GeminiFailure.RateLimit)
        {
            FlashError("Ücretsiz kota doldu. Yarın tekrar dene.");
        }
        catch (GeminiException ex) when (ex.Failure == GeminiFailure.BadKey)
        {
            FlashError("Gemini anahtarı geçersiz. Özet çıkarılamadı.");
        }
        catch (GeminiException ex) when (ex.Failure == GeminiFailure.InvalidOutput)
        {
            FlashError("Yapay zekâ çıktısı doğrulamadan geçmedi, gösterilmedi. Tekrar dene.");
        }
        catch (Exception ex) when (ex is GeminiException or JsonException)
        {
            FlashError("Özet şu an çıkarılamadı. Biraz sonra tekrar dene.");
        }
        return RedirectToAction(nameof(Details), new { slug });
    }

    [Authorize(Roles = nameof(UserRole.Student)), HttpPost("/ilan/{slug}/basvur")]
    public async Task<IActionResult> Apply(string slug, string? gerekce)
    {
        var listing = await db.Listings.AsNoTracking().FirstOrDefaultAsync(l => l.Slug == slug);
        if (listing is null) return NotFound();

        var answers = listing.Questions.ToDictionary(q => q.Id, q => Request.Form[$"q_{q.Id}"].Where(v => v is not null).Select(v => v!).ToArray());
        var result = await applications.ApplyAsync(CurrentUserId, listing.Id, gerekce, answers);
        if (!result.Ok)
        {
            FlashError(result.Error!);
            // Girilenleri kaybetmemek için gerekçeyi geçici olarak taşı.
            TempData["Gerekce"] = gerekce;
            return RedirectToAction(nameof(Details), new { slug });
        }
        Flash("Başvurun gönderildi. Akademisyenin kararını başvurularım sayfasında görürsün.");
        return RedirectToAction("Applications", "Student");
    }

    private async Task<RatingVm?> RatingAsync(Guid mentorId)
    {
        var scores = await db.Evaluations.AsNoTracking()
            .Where(e => e.ToUserId == mentorId && e.FromSide == UserRole.Student)
            .Select(e => (e.Score1 + e.Score2 + e.Score3) / 3.0).ToListAsync();
        // Anonimlik: en az üç değerlendirme birikmeden ortalama gösterilmez.
        return scores.Count >= 3 ? new RatingVm { Average = scores.Average(), Count = scores.Count } : null;
    }
}
