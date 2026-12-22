using System.Text.Json;
using Asisteer.Data;
using Asisteer.Models;
using Asisteer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

[Authorize(Roles = nameof(UserRole.Mentor))]
public class MentorListingsController(AppDbContext db, ListingService listings, MatchService matches, ApplicationService applications, GeminiClient gemini, LlmThrottle throttle, CvProtector cvs, NotificationService notes)
    : AppController
{
    // ---- Panel: ilanın başvuruları ----

    [HttpGet("/akademisyen/ilanlar/{id:guid}")]
    public async Task<IActionResult> Manage(Guid id, string? sira)
    {
        var listing = await db.Listings.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id && l.MentorId == CurrentUserId);
        if (listing is null) return NotFound();
        if (listing.Status == ListingStatus.Draft) return RedirectToAction(nameof(Wizard), new { id, step = listing.WizardStep });

        var apps = await db.Applications.AsNoTracking()
            .Where(a => a.ListingId == id)
            .Include(a => a.Student).ThenInclude(u => u.StudentProfile)
            .Include(a => a.Project)
            .ToListAsync();
        // Durum grupları korunur; grup içinde varsayılan sıra eşleştirme puanıdır (yapay zekâ yok).
        var order = ApplicantOrder.Normalize(sira);
        var fits = apps.ToDictionary(a => a.Id, a => a.Student.StudentProfile is { } sp ? ApplicantFit.From(matches.Report(sp, listing)) : ApplicantFit.None);
        apps = ApplicantOrder.Sort(apps, fits, order);
        var deptNames = Catalog.Departments.Where(d => listing.DepartmentIds.Contains(d.Id)).Select(d => d.Name).ToList();
        var me = CurrentUserId;
        var appIds = apps.Select(a => a.Id).ToList();
        var unread = await db.Messages.AsNoTracking()
            .Where(m => appIds.Contains(m.ApplicationId) && m.SenderId != me && m.ReadAt == null)
            .GroupBy(m => m.ApplicationId).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
        var counted = apps.Where(a => a.Status != ApplicationStatus.Withdrawn).ToList();
        var strong = counted.Count(a => a.Student.StudentProfile is not null && fits[a.Id].Band == 0);
        return View(new ManageListingVm
        {
            Listing = listing,
            Applications = apps,
            DepartmentNames = deptNames,
            StrongFits = strong,
            Tip = ListingService.InterestTip(listing.ViewCount, counted.Count, listing.Skills.Count),
            Enquiries = await db.ListingEnquiries.AsNoTracking().Where(e => e.ListingId == id).OrderBy(e => e.Answer != null).ThenByDescending(e => e.CreatedAt).ToListAsync(),
            UnreadMessages = unread,
            Fits = fits,
            Order = order,
        });
    }

    /// <summary>Ön başvuru sorusunu cevaplar; istenirse ilan sayfasında herkese açık S.S.S. olur.</summary>
    [HttpPost("/akademisyen/sorular/{id:guid}/cevapla")]
    public async Task<IActionResult> Answer(Guid id, string? cevap, bool herkeseAcik)
    {
        var e = await db.ListingEnquiries.Include(x => x.Listing).FirstOrDefaultAsync(x => x.Id == id && x.Listing.MentorId == CurrentUserId);
        if (e is null) return NotFound();
        if (EnquiryRules.AnswerError(cevap) is string error)
        {
            FlashError(error);
            return Redirect($"/akademisyen/ilanlar/{e.ListingId}#sorular");
        }
        var first = e.Answer is null;
        e.Answer = cevap!.Trim();
        e.IsPublic = herkeseAcik;
        e.AnsweredAt = DateTimeOffset.UtcNow;
        if (first)
            await notes.AddAsync(e.AskerId, NotificationKind.EnquiryAnswered,
                $"“{e.Listing.Title}” ilanına sorduğun soru cevaplandı.", $"/ilan/{e.Listing.Slug}#sorular",
                "Sorun cevaplandı: " + e.Listing.Title);
        await db.SaveChangesAsync();
        Flash(herkeseAcik ? "Cevap kaydedildi ve ilan sayfasında herkese açık gösteriliyor." : "Cevap kaydedildi; yalnızca soran öğrenci görür.");
        return Redirect($"/akademisyen/ilanlar/{e.ListingId}#sorular");
    }

    /// <summary>Adayları yan yana: düzey, bölüm, beceri örtüşmesi, haftalık saat ve soru cevapları.</summary>
    [HttpGet("/akademisyen/ilanlar/{id:guid}/karsilastir")]
    public async Task<IActionResult> Compare(Guid id, string? sira)
    {
        var listing = await db.Listings.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id && l.MentorId == CurrentUserId);
        if (listing is null) return NotFound();
        var apps = await db.Applications.AsNoTracking()
            .Where(a => a.ListingId == id && a.Status != ApplicationStatus.Withdrawn)
            .Include(a => a.Student).ThenInclude(u => u.StudentProfile).ThenInclude(p => p!.Department)
            .ToListAsync();
        var order = ApplicantOrder.Normalize(sira);
        var fits = apps.ToDictionary(a => a.Id, a => a.Student.StudentProfile is { } sp ? ApplicantFit.From(matches.Report(sp, listing)) : ApplicantFit.None);
        return View(new CompareVm { Listing = listing, Applications = ApplicantOrder.Sort(apps, fits, order), Fits = fits, Order = order });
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
        var vm = new ApplicationReviewVm { Application = app, Student = student, Blind = BlindReview.Hidden(app.Listing.BlindReview, app) };
        if (student is not null)
        {
            var report = matches.Report(student, app.Listing);
            vm.Report = report;
            vm.Reasons = report.Strengths.ToList();
            vm.Mismatch = report.BlockReason;
            vm.HasCv = StudentDataAccess.IsCvOpen(app.Status)
                && await db.StudentCvs.AsNoTracking().AnyAsync(c => c.UserId == student.UserId);
            vm.StudentLlmConsent = await LlmConsent.HasAsync(db, student.UserId);
            var summary = await db.ListingSummaries.AsNoTracking()
                .FirstOrDefaultAsync(s => s.StudentId == student.UserId && s.ListingId == app.ListingId);
            vm.Summary = string.IsNullOrWhiteSpace(summary?.MentorText) ? null : summary.MentorText;
            vm.SummaryOutdated = summary?.IsMentorTextOutdated(student.UpdatedAt) ?? false;
        }
        return View(vm);
    }

    /// <summary>İsimsiz incelemede adayın kimliğini açar; an kaydedilir, geri kapatılamaz.</summary>
    [HttpPost("/akademisyen/basvurular/{id:guid}/adayi-goster")]
    public async Task<IActionResult> Reveal(Guid id)
    {
        var app = await db.Applications.FirstOrDefaultAsync(a => a.Id == id && a.Listing.MentorId == CurrentUserId);
        if (app is null) return NotFound();
        app.RevealedAt ??= DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Review), new { id });
    }

    /// <summary>Motorun gereksinim tablosu, Gemini'ye verilecek düz metin olarak (puan yok; akademisyenin gördüğü işaretler).</summary>
    internal static string MatchReportText(FitReport rep)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"genel: {rep.BandLabel}");
        if (rep.BlockReason is not null) sb.AppendLine($"koşul: {FitWording.ThirdPerson(rep.BlockReason)}");
        foreach (var r in rep.Requirements)
        {
            var mark = r.Mark switch { FitKind.Yes => "var", FitKind.Partial => "kısmen", _ => "yok" };
            sb.AppendLine($"- {r.Skill} ({r.ImportanceLabel}): {mark}; {FitWording.ThirdPerson(r.Evidence)}");
        }
        return sb.ToString().TrimEnd();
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

        // Kapanmış veya reddedilmiş başvuruda CV modele de gönderilmez; uyum yalnızca profilden yazılır.
        var pdf = !StudentDataAccess.IsCvOpen(app.Status) ? null : cvs.Unprotect(await db.StudentCvs.AsNoTracking()
            .Where(c => c.UserId == student.UserId)
            .Select(c => c.Content)
            .FirstOrDefaultAsync());
        try
        {
            var result = await gemini.SummarizeListingAsync(
                pdf,
                StudentBrief.From(student),
                app.Listing.Title,
                app.Listing.Description,
                string.Join(", ", app.Listing.Skills.Select(SkillOntology.DisplayName)),
                forMentor: true,
                known: KnownPersonalData.ForStudent(student),
                matchReport: MatchReportText(matches.Report(student, app.Listing)));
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
                    MentorTextAt = DateTimeOffset.UtcNow,
                });
            }
            else
            {
                row.MentorText = text;
                row.MentorTextAt = DateTimeOffset.UtcNow;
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
    public async Task<IActionResult> Decide(Guid id, string karar, string? gerekce)
    {
        var accept = karar == "kabul";
        if (!accept && karar != "red") return BadRequest();
        var listingId = await db.Applications.Where(a => a.Id == id).Select(a => a.ListingId).FirstOrDefaultAsync();
        var result = await applications.DecideAsync(CurrentUserId, id, accept, accept ? null : gerekce);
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
        // Sahte ilan öğrencinin CV'sini ve iletişim bilgisini toplar; yeni ilanı yalnızca doğrulanmış akademisyen açar.
        // Taslak yazmak serbest; yayındaki eski ilanlar etkilenmez.
        if (wasDraft && !await MentorVerifiedAsync())
        {
            FlashError("İlanı yayınlamak için önce hesabını doğrula: kurum e-postanla ya da belgeyle. Taslağın saklandı.");
            return RedirectToAction(nameof(Wizard), new { id, step = 6 });
        }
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

    // ---- Belgeden doldurma ----

    /// <summary>
    /// Akademisyenin yüklediği proje belgesinden (PDF veya Word) taslak ilanın alanlarını doldurur. Yalnızca taslakta
    /// çalışır: yayındaki ilan, kontrol edilmeden değişmesin. Belgede bulunmayan alanlara dokunulmaz; ilan
    /// akademisyen yayınlayana kadar taslak kalır. Onay yoksa ya da model kapalıysa yalnızca belgenin metni,
    /// ilk satırı ve içinde geçen beceriler kullanılır.
    /// </summary>
    [HttpPost("/akademisyen/ilanlar/{id:guid}/belge"), RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> ReadDocument(Guid id, IFormFile? belge, string? llmonay)
    {
        var l = await db.Listings.FirstOrDefaultAsync(x => x.Id == id && x.MentorId == CurrentUserId);
        if (l is null) return NotFound();
        IActionResult Back() => RedirectToAction(nameof(Wizard), new { id, step = 1 });
        if (l.Status != ListingStatus.Draft)
        {
            FlashError("Belgeden doldurma yalnızca taslak ilanlarda kullanılabilir.");
            return Back();
        }
        if (belge is null || belge.Length == 0)
        {
            FlashError("Bir PDF veya Word (.docx) belgesi seç.");
            return Back();
        }

        byte[] bytes;
        await using (var buffer = new MemoryStream())
        {
            await belge.CopyToAsync(buffer);
            bytes = buffer.ToArray();
        }
        if (!CvFile.TryRead(belge.FileName, bytes, out var pdf, out var text, out var error))
        {
            FlashError(error.Replace("CV", "Belge"));
            return Back();
        }
        string? documentText = text;
        if (string.IsNullOrWhiteSpace(documentText) && pdf is { Length: > 0 })
        {
            var extracted = PdfText.TryExtract(pdf);
            if (!extracted.Success)
            {
                FlashError(CvFile.UnreadablePdfMessage("Belge"));
                return Back();
            }
            documentText = extracted.Text;
        }

        var canAskModel = gemini.Enabled && await LlmConsent.EnsureAsync(db, CurrentUserId, llmonay);
        if (!canAskModel)
        {
            var local = LocalListingSuggestion(documentText);
            if (local.FilledCount == 0)
            {
                FlashError(gemini.Enabled
                    ? "Belgeyi yapay zekâ ile okutmak için onay kutusunu işaretle. İstersen alanları kendin doldurabilirsin."
                    : "Belgeden okunabilir metin çıkmadı ve Gemini anahtarı ayarlı değil. Alanları kendin doldur.");
                return Back();
            }
            var localCount = ApplySuggestion(l, local);
            await db.SaveChangesAsync();
            Flash($"Yapay zekâ kullanılmadı; belge bu sunucuda okundu ve {localCount} alan dolduruldu. Açıklama belgenin metnidir, düzenlemen gerekebilir. Her adımı kontrol et; ilan sen yayınlayana kadar taslak kalır.");
            return Back();
        }

        if (!throttle.TryAcquire(CurrentUserId, out var wait))
        {
            FlashError(LlmThrottle.Message(wait));
            return Back();
        }

        try
        {
            var mentor = await db.MentorProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == CurrentUserId);
            var account = await db.Users.AsNoTracking().Where(u => u.Id == CurrentUserId).Select(u => u.Email).FirstOrDefaultAsync();
            var result = await gemini.ReadListingDocumentAsync(pdf, text, KnownPersonalData.ForMentor(mentor, account), HttpContext.RequestAborted);
            if (result.Value.FilledCount == 0)
            {
                FlashError("Belgeden ilan bilgisi çıkmadı. Alanları kendin doldur.");
                return Back();
            }
            var count = ApplySuggestion(l, result.Value);
            await db.SaveChangesAsync();
            FlashNotice(result.Info.Notice());
            Flash($"Yapay zekâ kullanıldı. Belgeden {count} alan dolduruldu. Her adımı kontrol et; ilan sen yayınlayana kadar taslak kalır.");
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            return new EmptyResult();
        }
        catch (GeminiException ex) when (ex.Failure == GeminiFailure.RateLimit)
        {
            FlashError("Ücretsiz kota doldu. Yarın tekrar dene ya da alanları kendin doldur.");
        }
        catch (GeminiException ex) when (ex.Failure == GeminiFailure.BadKey)
        {
            FlashError("Gemini anahtarı geçersiz. Alanları kendin doldur.");
        }
        catch (GeminiException ex) when (ex.Failure == GeminiFailure.InvalidOutput)
        {
            FlashError("Yapay zekâ çıktısı doğrulamadan geçmedi, kullanılmadı. Tekrar dene ya da alanları kendin doldur.");
        }
        catch (GeminiException ex) when (ex.Failure == GeminiFailure.UnreadablePdf)
        {
            FlashError(CvFile.UnreadablePdfMessage("Belge"));
        }
        catch (Exception ex) when (ex is GeminiException or JsonException)
        {
            FlashError("Belge şu an okunamadı. Biraz sonra tekrar dene.");
        }
        return Back();
    }

    /// <summary>Öneriyi taslağa yazar; boş gelen alanlara dokunmaz. Değişen alan sayısını döner.</summary>
    internal static int ApplySuggestion(Listing l, ListingSuggestion s)
    {
        var n = 0;
        if (s.Title.Length > 0) { l.Title = s.Title.Length <= 120 ? s.Title : s.Title[..120].Trim(); n++; }
        if (s.Description.Length > 0) { l.Description = s.Description.Length <= 4000 ? s.Description : s.Description[..4000]; n++; }
        var skills = TextUtil.ParseTags(string.Join(", ", s.Skills));
        if (skills.Count > 0) { l.Requirements = skills.Select(x => new ListingRequirement { Skill = x }).ToList(); n++; }
        if (s.OutputType is OutputType output) { l.OutputType = output; n++; }
        if (s.WorkMode is WorkMode mode) { l.WorkMode = mode; n++; }
        if (Catalog.IsCity(s.City)) { l.Locations = [new ListingLocation { City = s.City }]; n++; }
        if (s.DurationWeeks is >= 1 and <= 104) { l.DurationWeeks = s.DurationWeeks; n++; }
        if (s.HoursPerWeek is >= 1 and <= 60) { l.HoursPerWeek = s.HoursPerWeek; n++; }
        if (s.Capacity is >= 1 and <= 100) { l.Capacity = Math.Max(s.Capacity, l.AcceptedCount); n++; }
        var validLevels = Labels.AllLevelKeys.ToHashSet();
        var levels = s.Levels.Where(validLevels.Contains).Distinct().ToList();
        if (levels.Count > 0) { l.CandidateLevels = levels; n++; }
        var validDepts = Catalog.Departments.Select(d => d.Id).ToHashSet();
        var depts = s.DepartmentIds.Where(validDepts.Contains).Distinct().ToList();
        if (depts.Count > 0) { l.DepartmentIds = depts; n++; }
        if (s.Compensation is Compensation comp)
        {
            l.Compensation = comp;
            l.CompensationNote = comp == Compensation.Paid && s.CompensationNote.Length > 0
                ? (s.CompensationNote.Length <= 300 ? s.CompensationNote : s.CompensationNote[..300])
                : null;
            n++;
        }
        if (n > 0) l.UpdatedAt = DateTimeOffset.UtcNow;
        return n;
    }

    /// <summary>Model kullanılmadığında belge yerelde okunur; ayrıntı <see cref="ListingDocExtractor"/>'dadır.</summary>
    internal static ListingSuggestion LocalListingSuggestion(string? text) => ListingDocExtractor.Extract(text);

    private async Task<WizardVm> BuildVmAsync(Listing l, int step)
    {
        var vm = WizardVm.From(l);
        await FillViewAsync(vm, l, step);
        return vm;
    }

    /// <summary>Formdan gelmeyen alanları (durum, önizleme) doldurur.</summary>
    private Task<bool> MentorVerifiedAsync() => db.Users.AsNoTracking()
        .AnyAsync(u => u.Id == CurrentUserId && ((u.EmailVerifiedAt != null && u.VerifiedEmail != null) || u.DocumentVerifiedAt != null));

    private async Task FillViewAsync(WizardVm vm, Listing l, int step)
    {
        ViewBag.Step = step;
        vm.ListingId = l.Id;
        vm.Status = l.Status;
        vm.AcceptedCount = l.AcceptedCount;
        if (step == 1 && l.Status == ListingStatus.Draft)
        {
            ViewData["LlmConsent"] = await LlmConsent.HasAsync(db, CurrentUserId);
            ViewData["LlmEnabled"] = gemini.Enabled;
        }
        if (step == 6)
        {
            vm.Preview = l;
            vm.Problems = ListingService.PublishProblems(l);
            vm.Mentor = await db.MentorProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == CurrentUserId);
            vm.NeedsVerification = l.Status == ListingStatus.Draft && !await MentorVerifiedAsync();
        }
    }

    private static void ApplyStep(Listing l, int step, WizardVm vm)
    {
        switch (step)
        {
            case 1:
                l.Title = (vm.Title ?? "").Trim();
                l.Description = (vm.Description ?? "").Trim();
                var required = TextUtil.ParseTags(vm.SkillsText);
                var preferred = TextUtil.ParseTags(vm.PreferredSkillsText)
                    .Where(p => !required.Any(r => SkillMatch.Matches(r, p))).ToList();
                l.Requirements = required.Select(x => new ListingRequirement { Skill = x, Importance = Importance.Required })
                    .Concat(preferred.Select(x => new ListingRequirement { Skill = x, Importance = Importance.Preferred }))
                    .Take(20).ToList();
                l.OutputType = vm.OutputType;
                break;
            case 2:
                l.WorkMode = vm.WorkMode;
                // Uzaktan ilanda konum tutulmaz; diğerlerinde seçilen şehirler (aynı şehir bir kez), ilçe isteğe bağlı.
                l.Locations = vm.WorkMode == WorkMode.Remote ? [] : (vm.Locations ?? [])
                    .Where(x => !string.IsNullOrWhiteSpace(x.City))
                    .Select(x => new ListingLocation
                    {
                        City = x.City!.Trim(),
                        District = string.IsNullOrWhiteSpace(x.District) ? null : x.District.Trim()[..Math.Min(40, x.District.Trim().Length)],
                    })
                    .DistinctBy(x => (x.City, x.District))
                    .Take(ListingLocation.MaxLocations).ToList();
                l.DurationWeeks = vm.DurationWeeks;
                l.HoursPerWeek = vm.HoursPerWeek;
                l.Capacity = vm.Capacity;
                l.ApplyBy = vm.ApplyBy;
                l.StartsAround = vm.StartsAround;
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
                l.AllowEnquiries = vm.AllowEnquiries;
                l.BlindReview = vm.BlindReview;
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
                if (l.Locations.Any(x => !Catalog.IsCity(x.City))) e.Add("Listeden bir şehir seç.");
                if (l.DurationWeeks is < 0 or > 104) e.Add("Süreyi 1-104 hafta arasında gir.");
                if (l.HoursPerWeek is < 0 or > 60) e.Add("Haftalık saati 1-60 arasında gir.");
                if (l.Capacity is < 0 or > 100) e.Add("Kapasiteyi 1-100 arasında gir.");
                if (ListingService.DateProblem(l.ApplyBy, l.StartsAround, Clock.Today(), l.Status == ListingStatus.Draft) is string dateError) e.Add(dateError);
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
