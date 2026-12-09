using System.Text.Json;
using Asisteer.Data;
using Asisteer.Models;
using Asisteer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

[Authorize(Roles = nameof(UserRole.Mentor))]
public class MentorListingsController(AppDbContext db, ListingService listings, MatchService matches, ApplicationService applications, GeminiClient gemini, LlmThrottle throttle)
    : AppController
{
    // ---- Panel: ilanın başvuruları ----

    [HttpGet("/akademisyen/ilanlar/{id:guid}")]
    public async Task<IActionResult> Manage(Guid id)
    {
        var listing = await db.Listings.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id && l.MentorId == CurrentUserId);
        if (listing is null) return NotFound();
        if (listing.Status == ListingStatus.Draft) return RedirectToAction(nameof(Wizard), new { id, step = listing.WizardStep });

        var apps = await db.Applications.AsNoTracking()
            .Where(a => a.ListingId == id)
            .Include(a => a.Student).ThenInclude(u => u.StudentProfile)
            .Include(a => a.Project)
            .OrderBy(a => a.Status == ApplicationStatus.Pending ? 0 : a.Status == ApplicationStatus.Waitlisted ? 1 : a.Status == ApplicationStatus.Accepted ? 2 : 3)
            .ThenBy(a => a.CreatedAt).ToListAsync();
        var deptNames = Catalog.Departments.Where(d => listing.DepartmentIds.Contains(d.Id)).Select(d => d.Name).ToList();
        return View(new ManageListingVm { Listing = listing, Applications = apps, DepartmentNames = deptNames });
    }

    [HttpGet("/akademisyen/basvurular/{id:guid}")]
    public async Task<IActionResult> Review(Guid id)
    {
        var app = await db.Applications.AsNoTracking()
            .Include(a => a.Listing).Include(a => a.Project)
            .FirstOrDefaultAsync(a => a.Id == id && a.Listing.MentorId == CurrentUserId);
        if (app is null) return NotFound();

        var student = await db.StudentProfiles.AsNoTracking().Include(s => s.Department)
            .Include(s => s.User).FirstOrDefaultAsync(s => s.UserId == app.StudentId);
        var vm = new ApplicationReviewVm { Application = app, Student = student };
        if (student is not null)
        {
            var ev = MatchService.Evaluate(student, app.Listing);
            vm.Reasons = ev.Reasons;
            vm.Mismatch = ev.BlockReason;
            vm.HasCv = await db.StudentCvs.AsNoTracking().AnyAsync(c => c.UserId == student.UserId);
            vm.StudentLlmConsent = await LlmConsent.HasAsync(db, student.UserId);
            var summary = await db.ListingSummaries.AsNoTracking()
                .Where(s => s.StudentId == student.UserId && s.ListingId == app.ListingId)
                .Select(s => s.MentorText)
                .FirstOrDefaultAsync();
            vm.Summary = string.IsNullOrWhiteSpace(summary) ? null : summary;
        }
        return View(vm);
    }

    [HttpPost("/akademisyen/basvurular/{id:guid}/uyum")]
    public async Task<IActionResult> Fit(Guid id)
    {
        var app = await db.Applications.AsNoTracking()
            .Include(a => a.Listing)
            .FirstOrDefaultAsync(a => a.Id == id && a.Listing.MentorId == CurrentUserId);
        if (app is null) return NotFound();

        var student = await db.StudentProfiles.AsNoTracking().Include(s => s.Department)
            .FirstOrDefaultAsync(s => s.UserId == app.StudentId);
        if (student is null)
        {
            FlashError("Adayın profili yok. Uyum yazısı çıkarılamadı.");
            return RedirectToAction(nameof(Review), new { id });
        }
        if (!gemini.Enabled)
        {
            FlashError("Gemini anahtarı ayarlı değil. Uyum yazısı çıkarılamadı.");
            return RedirectToAction(nameof(Review), new { id });
        }
        // Aday yapay zekâ ile işlemeye onay vermediyse verisi modele gitmez; akademisyenin kararı bundan etkilenmez.
        if (!await LlmConsent.HasAsync(db, student.UserId))
        {
            FlashError("Bu aday verilerinin yapay zekâ ile işlenmesine onay vermedi. Uyum yazısı çıkarılamadı.");
            return RedirectToAction(nameof(Review), new { id });
        }
        if (!throttle.TryAcquire(CurrentUserId, out var wait))
        {
            FlashError(LlmThrottle.Message(wait));
            return RedirectToAction(nameof(Review), new { id });
        }

        var pdf = await db.StudentCvs.AsNoTracking()
            .Where(c => c.UserId == student.UserId)
            .Select(c => c.Content)
            .FirstOrDefaultAsync();
        try
        {
            var result = await gemini.SummarizeListingAsync(
                pdf,
                new StudentBrief(
                    Labels.LevelLabel(student.Stage, student.Status),
                    student.DepartmentLabel,
                    string.Join(", ", student.Skills),
                    student.Goal),
                app.Listing.Title,
                app.Listing.Description,
                string.Join(", ", app.Listing.Skills),
                forMentor: true,
                known: KnownPersonalData.ForStudent(student));
            var text = result.Value;
            FlashNotice(result.Info.Notice());

            var row = await db.ListingSummaries.FirstOrDefaultAsync(s => s.StudentId == student.UserId && s.ListingId == app.ListingId);
            if (row is null)
            {
                db.ListingSummaries.Add(new ListingSummary
                {
                    StudentId = student.UserId,
                    ListingId = app.ListingId,
                    MentorText = text,
                });
            }
            else
            {
                row.MentorText = text;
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
            FlashError("Gemini anahtarı geçersiz. Uyum yazısı çıkarılamadı.");
        }
        catch (GeminiException ex) when (ex.Failure == GeminiFailure.InvalidOutput)
        {
            FlashError("Yapay zekâ çıktısı doğrulamadan geçmedi, gösterilmedi. Tekrar dene.");
        }
        catch (Exception ex) when (ex is GeminiException or JsonException)
        {
            FlashError("Uyum yazısı şu an çıkarılamadı. Biraz sonra tekrar dene.");
        }
        return RedirectToAction(nameof(Review), new { id });
    }

    [HttpPost("/akademisyen/basvurular/{id:guid}/karar")]
    public async Task<IActionResult> Decide(Guid id, string karar)
    {
        var accept = karar == "kabul";
        if (!accept && karar != "red") return BadRequest();
        var listingId = await db.Applications.Where(a => a.Id == id).Select(a => a.ListingId).FirstOrDefaultAsync();
        var result = await applications.DecideAsync(CurrentUserId, id, accept);
        if (result.Ok) Flash(accept ? "Başvuru kabul edildi. Proje açıldı." : "Başvuru reddedildi.");
        else FlashError(result.Error!);
        return listingId == Guid.Empty ? RedirectToAction("Index", "Mentor") : RedirectToAction(nameof(Manage), new { id = listingId });
    }

    [HttpPost("/akademisyen/ilanlar/{id:guid}/kapat")]
    public async Task<IActionResult> Close(Guid id)
    {
        var result = await applications.CloseListingAsync(CurrentUserId, id);
        if (result.Ok) Flash("İlan kapatıldı. Bekleyen başvurular kapatıldı, kabul edilen projeler devam ediyor.");
        else FlashError(result.Error!);
        return RedirectToAction(nameof(Manage), new { id });
    }

    [HttpPost("/akademisyen/ilanlar/{id:guid}/sil")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var l = await db.Listings.FirstOrDefaultAsync(x => x.Id == id && x.MentorId == CurrentUserId);
        if (l is null) return NotFound();
        if (l.Status != ListingStatus.Draft)
        {
            FlashError("Yalnızca taslaklar silinebilir; yayındaki ilanı kapatabilirsin.");
            return RedirectToAction(nameof(Manage), new { id });
        }
        db.Listings.Remove(l);
        await db.SaveChangesAsync();
        Flash("Taslak silindi.");
        return RedirectToAction("Index", "Mentor");
    }

    // ---- Sihirbaz ----

    [HttpGet("/akademisyen/ilan-ver")]
    public Task<IActionResult> Start() => OpenListingAsync();

    [HttpPost("/akademisyen/ilanlar/yeni")]
    public Task<IActionResult> Create() => OpenListingAsync();

    private async Task<IActionResult> OpenListingAsync()
    {
        var profile = await db.MentorProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == CurrentUserId);
        if (profile?.PublishedAt is null) return Redirect("/akademisyen/baslangic?devam=ilan");

        var draft = await db.Listings
            .Where(l => l.MentorId == CurrentUserId && l.Status == ListingStatus.Draft && l.Title == "")
            .OrderByDescending(l => l.UpdatedAt)
            .FirstOrDefaultAsync();
        if (draft is not null)
            return RedirectToAction(nameof(Wizard), new { id = draft.Id, step = Math.Clamp(draft.WizardStep, 1, WizardVm.StepCount) });

        var l = new Listing
        {
            MentorId = CurrentUserId,
            InstitutionType = profile.InstitutionType,
            City = profile.City,
            DurationWeeks = 12,
            HoursPerWeek = 8,
            Capacity = 1,
        };
        l.Slug = $"taslak-{l.Id:N}";
        db.Listings.Add(l);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Wizard), new { id = l.Id, step = 1 });
    }

    [HttpGet("/akademisyen/ilanlar/{id:guid}/adim/{step:int}")]
    public async Task<IActionResult> Wizard(Guid id, int step)
    {
        if (step is < 1 or > WizardVm.StepCount) return RedirectToAction(nameof(Wizard), new { id, step = 1 });
        var l = await db.Listings.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.MentorId == CurrentUserId);
        if (l is null) return NotFound();
        if (l.Status == ListingStatus.Closed)
        {
            FlashError("Kapanan ilan düzenlenemez.");
            return RedirectToAction(nameof(Manage), new { id });
        }
        return View(await BuildVmAsync(l, step));
    }

    [HttpPost("/akademisyen/ilanlar/{id:guid}/adim/{step:int}")]
    public async Task<IActionResult> Wizard(Guid id, int step, WizardVm vm, string? eylem)
    {
        if (step is < 1 or > 5) return BadRequest();
        var l = await db.Listings.FirstOrDefaultAsync(x => x.Id == id && x.MentorId == CurrentUserId);
        if (l is null) return NotFound();
        if (l.Status == ListingStatus.Closed) return RedirectToAction(nameof(Manage), new { id });

        eylem ??= "ileri";

        // Soru ekleme ve silme: kaydetmeden formu yeniden çizer.
        if (step == 5 && (eylem == "soru-ekle" || eylem.StartsWith("soru-sil-")))
        {
            ModelState.Clear();
            vm.Questions ??= [];
            if (eylem == "soru-ekle")
            {
                if (vm.Questions.Count < ListingQuestion.MaxQuestions) vm.Questions.Add(new QuestionInput());
            }
            else if (int.TryParse(eylem["soru-sil-".Length..], out var idx) && idx >= 0 && idx < vm.Questions.Count)
            {
                vm.Questions.RemoveAt(idx);
            }
            await FillViewAsync(vm, l, step);
            return View(vm);
        }

        ApplyStep(l, step, vm);
        var errors = ValidateStep(l, step, vm);
        if (l.Status is ListingStatus.Published or ListingStatus.Full)
        {
            if (l.Capacity < l.AcceptedCount)
                errors.Add($"Kapasite, kabul edilen aday sayısından ({l.AcceptedCount}) az olamaz.");
            // Yayındaki ilan her zaman yayın koşullarını taşımalı.
            errors.AddRange(ListingService.PublishProblems(l).Where(p => !errors.Contains(p)));
        }

        if (errors.Count > 0)
        {
            foreach (var e in errors) ModelState.AddModelError("", e);
            await FillViewAsync(vm, l, step);
            return View(vm);
        }

        l.UpdatedAt = DateTimeOffset.UtcNow;
        if (l.Status == ListingStatus.Draft) l.WizardStep = Math.Max(l.WizardStep, Math.Min(step + 1, WizardVm.StepCount));
        if (l.IsOpenForApplications)
        {
            await listings.SyncCapacityStatusAsync(l);
        }
        await db.SaveChangesAsync();
        if (l.IsOpenForApplications) await matches.RecomputeForListingAsync(l.Id);

        switch (eylem)
        {
            case "kaydet":
                Flash("Kaydedildi.");
                return RedirectToAction(nameof(Wizard), new { id, step });
            case "geri":
                return RedirectToAction(nameof(Wizard), new { id, step = Math.Max(1, step - 1) });
            default:
                return RedirectToAction(nameof(Wizard), new { id, step = Math.Min(WizardVm.StepCount, step + 1) });
        }
    }

    [HttpPost("/akademisyen/ilanlar/{id:guid}/yayinla")]
    public async Task<IActionResult> Publish(Guid id)
    {
        var l = await db.Listings.FirstOrDefaultAsync(x => x.Id == id && x.MentorId == CurrentUserId);
        if (l is null) return NotFound();
        if (l.Status == ListingStatus.Closed) return RedirectToAction(nameof(Manage), new { id });

        var problems = ListingService.PublishProblems(l);
        if (problems.Count > 0)
        {
            FlashError("İlan henüz yayınlanamaz: " + problems[0]);
            return RedirectToAction(nameof(Wizard), new { id, step = 6 });
        }

        var wasDraft = l.Status == ListingStatus.Draft;
        if (wasDraft)
        {
            l.Slug = await listings.UniqueSlugAsync(l.Title);
            l.Status = ListingStatus.Published;
            l.PublishedAt = DateTimeOffset.UtcNow;
        }
        l.UpdatedAt = DateTimeOffset.UtcNow;
        await listings.SyncCapacityStatusAsync(l);
        await db.SaveChangesAsync();
        await matches.RecomputeForListingAsync(l.Id);

        Flash(wasDraft ? "İlanın yayında." : "Değişiklikler kaydedildi.");
        return RedirectToAction(nameof(Manage), new { id });
    }

    private async Task<WizardVm> BuildVmAsync(Listing l, int step)
    {
        var vm = WizardVm.From(l);
        await FillViewAsync(vm, l, step);
        return vm;
    }

    /// <summary>Formdan gelmeyen alanları (durum, önizleme) doldurur.</summary>
    private async Task FillViewAsync(WizardVm vm, Listing l, int step)
    {
        ViewBag.Step = step;
        vm.ListingId = l.Id;
        vm.Status = l.Status;
        vm.AcceptedCount = l.AcceptedCount;
        if (step == 6)
        {
            vm.Preview = l;
            vm.Problems = ListingService.PublishProblems(l);
            vm.Mentor = await db.MentorProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == CurrentUserId);
        }
    }

    private static void ApplyStep(Listing l, int step, WizardVm vm)
    {
        switch (step)
        {
            case 1:
                l.Title = (vm.Title ?? "").Trim();
                l.Description = (vm.Description ?? "").Trim();
                l.Skills = TextUtil.ParseTags(vm.SkillsText);
                l.OutputType = vm.OutputType;
                break;
            case 2:
                l.WorkMode = vm.WorkMode;
                l.City = (vm.City ?? "").Trim();
                l.DurationWeeks = vm.DurationWeeks;
                l.HoursPerWeek = vm.HoursPerWeek;
                l.Capacity = vm.Capacity;
                break;
            case 3:
                var validLevels = Labels.AllLevelKeys.ToHashSet();
                l.CandidateLevels = (vm.Levels ?? []).Where(validLevels.Contains).Distinct().ToList();
                var validDepts = Catalog.Departments.Select(d => d.Id).ToHashSet();
                l.DepartmentIds = (vm.DepartmentIds ?? []).Where(validDepts.Contains).Distinct().ToList();
                break;
            case 4:
                l.Compensation = vm.Compensation;
                l.CompensationNote = l.Compensation == Compensation.Paid && !string.IsNullOrWhiteSpace(vm.CompensationNote)
                    ? vm.CompensationNote.Trim() : null;
                l.InstitutionType = vm.InstitutionType;
                break;
            case 5:
                l.Questions = (vm.Questions ?? []).Select(q => new ListingQuestion
                {
                    Id = q.Id == Guid.Empty ? Guid.NewGuid() : q.Id,
                    Text = (q.Text ?? "").Trim(),
                    Type = q.Type,
                    Required = q.Required,
                    Options = (q.Type is QuestionType.Dropdown or QuestionType.MultipleChoice)
                        ? (q.OptionsText ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            .Distinct().ToList()
                        : [],
                }).ToList();
                break;
        }
    }

    private static List<string> ValidateStep(Listing l, int step, WizardVm vm)
    {
        var e = new List<string>();
        switch (step)
        {
            case 1:
                if (l.Title.Length > 120) e.Add("Başlık en fazla 120 karakter olabilir.");
                if (l.Description.Length > 4000) e.Add("Açıklama en fazla 4000 karakter olabilir.");
                break;
            case 2:
                if (!string.IsNullOrEmpty(l.City) && !Catalog.IsCity(l.City)) e.Add("Listeden bir şehir seç.");
                if (l.DurationWeeks is < 0 or > 104) e.Add("Süreyi 1-104 hafta arasında gir.");
                if (l.HoursPerWeek is < 0 or > 60) e.Add("Haftalık saati 1-60 arasında gir.");
                if (l.Capacity is < 0 or > 100) e.Add("Kapasiteyi 1-100 arasında gir.");
                break;
            case 4:
                if ((vm.CompensationNote ?? "").Length > 300) e.Add("Ücret açıklaması en fazla 300 karakter olabilir.");
                break;
            case 5:
                e.AddRange(ListingService.ValidateQuestions(l.Questions));
                break;
        }
        return e;
    }
}
