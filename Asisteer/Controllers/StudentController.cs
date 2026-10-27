using Asisteer.Data;
using Asisteer.Models;
using Asisteer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

[Authorize(Roles = nameof(UserRole.Student))]
public class StudentController(AppDbContext db, MatchService matches, ApplicationService applications) : AppController
{
    [HttpGet("/ogrenci")]
    public async Task<IActionResult> Index()
    {
        var uid = CurrentUserId;
        var profile = await db.StudentProfiles.AsNoTracking().Include(p => p.Department).FirstOrDefaultAsync(p => p.UserId == uid);
        if (profile?.PublishedAt is null) return RedirectToAction(nameof(Profile));

        var matchRows = await db.MatchResults.AsNoTracking()
            .Where(m => m.StudentId == uid && m.Listing.Status == ListingStatus.Published
                && !db.Applications.Any(a => a.ListingId == m.ListingId && a.StudentId == uid && a.Status != ApplicationStatus.Withdrawn))
            .OrderByDescending(m => m.Score).ThenByDescending(m => m.Listing.PublishedAt)
            .Take(12)
            .Include(m => m.Listing).ThenInclude(l => l.Mentor).ThenInclude(u => u.MentorProfile)
            .ToListAsync();

        var apps = await db.Applications.AsNoTracking()
            .Where(a => a.StudentId == uid && a.Status != ApplicationStatus.Withdrawn)
            .Include(a => a.Listing).OrderByDescending(a => a.CreatedAt).Take(5).ToListAsync();

        var projects = await db.Projects.AsNoTracking()
            .Where(p => p.Application.StudentId == uid && p.Status == ProjectStatus.Active)
            .Include(p => p.Application).ThenInclude(a => a.Listing).ToListAsync();

        return View(new StudentDashboardVm
        {
            Profile = profile,
            Matches = matchRows.Select(m => new MatchCardVm { Listing = m.Listing, Reasons = m.Reasons }).ToList(),
            Applications = apps,
            Projects = projects,
        });
    }

    [HttpGet("/ogrenci/profil")]
    public async Task<IActionResult> Profile()
    {
        var p = await db.StudentProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == CurrentUserId);
        var vm = p is null
            ? new StudentProfileVm { IsNew = true }
            : new StudentProfileVm
            {
                IsNew = p.PublishedAt is null,
                FullName = p.FullName,
                Stage = p.Stage,
                Status = p.Status,
                DepartmentId = p.DepartmentId,
                DepartmentCustom = p.DepartmentId is null ? p.DepartmentCustom : null,
                University = p.University,
                SkillsText = TextUtil.JoinTags(p.Skills),
                HoursPerWeek = p.HoursPerWeek,
                Remote = p.AcceptedModes.HasFlag(WorkModes.Remote),
                Hybrid = p.AcceptedModes.HasFlag(WorkModes.Hybrid),
                OnSite = p.AcceptedModes.HasFlag(WorkModes.OnSite),
                City = p.City,
                CanRelocate = p.CanRelocate,
                Goal = string.IsNullOrWhiteSpace(p.Bio) ? p.Goal : p.Goal.TrimEnd() + "\n\n" + p.Bio.Trim(),
                ContactEmail = p.ContactEmail,
                GithubUrl = p.GithubUrl,
                OtherLinks = p.OtherLinks,
            };
        return View(vm);
    }

    [HttpPost("/ogrenci/profil")]
    public async Task<IActionResult> Profile(StudentProfileVm vm)
    {
        if (!Catalog.IsCity(vm.City)) ModelState.AddModelError(nameof(vm.City), "Listeden bir şehir seç.");
        var customDept = string.IsNullOrWhiteSpace(vm.DepartmentCustom) ? null : vm.DepartmentCustom.Trim();
        if (vm.DepartmentId is not null && !Catalog.Departments.Any(d => d.Id == vm.DepartmentId))
            ModelState.AddModelError(nameof(vm.DepartmentId), "Listeden bir bölüm seç.");
        if (vm.DepartmentId is null && customDept is null)
            ModelState.AddModelError(nameof(vm.DepartmentId), "Bölümünü listeden seç ya da Diğer ile yaz.");
        if (vm.DepartmentId is not null) customDept = null;
        if (!vm.Remote && !vm.Hybrid && !vm.OnSite)
            ModelState.AddModelError(nameof(vm.Remote), "En az bir çalışma şeklini seç.");

        string? contactEmail = null;
        if (!string.IsNullOrWhiteSpace(vm.ContactEmail))
        {
            if (!AuthService.IsValidEmail(vm.ContactEmail))
                ModelState.AddModelError(nameof(vm.ContactEmail), "Geçerli bir e-posta adresi gir.");
            else
                contactEmail = Asisteer.Data.User.NormalizeEmail(vm.ContactEmail);
        }
        string? github = null;
        if (!string.IsNullOrWhiteSpace(vm.GithubUrl) && !TextUtil.TryHttpsUrl(vm.GithubUrl, out github, githubOnly: true))
            ModelState.AddModelError(nameof(vm.GithubUrl), "GitHub adresini github.com/kullanici biçiminde yaz.");
        string? otherLinks = null;
        if (!string.IsNullOrWhiteSpace(vm.OtherLinks) && !TextUtil.TryLinkList(vm.OtherLinks, out otherLinks, out var linkError))
            ModelState.AddModelError(nameof(vm.OtherLinks), linkError);

        if (!ModelState.IsValid) return View(vm);

        var uid = CurrentUserId;
        var p = await db.StudentProfiles.FirstOrDefaultAsync(x => x.UserId == uid);
        var isNew = p is null;
        if (p is null)
        {
            p = new StudentProfile { UserId = uid };
            db.StudentProfiles.Add(p);
        }

        p.FullName = vm.FullName.Trim();
        p.Stage = vm.Stage;
        p.Status = vm.Status;
        p.DepartmentId = vm.DepartmentId;
        p.DepartmentCustom = customDept;
        p.University = vm.University.Trim();
        p.Skills = TextUtil.ParseTags(vm.SkillsText);
        p.HoursPerWeek = vm.HoursPerWeek;
        p.AcceptedModes = (vm.Remote ? WorkModes.Remote : 0) | (vm.Hybrid ? WorkModes.Hybrid : 0) | (vm.OnSite ? WorkModes.OnSite : 0);
        p.City = vm.City;
        p.CanRelocate = vm.CanRelocate;
        p.Goal = vm.Goal.Trim();
        p.Bio = null;
        p.ContactEmail = contactEmail;
        p.GithubUrl = github;
        p.OtherLinks = otherLinks;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        p.PublishedAt ??= DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();

        await matches.RecomputeForStudentAsync(uid);
        Flash(isNew || vm.IsNew ? "Profilin yayında. Sana uyan ilanlar aşağıda." : "Profilin güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/ogrenci/basvurular")]
    public async Task<IActionResult> Applications()
    {
        var apps = await db.Applications.AsNoTracking()
            .Where(a => a.StudentId == CurrentUserId)
            .Include(a => a.Listing).ThenInclude(l => l.Mentor).ThenInclude(u => u.MentorProfile)
            .Include(a => a.Project)
            .OrderByDescending(a => a.CreatedAt).ToListAsync();
        return View(apps);
    }

    [HttpPost("/ogrenci/basvurular/{id:guid}/geri-cek")]
    public async Task<IActionResult> Withdraw(Guid id)
    {
        var result = await applications.WithdrawAsync(CurrentUserId, id);
        if (result.Ok) Flash("Başvurun geri çekildi.");
        else FlashError(result.Error!);
        return RedirectToAction(nameof(Applications));
    }
}
