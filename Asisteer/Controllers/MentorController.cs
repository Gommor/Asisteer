using Asisteer.Data;
using Asisteer.Models;
using Asisteer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

[Authorize(Roles = nameof(UserRole.Mentor))]
public class MentorController(AppDbContext db) : AppController
{
    [HttpGet("/akademisyen")]
    public async Task<IActionResult> Index()
    {
        var uid = CurrentUserId;
        var profile = await db.MentorProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == uid);
        if (profile is null) return RedirectToAction(nameof(Profile));

        var all = await db.Listings.AsNoTracking().Where(l => l.MentorId == uid).OrderByDescending(l => l.UpdatedAt).ToListAsync();
        var pending = await db.Applications.AsNoTracking()
            .Where(a => a.Listing.MentorId == uid && (a.Status == ApplicationStatus.Pending || a.Status == ApplicationStatus.Waitlisted))
            .GroupBy(a => a.ListingId).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
        var projects = await db.Projects.AsNoTracking()
            .Where(p => p.Application.Listing.MentorId == uid && p.Status == ProjectStatus.Active)
            .Include(p => p.Application).ThenInclude(a => a.Listing)
            .Include(p => p.Application).ThenInclude(a => a.Student).ThenInclude(u => u.StudentProfile)
            .ToListAsync();

        return View(new MentorDashboardVm
        {
            Profile = profile,
            Drafts = all.Where(l => l.Status == ListingStatus.Draft).ToList(),
            Listings = all.Where(l => l.Status != ListingStatus.Draft).ToList(),
            PendingByListing = pending.ToDictionary(x => x.Key, x => x.Count),
            Projects = projects,
        });
    }

    [HttpGet("/akademisyen/profil")]
    public async Task<IActionResult> Profile(string? devam)
    {
        var p = await db.MentorProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == CurrentUserId);
        var vm = p is null
            ? new MentorProfileVm { IsNew = true }
            : new MentorProfileVm
            {
                FullName = p.FullName,
                Title = p.Title,
                Institution = p.Institution,
                Department = p.Department,
                InstitutionType = p.InstitutionType,
                City = p.City,
                FieldsText = TextUtil.JoinTags(p.Fields),
                ProfileUrl = p.ProfileUrl,
                About = p.About,
            };
        vm.ContinueToListing = devam == "ilan";
        return View(vm);
    }

    [HttpPost("/akademisyen/profil")]
    public async Task<IActionResult> Profile(MentorProfileVm vm)
    {
        if (vm.InstitutionType is InstitutionType institutionType && !Enum.IsDefined(institutionType))
            ModelState.AddModelError(nameof(vm.InstitutionType), "Listeden bir kurum tipi seç.");
        if (!Catalog.IsCity(vm.City)) ModelState.AddModelError(nameof(vm.City), "Listeden bir şehir seç.");
        var fields = TextUtil.ParseTags(vm.FieldsText, 12);
        if (fields.Count == 0) ModelState.AddModelError(nameof(vm.FieldsText), "En az bir çalışma alanı yaz.");
        if (!string.IsNullOrWhiteSpace(vm.ProfileUrl)
            && !(Uri.TryCreate(vm.ProfileUrl, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"))
            ModelState.AddModelError(nameof(vm.ProfileUrl), "Adres http:// ya da https:// ile başlamalı.");
        if (!ModelState.IsValid) return View(vm);

        var uid = CurrentUserId;
        var p = await db.MentorProfiles.FirstOrDefaultAsync(x => x.UserId == uid);
        var isNew = p is null;
        if (p is null)
        {
            p = new MentorProfile { UserId = uid };
            db.MentorProfiles.Add(p);
        }

        p.FullName = vm.FullName.Trim();
        p.Title = vm.Title.Trim();
        p.Institution = vm.Institution.Trim();
        p.Department = vm.Department.Trim();
        p.InstitutionType = vm.InstitutionType!.Value;
        p.City = vm.City;
        p.Fields = fields;
        p.ProfileUrl = string.IsNullOrWhiteSpace(vm.ProfileUrl) ? null : vm.ProfileUrl.Trim();
        p.About = string.IsNullOrWhiteSpace(vm.About) ? null : vm.About.Trim();
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();

        if (vm.ContinueToListing)
        {
            Flash(isNew ? "Profilin hazır. İlanını yazabilirsin." : "Profilin güncellendi.");
            return Redirect("/akademisyen/ilan-ver");
        }

        Flash(isNew ? "Profilin hazır. İlk ilanını verebilirsin." : "Profilin güncellendi.");
        return RedirectToAction(nameof(Index));
    }
}
