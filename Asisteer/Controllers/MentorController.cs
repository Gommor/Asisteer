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
        if (profile?.PublishedAt is null) return Redirect("/akademisyen/baslangic");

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
        if (p?.PublishedAt is null)
            return Redirect("/akademisyen/baslangic" + (devam == "ilan" ? "?devam=ilan" : ""));
        var target = $"/akademisyenler/{CurrentUserId}";
        if (Request.Query.ContainsKey("dogrula")) target += "?dogrula=1";
        return Redirect(target);
    }

    [HttpGet("/akademisyen/profil/duzenle")]
    public async Task<IActionResult> Edit(string? devam)
    {
        var p = await db.MentorProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == CurrentUserId);
        if (p?.PublishedAt is null)
            return Redirect("/akademisyen/baslangic" + (devam == "ilan" ? "?devam=ilan" : ""));
        return View("Profile", ToMentorVm(p, devam == "ilan"));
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
        p.PublishedAt ??= DateTimeOffset.UtcNow;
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

    private static readonly string[] MentorStepTitles = ["Sen", "Kurum", "Çalışma", "Bağlantı", "Doğrulama", "Önizleme"];

    [HttpGet("/akademisyen/baslangic")]
    public async Task<IActionResult> Start(int adim = 0, string? devam = null)
    {
        var p = await db.MentorProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == CurrentUserId);
        if (p?.PublishedAt is not null) return Redirect(devam == "ilan" ? "/akademisyen/ilan-ver" : $"/akademisyenler/{CurrentUserId}");
        var saved = Math.Clamp(p?.WizardStep is null or < 1 ? 1 : p.WizardStep, 1, MentorStepTitles.Length);
        var step = adim <= 0 ? saved : Math.Clamp(adim, 1, saved);
        return await ShowMentorStart(step, ToMentorVm(p, devam == "ilan"), saved, devam == "ilan");
    }

    [HttpPost("/akademisyen/baslangic")]
    public async Task<IActionResult> Start(int adim, string? devam, MentorProfileVm vm)
    {
        var listing = devam == "ilan";
        var tracked = await db.MentorProfiles.FirstOrDefaultAsync(x => x.UserId == CurrentUserId);
        if (tracked?.PublishedAt is not null) return Redirect(listing ? "/akademisyen/ilan-ver" : $"/akademisyenler/{CurrentUserId}");
        string Go(int step) => "/akademisyen/baslangic?adim=" + step + (listing ? "&devam=ilan" : "");

        switch (adim)
        {
            case 1:
                KeepOnly(nameof(vm.FullName), nameof(vm.Title));
                if (vm.FullName.Trim().Length < 3) ModelState.AddModelError(nameof(vm.FullName), "Adını yaz.");
                if (string.IsNullOrWhiteSpace(vm.Title)) ModelState.AddModelError(nameof(vm.Title), "Unvanını seç ya da yaz.");
                if (!ModelState.IsValid) return await ShowMentorStart(1, vm, listing: listing);
                tracked = await EnsureMentorDraft(tracked);
                tracked.FullName = vm.FullName.Trim();
                tracked.Title = vm.Title.Trim();
                tracked.WizardStep = Math.Max(tracked.WizardStep, 2);
                tracked.UpdatedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync();
                return Redirect(Go(2));
            case 2:
                KeepOnly(nameof(vm.Institution), nameof(vm.Department), nameof(vm.City), nameof(vm.InstitutionType));
                if (vm.InstitutionType is null || !Enum.IsDefined(vm.InstitutionType.Value))
                    ModelState.AddModelError(nameof(vm.InstitutionType), "Kurum tipini seç.");
                if (string.IsNullOrWhiteSpace(vm.Institution)) ModelState.AddModelError(nameof(vm.Institution), "Kurumunu seç ya da yaz.");
                if (string.IsNullOrWhiteSpace(vm.Department)) ModelState.AddModelError(nameof(vm.Department), "Bölümünü seç ya da yaz.");
                if (!Catalog.IsCity(vm.City)) ModelState.AddModelError(nameof(vm.City), "Listeden bir şehir seç.");
                if (!ModelState.IsValid) return await ShowMentorStart(2, vm, listing: listing);
                tracked = await EnsureMentorDraft(tracked);
                tracked.InstitutionType = vm.InstitutionType!.Value;
                tracked.Institution = vm.Institution.Trim();
                tracked.Department = vm.Department.Trim();
                tracked.City = vm.City;
                tracked.WizardStep = Math.Max(tracked.WizardStep, 3);
                tracked.UpdatedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync();
                return Redirect(Go(3));
            case 3:
                KeepOnly(nameof(vm.FieldsText), nameof(vm.About));
                var fields = TextUtil.ParseTags(vm.FieldsText, 12);
                if (fields.Count == 0) ModelState.AddModelError(nameof(vm.FieldsText), "En az bir çalışma alanı yaz.");
                if (!ModelState.IsValid) return await ShowMentorStart(3, vm, listing: listing);
                tracked = await EnsureMentorDraft(tracked);
                tracked.Fields = fields;
                tracked.About = string.IsNullOrWhiteSpace(vm.About) ? null : vm.About.Trim();
                tracked.WizardStep = Math.Max(tracked.WizardStep, 4);
                tracked.UpdatedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync();
                return Redirect(Go(4));
            case 4:
                KeepOnly(nameof(vm.ProfileUrl));
                if (!string.IsNullOrWhiteSpace(vm.ProfileUrl)
                    && !(Uri.TryCreate(vm.ProfileUrl, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"))
                    ModelState.AddModelError(nameof(vm.ProfileUrl), "Adres http:// ya da https:// ile başlamalı.");
                if (!ModelState.IsValid) return await ShowMentorStart(4, vm, listing: listing);
                tracked = await EnsureMentorDraft(tracked);
                tracked.ProfileUrl = string.IsNullOrWhiteSpace(vm.ProfileUrl) ? null : vm.ProfileUrl.Trim();
                tracked.WizardStep = Math.Max(tracked.WizardStep, 5);
                tracked.UpdatedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync();
                return Redirect(Go(5));
            case 5:
                tracked = await EnsureMentorDraft(tracked);
                tracked.WizardStep = Math.Max(tracked.WizardStep, 6);
                tracked.UpdatedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync();
                return Redirect(Go(6));
            case 6:
                tracked = await EnsureMentorDraft(tracked);
                var ready = ToMentorVm(tracked, listing);
                if (MissingMentorStep(ready) is int back)
                {
                    FlashError("Yayımlamadan önce eksik alanları tamamla.");
                    return Redirect(Go(back));
                }
                tracked.PublishedAt ??= DateTimeOffset.UtcNow;
                tracked.WizardStep = 6;
                tracked.UpdatedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync();
                Flash(listing ? "Profilin hazır. İlanını yazabilirsin." : "Profilin hazır. İlk ilanını verebilirsin.");
                return Redirect(listing ? "/akademisyen/ilan-ver" : "/akademisyen");
            default:
                return Redirect(Go(1));
        }
    }

    private async Task<IActionResult> ShowMentorStart(int step, MentorProfileVm vm, int? saved = null, bool listing = false)
    {
        var profile = await db.MentorProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == CurrentUserId);
        saved ??= Math.Clamp(profile?.WizardStep is null or < 1 ? 1 : profile.WizardStep, 1, MentorStepTitles.Length);
        vm.ContinueToListing = listing;
        ViewBag.Step = step;
        ViewBag.Saved = saved;
        ViewBag.Titles = MentorStepTitles;
        ViewBag.Listing = listing;
        ViewBag.VerifiedEmail = await db.Users.AsNoTracking().Where(u => u.Id == CurrentUserId).Select(u => u.VerifiedEmail).FirstOrDefaultAsync();
        return View("Start", vm);
    }

    private async Task<MentorProfile> EnsureMentorDraft(MentorProfile? profile)
    {
        if (profile is not null) return profile;
        profile = new MentorProfile { UserId = CurrentUserId, WizardStep = 1 };
        db.MentorProfiles.Add(profile);
        return profile;
    }

    private static int? MissingMentorStep(MentorProfileVm vm)
    {
        if (vm.FullName.Trim().Length < 3 || string.IsNullOrWhiteSpace(vm.Title)) return 1;
        if (vm.InstitutionType is null || string.IsNullOrWhiteSpace(vm.Institution) || string.IsNullOrWhiteSpace(vm.Department) || !Catalog.IsCity(vm.City))
            return 2;
        if (TextUtil.ParseTags(vm.FieldsText, 12).Count == 0) return 3;
        return null;
    }

    private void KeepOnly(params string[] keys)
    {
        foreach (var key in ModelState.Keys.Where(k => !keys.Contains(k)).ToList())
            ModelState.Remove(key);
    }

    private static MentorProfileVm ToMentorVm(MentorProfile? p, bool listing) => p is null
        ? new MentorProfileVm { IsNew = true, ContinueToListing = listing }
        : new MentorProfileVm
        {
            IsNew = p.PublishedAt is null,
            ContinueToListing = listing,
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
}
