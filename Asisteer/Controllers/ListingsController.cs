using Asisteer.Data;
using Asisteer.Models;
using Asisteer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

public class ListingsController(AppDbContext db, ApplicationService applications) : AppController
{
    private const int PageSize = 12;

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
                var stored = await db.MatchResults.AsNoTracking()
                    .FirstOrDefaultAsync(m => m.StudentId == uid && m.ListingId == listing.Id);
                vm.Reasons = stored is { Reasons.Count: > 0 } ? stored.Reasons : ev.Reasons;
                if (ev.PassesFilters) vm.Fit = FitScale.FromSkills(profile.Skills, listing.Skills);
            }
        }
        return View(vm);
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
