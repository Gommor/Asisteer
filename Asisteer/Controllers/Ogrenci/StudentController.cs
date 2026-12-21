using System.Text.Json;
using Asisteer.Data;
using Asisteer.Models;
using Asisteer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

[Authorize(Roles = nameof(UserRole.Student))]
public class StudentController(AppDbContext db, MatchService matchService, MatchQueue matchQueue, ApplicationService applications, GeminiClient gemini, LlmThrottle throttle, CvProtector cvs) : AppController
{
    [HttpGet("/ogrenci")]
    public async Task<IActionResult> Index(int sayfa = 1)
    {
        var uid = CurrentUserId;
        var profile = await db.StudentProfiles.AsNoTracking().Include(p => p.Department).FirstOrDefaultAsync(p => p.UserId == uid);
        if (profile?.PublishedAt is null) return Redirect("/ogrenci/baslangic");
        if (await RefreshStudyLevelAsync(profile)) profile.Status = StudyStatus.Graduate;

        var matchRows = await db.MatchResults.AsNoTracking()
            .Where(m => m.StudentId == uid && m.Listing.Status == ListingStatus.Published
                && !db.Applications.Any(a => a.ListingId == m.ListingId && a.StudentId == uid && a.Status != ApplicationStatus.Withdrawn))
            .Include(m => m.Listing).ThenInclude(l => l.Mentor).ThenInclude(u => u.MentorProfile)
            .ToListAsync();

        // Önerilenler: yalnızca başvurulabilir ve en az "Kısmen uyumlu" ilanlar (35 altı öneride yok, kullanıcı kararı 17.12),
        // puana göre (puan, etiket ve gerekçe aynı rapordan).
        // "Bana uygun değil" denenler öneriden çıkar (tüm ilanlar sayfasında görünmeye devam eder).
        var feedback = await matchService.FeedbackAsync(uid);
        var hidden = matchRows.Count(m => feedback.GetValueOrDefault(m.ListingId) == MatchEventKind.Disliked);
        var ordered = matchRows
            .Where(m => feedback.GetValueOrDefault(m.ListingId) != MatchEventKind.Disliked)
            .Select(m => (Row: m, Report: m.Report))
            .Where(x => x.Report is { Eligible: true } && x.Report.Band != FitScale.None)
            .OrderByDescending(x => x.Row.Score)
            .ThenByDescending(x => x.Row.Listing.PublishedAt)
            .Select(x => new MatchCardVm { Listing = x.Row.Listing, Report = x.Report!, Fit = x.Report!.Band })
            .ToList();
        const int pageSize = 4;
        var pages = Math.Max(1, (int)Math.Ceiling(ordered.Count / (double)pageSize));
        sayfa = Math.Clamp(sayfa, 1, pages);
        var matches = ordered.Skip((sayfa - 1) * pageSize).Take(pageSize).ToList();
        if (matches.Count > 0)
            await matchService.LogShownAsync(uid, matches.Select(m => m.Listing.Id).ToList(), (sayfa - 1) * pageSize + 1);

        var apps = await db.Applications.AsNoTracking()
            .Where(a => a.StudentId == uid && a.Status != ApplicationStatus.Withdrawn)
            .Include(a => a.Listing).OrderByDescending(a => a.CreatedAt).Take(5).ToListAsync();

        var projects = await db.Projects.AsNoTracking()
            .Where(p => p.Application.StudentId == uid && p.Status == ProjectStatus.Active)
            .Include(p => p.Application).ThenInclude(a => a.Listing).ToListAsync();

        var account = await db.Users.AsNoTracking().Where(u => u.Id == uid)
            .Select(u => new { u.AccountEmailConfirmedAt, Verified = (u.EmailVerifiedAt != null && u.VerifiedEmail != null) || u.DocumentVerifiedAt != null }).FirstAsync();
        var hasCv = await db.StudentCvs.AsNoTracking().AnyAsync(c => c.UserId == uid);
        var since = DateTimeOffset.UtcNow.AddDays(-30);
        var invitations = await db.Invitations.AsNoTracking()
            .Where(i => i.StudentId == uid && i.CreatedAt >= since && (i.Listing.Status == ListingStatus.Published || i.Listing.Status == ListingStatus.Full))
            .Include(i => i.Listing).OrderByDescending(i => i.CreatedAt).Take(5).ToListAsync();
        var mentorIds = invitations.Select(i => i.MentorId).Distinct().ToList();
        var mentorNames = await db.MentorProfiles.AsNoTracking().Where(m => mentorIds.Contains(m.UserId))
            .ToDictionaryAsync(m => m.UserId, m => $"{m.Title} {m.FullName}".Trim());

        return View(new StudentDashboardVm
        {
            Computing = matchQueue.IsPending(uid),
            Strength = ProfileStrength.ForStudent(profile, hasCv, account.AccountEmailConfirmedAt is not null, account.Verified),
            Invitations = invitations,
            InvitationMentors = mentorNames,
            Profile = profile,
            Matches = matches,
            Page = sayfa,
            TotalPages = pages,
            TotalCount = ordered.Count,
            HasSkills = profile.Skills.Count > 0,
            Gaps = SkillGaps.From(ordered.Select(m => m.Report).ToList()),
            Feedback = feedback,
            HiddenCount = hidden,
            Applications = apps,
            Projects = projects,
        });
    }

    /// <summary>
    /// Eğitim bitiş yılı geçince öğrenci kendiliğinden mezun olur: kayıtlı durum yıllara göre güncellenir.
    /// Yalnızca öğrenciden mezuna geçiş yapılır; mezun elle öğrenci yapılmaz.
    /// </summary>
    private async Task<bool> RefreshStudyLevelAsync(StudentProfile profile)
    {
        if (profile.Status != StudyStatus.Student) return false;
        if (StudyLevel.FromEducation(profile.Education, DateTimeOffset.UtcNow) is not { Status: StudyStatus.Graduate } level) return false;
        var tracked = await db.StudentProfiles.FirstAsync(x => x.UserId == profile.UserId);
        tracked.Stage = level.Stage;
        tracked.Status = StudyStatus.Graduate;
        tracked.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        profile.Stage = level.Stage;
        await matchService.RecomputeForStudentAsync(profile.UserId);
        return true;
    }

    [HttpGet("/ogrenci/profil")]
    public async Task<IActionResult> Profile()
    {
        var p = await db.StudentProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == CurrentUserId);
        if (p?.PublishedAt is null) return Redirect("/ogrenci/baslangic");
        var target = $"/ogrenciler/{CurrentUserId}";
        if (Request.Query.ContainsKey("dogrula")) target += "?dogrula=1";
        return Redirect(target);
    }

    [HttpGet("/ogrenci/profil/duzenle")]
    public async Task<IActionResult> Edit()
    {
        var p = await db.StudentProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == CurrentUserId);
        if (p?.PublishedAt is null) return Redirect("/ogrenci/baslangic");
        await SetCvViewAsync();
        return View("Profile", await WithAccountEmailAsync(ToVm(p)));
    }

    /// <summary>İletişim e-postası boşsa kayıtta yazılan hesap e-postası önerilir; kaydedince profile geçer.</summary>
    private async Task<StudentProfileVm> WithAccountEmailAsync(StudentProfileVm vm)
    {
        if (string.IsNullOrWhiteSpace(vm.ContactEmail))
        {
            var uid = CurrentUserId;
            vm.ContactEmail = await db.Users.AsNoTracking().Where(u => u.Id == uid).Select(u => u.Email).FirstOrDefaultAsync();
        }
        return vm;
    }

    [HttpPost("/ogrenci/profil/cv"), RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> ReadCv(IFormFile? cv, string? llmonay, string? sihirbaz, string? onay)
    {
        var wizard = sihirbaz == "1";
        var existing = await db.StudentProfiles.AsNoTracking().Include(x => x.Department).FirstOrDefaultAsync(x => x.UserId == CurrentUserId);
        var vm = ToVm(existing);
        await SetCvViewAsync();
        if (cv is null || cv.Length == 0)
        {
            ViewData["CvError"] = "Bir CV dosyası seç.";
            return CvPage(vm, wizard);
        }

        byte[] bytes;
        await using (var buffer = new MemoryStream())
        {
            await cv.CopyToAsync(buffer);
            bytes = buffer.ToArray();
        }
        if (!CvFile.TryRead(cv.FileName, bytes, out var pdf, out var text, out var docxLinks, out var error))
        {
            ViewData["CvError"] = error;
            return CvPage(vm, wizard);
        }

        string? documentText = text;
        IReadOnlyList<string> documentLinks = docxLinks;
        if (string.IsNullOrWhiteSpace(documentText) && pdf is { Length: > 0 })
        {
            var extracted = PdfText.TryExtract(pdf);
            documentLinks = extracted.Links;
            if (!extracted.Success)
            {
                // Metni okunamayan PDF maskelenemez: ne yapay zekâya gider ne profile eklenir.
                ViewData["CvError"] = CvFile.UnreadablePdfMessage("CV");
                return CvPage(vm, wizard);
            }
            documentText = extracted.Text;
        }

        if (wizard && onay == "evet" && pdf is { Length: > 0 })
        {
            await StoreStudentCvAsync(cv.FileName, pdf);
            TempData["CvStored"] = "1";
        }
        else if (wizard && onay == "evet")
        {
            TempData["CvStored"] = "word";
        }

        var canAskModel = gemini.Enabled && await LlmConsent.EnsureAsync(db, CurrentUserId, llmonay);
        if (!canAskModel)
        {
            var local = CvExtractor.Extract(documentText, documentLinks, existing?.University, existing?.DepartmentLabel, existing?.Skills);
            if (wizard) return await WizardAfterLocal(vm, local);
            return CvReadLocal(vm, local, gemini.Enabled
                ? "Bu CV'yi okutmak için verilerinin yapay zekâ ile işlenmesine onay ver. İstersen alanları kendin doldurabilirsin."
                : "CV'den okunabilir bilgi çıkmadı ve Gemini anahtarı ayarlı değil. Alanları kendin doldur.");
        }

        ViewData["LlmConsent"] = true;
        if (!throttle.TryAcquire(CurrentUserId, out var wait))
            return CvModelMissed(vm, LlmThrottle.Message(wait), wizard);

        // 12 saniye yalnızca bağlantı kurulumu içindir (HttpClient). CV yollandıktan sonra yanıtın bitmesi beklenir.
        try
        {
            var result = await gemini.ReadCvAsync(
                pdf, text, existing is null ? null : KnownPersonalData.ForStudent(existing), HttpContext.RequestAborted, documentLinks);
            var suggestion = result.Value;
            if (!ModelFilledProfile(suggestion))
                return CvModelMissed(vm, "CV'den profil bilgisi çıkmadı. Alanları kendin doldur.", wizard);

            FlashNotice(result.Info.Notice());
            ApplyModelToVm(vm, suggestion);
            // Model eğitim ya da deneyim döndürmediyse (ya da doğrulamadan geçmediyse) yerel okuyucunun bulduğu kullanılır.
            if (suggestion.Education.Count == 0 || suggestion.Experience.Count == 0)
            {
                var local = CvExtractor.Extract(documentText, documentLinks);
                if (suggestion.Experience.Count == 0 && local.Experience.Count > 0)
                    vm.Experiences = local.Experience.Ordered().Select(ExperienceRowVm.From).ToList();
                if (suggestion.Education.Count == 0 && local.Education.Count > 0)
                {
                    vm.Educations = local.Education.Ordered().Select(EducationRowVm.From).ToList();
                    ApplyStudyLevel(vm);
                }
            }
            if (wizard) return await WizardAfterModel(vm);
            ViewData["CvFilled"] = true;
            ViewData["CvAi"] = true;
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            return new EmptyResult();
        }
        catch (GeminiException ex) when (ex.Failure == GeminiFailure.RateLimit)
        {
            return CvModelMissed(vm, "Ücretsiz kota doldu. Yarın tekrar dene ya da alanları kendin doldur.", wizard);
        }
        catch (GeminiException ex) when (ex.Failure == GeminiFailure.BadKey)
        {
            return CvModelMissed(vm, "Gemini anahtarı geçersiz. Alanları kendin doldur.", wizard);
        }
        catch (GeminiException ex) when (ex.Failure == GeminiFailure.InvalidOutput)
        {
            return CvModelMissed(vm, "Yapay zekâ çıktısı doğrulamadan geçmedi, kullanılmadı. Tekrar dene ya da alanları kendin doldur.", wizard);
        }
        catch (GeminiException ex) when (ex.Failure == GeminiFailure.UnreadablePdf)
        {
            return CvModelMissed(vm, CvFile.UnreadablePdfMessage("CV"), wizard);
        }
        catch (Exception ex) when (ex is GeminiException or JsonException)
        {
            return CvModelMissed(vm, "CV şu an okunamadı. Biraz sonra tekrar dene.", wizard);
        }
        return View(nameof(Profile), vm);
    }

    private IActionResult CvPage(StudentProfileVm vm, bool wizard)
    {
        if (!wizard) return View(nameof(Profile), vm);
        if (ViewData["CvError"] is string error) TempData["CvError"] = error;
        return Redirect("/ogrenci/baslangic?adim=2");
    }

    private async Task<IActionResult> WizardAfterModel(StudentProfileVm vm)
    {
        await CopyDraftAsync(vm, 3, onlyFilled: true);
        TempData["CvAi"] = "1";
        return Redirect("/ogrenci/baslangic?adim=3");
    }

    private async Task<IActionResult> WizardAfterLocal(StudentProfileVm vm, CvLocalExtraction local)
    {
        if (!local.HasAnyData)
        {
            TempData["CvError"] = "CV'den okunabilir bilgi çıkmadı. Alanları kendin doldur.";
            return Redirect("/ogrenci/baslangic?adim=2");
        }
        ApplyLocalToVm(vm, local);
        await CopyDraftAsync(vm, 3, onlyFilled: true);
        return Redirect("/ogrenci/baslangic?adim=3");
    }

    private IActionResult CvModelMissed(StudentProfileVm vm, string message, bool wizard = false)
    {
        ViewData["CvError"] = message;
        return CvPage(vm, wizard);
    }

    private IActionResult CvReadLocal(StudentProfileVm vm, CvLocalExtraction local, string emptyMessage)
    {
        if (!local.HasAnyData)
        {
            ViewData["CvError"] = emptyMessage;
            return View(nameof(Profile), vm);
        }
        ApplyLocalToVm(vm, local);
        ViewData["CvFilled"] = true;
        return View(nameof(Profile), vm);
    }

    private static bool ModelFilledProfile(CvSuggestion suggestion) =>
        suggestion.FullName.Length >= 3
        || suggestion.University.Length >= 2
        || suggestion.Department.Length >= 2
        || suggestion.Skills.Count > 0
        || suggestion.Goal.Length >= 20
        || suggestion.Education.Count > 0
        || suggestion.Experience.Count > 0
        || suggestion.Projects.Count > 0 || suggestion.Certifications.Count > 0 || suggestion.Languages.Count > 0;

    /// <summary>
    /// Eğitim kayıtları varsa seviye ve durum yıllardan belirlenir: şu an süren üniversite eğitimi varsa öğrenci,
    /// yoksa mezun. Kayıt yoksa formdaki seçim kalır.
    /// </summary>
    private static void ApplyStudyLevel(StudentProfileVm vm, IEnumerable<EducationEntry> education)
    {
        if (StudyLevel.FromEducation(education, DateTimeOffset.UtcNow) is not { } level) return;
        vm.Stage = level.Stage;
        vm.Status = level.Status;
    }

    private static void ApplyStudyLevel(StudentProfileVm vm) =>
        ApplyStudyLevel(vm, CareerForm.ReadEducation(vm.Educations, new Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary()));

    private static void ApplyModelToVm(StudentProfileVm vm, CvSuggestion suggestion)
    {
        if (suggestion.FullName.Length >= 3) vm.FullName = suggestion.FullName;
        if (suggestion.University.Length >= 2)
            vm.University = Catalog.MatchUniversity(suggestion.University) ?? suggestion.University;
        if (suggestion.Department.Length >= 2)
        {
            var department = Catalog.MatchDepartment(suggestion.Department);
            if (department is not null)
            {
                vm.DepartmentId = department.Id;
                vm.DepartmentCustom = null;
            }
            else
            {
                vm.DepartmentId = null;
                vm.DepartmentCustom = suggestion.Department;
            }
        }
        var tags = TextUtil.ParseTags(string.Join(", ", suggestion.Skills));
        if (tags.Count > 0) vm.SkillsText = TextUtil.JoinTags(tags);
        if (suggestion.Goal.Length >= 20) vm.Goal = suggestion.Goal;
        if (Enum.TryParse<Stage>(suggestion.Stage, out var stage)) vm.Stage = stage;
        if (Enum.TryParse<StudyStatus>(suggestion.Status, out var status)) vm.Status = status;
        if (!string.IsNullOrWhiteSpace(suggestion.ContactEmail)) vm.ContactEmail = suggestion.ContactEmail;
        if (!string.IsNullOrWhiteSpace(suggestion.GithubUrl)) vm.GithubUrl = suggestion.GithubUrl;
        if (suggestion.OtherLinks.Count > 0) vm.OtherLinks = string.Join('\n', suggestion.OtherLinks);
        if (suggestion.Education.Count > 0) vm.Educations = suggestion.Education.Ordered().Select(EducationRowVm.From).ToList();
        if (suggestion.Experience.Count > 0) vm.Experiences = suggestion.Experience.Ordered().Select(ExperienceRowVm.From).ToList();
        if (suggestion.Projects.Count > 0) vm.Projects = suggestion.Projects.Select(ProjectRowVm.From).ToList();
        if (suggestion.Certifications.Count > 0) vm.Certifications = suggestion.Certifications.Select(CertificationRowVm.From).ToList();
        if (suggestion.Languages.Count > 0) vm.Languages = suggestion.Languages.Select(LanguageRowVm.From).ToList();
        ApplyStudyLevel(vm);
    }

    private static void ApplyLocalToVm(StudentProfileVm vm, CvLocalExtraction local)
    {
        if (local.FullName.Length >= 3) vm.FullName = local.FullName;
        if (local.University.Length >= 2) vm.University = local.University;
        if (local.DepartmentId is not null)
        {
            vm.DepartmentId = local.DepartmentId;
            vm.DepartmentCustom = null;
        }
        if (local.Skills.Count > 0)
            vm.SkillsText = TextUtil.JoinTags(TextUtil.ParseTags(string.Join(", ", local.Skills)));
        if (local.Goal.Length >= 20)
            vm.Goal = local.Goal.Length <= 2000 ? local.Goal : local.Goal[..2000];
        if (!string.IsNullOrWhiteSpace(local.ContactEmail)) vm.ContactEmail = local.ContactEmail;
        if (!string.IsNullOrWhiteSpace(local.GithubUrl)) vm.GithubUrl = local.GithubUrl;
        if (local.OtherLinks.Count > 0) vm.OtherLinks = string.Join('\n', local.OtherLinks);
        if (!string.IsNullOrWhiteSpace(local.City)) vm.City = local.City;
        if (local.Stage is not null) vm.Stage = local.Stage.Value;
        if (local.Status is not null) vm.Status = local.Status.Value;
        if (local.Education.Count > 0) vm.Educations = local.Education.Ordered().Select(EducationRowVm.From).ToList();
        if (local.Experience.Count > 0) vm.Experiences = local.Experience.Ordered().Select(ExperienceRowVm.From).ToList();
        if (local.Projects.Count > 0) vm.Projects = local.Projects.Select(ProjectRowVm.From).ToList();
        if (local.Certifications.Count > 0) vm.Certifications = local.Certifications.Select(CertificationRowVm.From).ToList();
        if (local.Languages.Count > 0) vm.Languages = local.Languages.Select(LanguageRowVm.From).ToList();
        ApplyStudyLevel(vm);
    }

    [HttpPost("/ogrenci/profil/cv/ekle"), RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> SaveCv(IFormFile? cv, string? onay)
    {
        var existing = await db.StudentProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == CurrentUserId);
        var vm = ToVm(existing);
        await SetCvViewAsync();
        if (onay != "evet")
        {
            ViewData["CvError"] = "CV'yi eklemek için, yalnızca başvurduğun projenin akademisyeninin göreceğini onayla.";
            return View(nameof(Profile), vm);
        }
        if (cv is null || cv.Length == 0)
        {
            ViewData["CvError"] = "Profile eklemek için bir PDF seç.";
            return View(nameof(Profile), vm);
        }

        byte[] bytes;
        await using (var buffer = new MemoryStream())
        {
            await cv.CopyToAsync(buffer);
            bytes = buffer.ToArray();
        }
        if (!CvFile.TryRead(cv.FileName, bytes, out var pdf, out _, out var error) || pdf is null)
        {
            ViewData["CvError"] = string.IsNullOrEmpty(error)
                ? "Profile yalnızca PDF eklenebilir. Word dosyasını Oku ile forma doldurabilirsin."
                : error;
            return View(nameof(Profile), vm);
        }
        if (!CvFile.PdfHasText(pdf))
        {
            ViewData["CvError"] = CvFile.UnreadablePdfMessage("CV").Replace("Dosya yapay zekâya gönderilmedi.", "Dosya profile eklenmedi.");
            return View(nameof(Profile), vm);
        }

        await StoreStudentCvAsync(cv.FileName, pdf);
        Flash("CV profiline eklendi. Yalnızca başvurduğun projenin akademisyeni görebilir.");
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost("/ogrenci/profil/cv/kaldir")]
    public async Task<IActionResult> RemoveCv()
    {
        var row = await db.StudentCvs.FirstOrDefaultAsync(c => c.UserId == CurrentUserId);
        if (row is not null)
        {
            db.StudentCvs.Remove(row);
            await db.SaveChangesAsync();
        }
        Flash("CV profilden kaldırıldı.");
        return RedirectToAction(nameof(Profile));
    }

    private async Task StoreStudentCvAsync(string? fileName, byte[] pdf)
    {
        var name = Path.GetFileName(fileName ?? "");
        if (string.IsNullOrWhiteSpace(name)) name = "cv.pdf";
        if (name.Length > 120) name = name[..120];

        var uid = CurrentUserId;
        var row = await db.StudentCvs.FirstOrDefaultAsync(c => c.UserId == uid);
        if (row is null)
        {
            row = new StudentCv { UserId = uid };
            db.StudentCvs.Add(row);
        }
        row.FileName = name;
        row.Content = cvs.Protect(pdf);
        row.UploadedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
    }

    private async Task SetCvViewAsync()
    {
        var cv = await db.StudentCvs.AsNoTracking()
            .Where(c => c.UserId == CurrentUserId)
            .Select(c => c.FileName)
            .FirstOrDefaultAsync();
        ViewData["HasCv"] = cv is not null;
        ViewData["CvName"] = cv;

        var consentAt = await db.Users.AsNoTracking()
            .Where(u => u.Id == CurrentUserId)
            .Select(u => u.LlmConsentAt)
            .FirstOrDefaultAsync();
        ViewData["LlmConsent"] = consentAt is not null;
        ViewData["LlmConsentAt"] = consentAt;
    }

    [HttpPost("/ogrenci/yapay-zeka/onay")]
    public async Task<IActionResult> GiveLlmConsent(string? llmonay)
    {
        if (llmonay != LlmConsent.FormValue)
        {
            FlashError("Onay vermek için kutuyu işaretle.");
            return RedirectToAction(nameof(Profile));
        }
        await LlmConsent.GrantAsync(db, CurrentUserId);
        Flash("Onayın kaydedildi. İstediğin zaman geri alabilirsin.");
        return RedirectToAction(nameof(Profile));
    }

    /// <summary>Onayı geri alır: modelle üretilmiş özetler silinir, eşleşmeler yalnızca kurala göre yeniden dizilir.</summary>
    [HttpPost("/ogrenci/yapay-zeka/onay-geri-al")]
    public async Task<IActionResult> WithdrawLlmConsent()
    {
        var uid = CurrentUserId;
        await LlmConsent.WithdrawAsync(db, uid);
        var published = await db.StudentProfiles.AsNoTracking().AnyAsync(p => p.UserId == uid && p.PublishedAt != null);
        if (published) await matchService.RecomputeForStudentAsync(uid);
        Flash("Onayın geri alındı. Üretilmiş özetlerin silindi. Eşleşmelerin etkilenmez.");
        return RedirectToAction(nameof(Profile));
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
        var education = CareerForm.ReadEducation(vm.Educations, ModelState);
        var experience = CareerForm.ReadExperience(vm.Experiences, ModelState);
        var projects = CareerForm.ReadProjects(vm.Projects, ModelState);
        var certifications = CareerForm.ReadCertifications(vm.Certifications, ModelState);
        var languages = CareerForm.ReadLanguages(vm.Languages, ModelState);
        ApplyStudyLevel(vm, education);

        if (!ModelState.IsValid)
        {
            await SetCvViewAsync();
            return View(vm);
        }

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
        p.Education = education;
        p.Experience = experience;
        p.Projects = projects;
        p.Certifications = certifications;
        p.Languages = languages;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        p.PublishedAt ??= DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();

        // Hesap arka planda; panel bitene kadar "hesaplanıyor" der (dil modeli sunucuda birkaç saniye ile dakika arası sürebilir).
        await matchService.ClearForStudentAsync(uid);
        matchQueue.Enqueue(uid);
        Flash(isNew || vm.IsNew ? "Profilin yayında." : "Profilin güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Öneriye açık geri bildirim: "uygun", "uygun-degil" ya da "geri-al". İlan detayının altındaki kutudan gelir.</summary>
    [HttpPost("/ogrenci/oneri/{id:guid}/geri-bildirim")]
    public async Task<IActionResult> Feedback(Guid id, string deger)
    {
        var uid = CurrentUserId;
        var kind = deger switch
        {
            "uygun" => MatchEventKind.Liked,
            "uygun-degil" => MatchEventKind.Disliked,
            "geri-al" => MatchEventKind.FeedbackCleared,
            _ => (MatchEventKind?)null,
        };
        if (kind is null) return BadRequest();
        var slug = await db.Listings.Where(l => l.Id == id).Select(l => l.Slug).FirstOrDefaultAsync();
        if (slug is null) return NotFound();
        await matchService.SetFeedbackAsync(uid, id, kind.Value);
        Flash(kind switch
        {
            MatchEventKind.Disliked => "Bu ilan önerilerinden çıkarıldı. Geri bildirimin eşleştirmeyi iyileştirmek için kaydedildi.",
            MatchEventKind.Liked => "Teşekkürler; geri bildirimin kaydedildi.",
            _ => "Geri bildirim geri alındı.",
        });
        return Redirect($"/ilan/{slug}#oneri-geri-bildirim");
    }

    /// <summary>Gizlenen (uygun değil denen) bütün önerileri geri getirir.</summary>
    [HttpPost("/ogrenci/oneri/gizlenenleri-geri-getir")]
    public async Task<IActionResult> RestoreHidden()
    {
        var uid = CurrentUserId;
        foreach (var (listingId, kind) in await matchService.FeedbackAsync(uid))
            if (kind == MatchEventKind.Disliked) await matchService.SetFeedbackAsync(uid, listingId, MatchEventKind.FeedbackCleared);
        Flash("Gizlediğin öneriler geri getirildi.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// "Profilini güçlendir" kartından ya da ilan detayındaki beceri satırından tek beceri ekleme; öğrenci kullandığını onaylar,
    /// uyum yeniden hesaplanır. <paramref name="donus"/> yalnızca site içi adresse oraya döner (ilan sayfası, 2.7.8).
    /// </summary>
    [HttpPost("/ogrenci/beceri-ekle")]
    public async Task<IActionResult> AddSkill(string? beceri, bool kullandim, string? donus = null)
    {
        IActionResult Back() => !string.IsNullOrEmpty(donus) && Url.IsLocalUrl(donus) ? LocalRedirect(donus) : RedirectToAction(nameof(Index));
        var tag = TextUtil.ParseTags(beceri).FirstOrDefault();
        if (tag is null || !kullandim)
        {
            FlashError("Beceriyi eklemek için kullandığını onaylaman gerekiyor.");
            return Back();
        }
        var profile = await db.StudentProfiles.FirstOrDefaultAsync(p => p.UserId == CurrentUserId);
        if (profile?.PublishedAt is null) return Redirect("/ogrenci/baslangic");
        if (profile.Skills.Any(s => SkillMatch.Matches(s, tag)))
        {
            Flash($"{SkillOntology.DisplayName(tag)} zaten profilinde.");
            return Back();
        }
        var updated = TextUtil.ParseTags(string.Join(",", profile.Skills.Append(tag)));
        if (updated.Count == profile.Skills.Count)
        {
            FlashError("Beceri listen dolu. Profilini düzenleyerek yer açabilirsin.");
            return Back();
        }
        profile.Skills = updated;
        profile.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        await matchService.RecomputeForStudentAsync(profile.UserId);
        Flash($"{SkillOntology.DisplayName(tag)} profiline eklendi; uyumun yeniden hesaplandı.");
        return Back();
    }

    private static readonly string[] StudentStepTitles =
        ["Yapay zekâ", "CV", "Eğitim", "Çalışma", "Tanıtım", "İletişim", "Doğrulama", "Önizleme"];

    [HttpGet("/ogrenci/baslangic")]
    public async Task<IActionResult> Start(int adim = 0)
    {
        var p = await db.StudentProfiles.AsNoTracking().Include(x => x.Department).FirstOrDefaultAsync(x => x.UserId == CurrentUserId);
        if (p?.PublishedAt is not null) return Redirect($"/ogrenciler/{CurrentUserId}");
        var consent = await LlmConsent.HasAsync(db, CurrentUserId);
        var saved = Math.Clamp(p?.WizardStep is null or < 1 ? 1 : p.WizardStep, 1, StudentStepTitles.Length);
        var step = adim <= 0 ? saved : Math.Clamp(adim, 1, saved);
        if (!consent && step == 2) step = saved >= 3 ? 3 : 1;
        return await ShowStart(step, await WithAccountEmailAsync(ToVm(p)), saved, consent);
    }

    [HttpPost("/ogrenci/baslangic")]
    public async Task<IActionResult> Start(int adim, string? karar, StudentProfileVm vm)
    {
        var tracked = await db.StudentProfiles.FirstOrDefaultAsync(x => x.UserId == CurrentUserId);
        if (tracked?.PublishedAt is not null) return Redirect($"/ogrenciler/{CurrentUserId}");

        switch (adim)
        {
            case 1:
                tracked = await EnsureStudentDraft(tracked);
                if (karar == "evet")
                {
                    await LlmConsent.GrantAsync(db, CurrentUserId);
                    tracked.WizardStep = Math.Max(tracked.WizardStep, 2);
                    tracked.UpdatedAt = DateTimeOffset.UtcNow;
                    await db.SaveChangesAsync();
                    return Redirect("/ogrenci/baslangic?adim=2");
                }
                tracked.WizardStep = Math.Max(tracked.WizardStep, 3);
                tracked.UpdatedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync();
                return Redirect("/ogrenci/baslangic?adim=3");
            case 2:
                tracked = await EnsureStudentDraft(tracked);
                tracked.WizardStep = Math.Max(tracked.WizardStep, 3);
                tracked.UpdatedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync();
                return Redirect("/ogrenci/baslangic?adim=3");
            case 3:
                KeepOnly(nameof(vm.FullName), nameof(vm.University), nameof(vm.DepartmentId), nameof(vm.DepartmentCustom), nameof(vm.Educations), nameof(vm.Experiences), nameof(vm.Projects), nameof(vm.Certifications), nameof(vm.Languages));
                if (vm.FullName.Trim().Length < 3) ModelState.AddModelError(nameof(vm.FullName), "Adını yaz.");
                if (string.IsNullOrWhiteSpace(vm.University)) ModelState.AddModelError(nameof(vm.University), "Üniversiteni seç ya da Diğer ile yaz.");
                if (vm.DepartmentId is not null && !Catalog.Departments.Any(d => d.Id == vm.DepartmentId))
                    ModelState.AddModelError(nameof(vm.DepartmentId), "Listeden bir bölüm seç.");
                if (vm.DepartmentId is null && string.IsNullOrWhiteSpace(vm.DepartmentCustom))
                    ModelState.AddModelError(nameof(vm.DepartmentId), "Bölümünü listeden seç ya da Diğer ile yaz.");
                var education = CareerForm.ReadEducation(vm.Educations, ModelState);
                var experience = CareerForm.ReadExperience(vm.Experiences, ModelState);
                var projects = CareerForm.ReadProjects(vm.Projects, ModelState);
                var certifications = CareerForm.ReadCertifications(vm.Certifications, ModelState);
                var languages = CareerForm.ReadLanguages(vm.Languages, ModelState);
                ApplyStudyLevel(vm, education);
                if (!ModelState.IsValid) return await ShowStart(3, vm);
                tracked = await EnsureStudentDraft(tracked);
                tracked.FullName = vm.FullName.Trim();
                tracked.University = vm.University.Trim();
                tracked.Stage = vm.Stage;
                tracked.Status = vm.Status;
                if (vm.DepartmentId is not null) { tracked.DepartmentId = vm.DepartmentId; tracked.DepartmentCustom = null; }
                else { tracked.DepartmentId = null; tracked.DepartmentCustom = vm.DepartmentCustom!.Trim(); }
                tracked.Education = education;
                tracked.Experience = experience;
                tracked.Projects = projects;
                tracked.Certifications = certifications;
                tracked.Languages = languages;
                tracked.WizardStep = Math.Max(tracked.WizardStep, 4);
                tracked.UpdatedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync();
                return Redirect("/ogrenci/baslangic?adim=4");
            case 4:
                KeepOnly(nameof(vm.HoursPerWeek), nameof(vm.City), nameof(vm.Remote));
                if (!Catalog.IsCity(vm.City)) ModelState.AddModelError(nameof(vm.City), "Listeden bir şehir seç.");
                if (!vm.Remote && !vm.Hybrid && !vm.OnSite) ModelState.AddModelError(nameof(vm.Remote), "En az bir çalışma şeklini seç.");
                if (!ModelState.IsValid) return await ShowStart(4, vm);
                tracked = await EnsureStudentDraft(tracked);
                tracked.City = vm.City;
                tracked.HoursPerWeek = vm.HoursPerWeek;
                tracked.CanRelocate = vm.CanRelocate;
                tracked.AcceptedModes = (vm.Remote ? WorkModes.Remote : 0) | (vm.Hybrid ? WorkModes.Hybrid : 0) | (vm.OnSite ? WorkModes.OnSite : 0);
                tracked.WizardStep = Math.Max(tracked.WizardStep, 5);
                tracked.UpdatedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync();
                return Redirect("/ogrenci/baslangic?adim=5");
            case 5:
                KeepOnly(nameof(vm.Goal), nameof(vm.SkillsText));
                if (vm.Goal.Trim().Length < 20) ModelState.AddModelError(nameof(vm.Goal), "Bunu 20-2000 karakterle anlat.");
                if (!ModelState.IsValid) return await ShowStart(5, vm);
                tracked = await EnsureStudentDraft(tracked);
                tracked.Goal = vm.Goal.Trim();
                tracked.Skills = TextUtil.ParseTags(vm.SkillsText);
                tracked.WizardStep = Math.Max(tracked.WizardStep, 6);
                tracked.UpdatedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync();
                return Redirect("/ogrenci/baslangic?adim=6");
            case 6:
                KeepOnly(nameof(vm.ContactEmail), nameof(vm.GithubUrl), nameof(vm.OtherLinks));
                string? contact = null;
                if (!string.IsNullOrWhiteSpace(vm.ContactEmail))
                {
                    if (!AuthService.IsValidEmail(vm.ContactEmail)) ModelState.AddModelError(nameof(vm.ContactEmail), "Geçerli bir e-posta adresi gir.");
                    else contact = Asisteer.Data.User.NormalizeEmail(vm.ContactEmail);
                }
                string? github = null;
                if (!string.IsNullOrWhiteSpace(vm.GithubUrl) && !TextUtil.TryHttpsUrl(vm.GithubUrl, out github, githubOnly: true))
                    ModelState.AddModelError(nameof(vm.GithubUrl), "GitHub adresini github.com/kullanici biçiminde yaz.");
                string? other = null;
                if (!string.IsNullOrWhiteSpace(vm.OtherLinks) && !TextUtil.TryLinkList(vm.OtherLinks, out other, out var linkError))
                    ModelState.AddModelError(nameof(vm.OtherLinks), linkError);
                if (!ModelState.IsValid) return await ShowStart(6, vm);
                tracked = await EnsureStudentDraft(tracked);
                tracked.ContactEmail = contact;
                tracked.GithubUrl = github;
                tracked.OtherLinks = other;
                tracked.WizardStep = Math.Max(tracked.WizardStep, 7);
                tracked.UpdatedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync();
                return Redirect("/ogrenci/baslangic?adim=7");
            case 7:
                tracked = await EnsureStudentDraft(tracked);
                tracked.WizardStep = Math.Max(tracked.WizardStep, 8);
                tracked.UpdatedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync();
                return Redirect("/ogrenci/baslangic?adim=8");
            case 8:
                tracked = await EnsureStudentDraft(tracked);
                var ready = ToVm(tracked);
                if (MissingStudentStep(ready) is int back)
                {
                    FlashError("Yayımlamadan önce eksik alanları tamamla.");
                    return Redirect($"/ogrenci/baslangic?adim={back}");
                }
                tracked.PublishedAt ??= DateTimeOffset.UtcNow;
                tracked.WizardStep = 8;
                tracked.UpdatedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync();
                await matchService.ClearForStudentAsync(CurrentUserId);
                matchQueue.Enqueue(CurrentUserId);
                Flash("Profilin yayında.");
                return Redirect("/ogrenci");
            default:
                return Redirect("/ogrenci/baslangic");
        }
    }

    private async Task<IActionResult> ShowStart(int step, StudentProfileVm vm, int? saved = null, bool? consent = null)
    {
        var profile = await db.StudentProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == CurrentUserId);
        consent ??= await LlmConsent.HasAsync(db, CurrentUserId);
        saved ??= Math.Clamp(profile?.WizardStep is null or < 1 ? 1 : profile.WizardStep, 1, StudentStepTitles.Length);
        ViewBag.Step = step;
        ViewBag.Saved = saved;
        ViewBag.Consent = consent;
        ViewBag.Titles = StudentStepTitles;
        ViewBag.VerifiedEmail = await db.Users.AsNoTracking().Where(u => u.Id == CurrentUserId).Select(u => u.VerifiedEmail).FirstOrDefaultAsync();
        await SetCvViewAsync();
        if (TempData["CvError"] is string err) ViewData["CvError"] = err;
        if (TempData["CvAi"] as string == "1") ViewData["CvAi"] = true;
        if (TempData["CvStored"] is string stored) ViewData["CvStored"] = stored;
        return View("Start", vm);
    }

    private async Task<StudentProfile> EnsureStudentDraft(StudentProfile? profile)
    {
        if (profile is not null) return profile;
        profile = new StudentProfile
        {
            UserId = CurrentUserId,
            Stage = Stage.Undergraduate,
            Status = StudyStatus.Student,
            HoursPerWeek = 8,
            AcceptedModes = WorkModes.Remote,
            WizardStep = 1,
        };
        db.StudentProfiles.Add(profile);
        return profile;
    }

    private async Task CopyDraftAsync(StudentProfileVm vm, int nextStep, bool onlyFilled)
    {
        var profile = await EnsureStudentDraft(await db.StudentProfiles.FirstOrDefaultAsync(x => x.UserId == CurrentUserId));
        if (!onlyFilled || vm.FullName.Trim().Length >= 3) profile.FullName = vm.FullName.Trim();
        if (!onlyFilled || vm.University.Trim().Length >= 2) profile.University = vm.University.Trim();
        if (vm.DepartmentId is not null)
        {
            profile.DepartmentId = vm.DepartmentId;
            profile.DepartmentCustom = null;
        }
        else if (!string.IsNullOrWhiteSpace(vm.DepartmentCustom))
        {
            profile.DepartmentId = null;
            profile.DepartmentCustom = vm.DepartmentCustom.Trim();
        }
        profile.Stage = vm.Stage;
        profile.Status = vm.Status;
        var tags = TextUtil.ParseTags(vm.SkillsText);
        if (!onlyFilled || tags.Count > 0) profile.Skills = tags;
        if (!onlyFilled || vm.Goal.Trim().Length >= 20) profile.Goal = vm.Goal.Trim();
        if (!string.IsNullOrWhiteSpace(vm.ContactEmail) && AuthService.IsValidEmail(vm.ContactEmail))
            profile.ContactEmail = Asisteer.Data.User.NormalizeEmail(vm.ContactEmail);
        if (!string.IsNullOrWhiteSpace(vm.GithubUrl) && TextUtil.TryHttpsUrl(vm.GithubUrl, out var github, githubOnly: true))
            profile.GithubUrl = github;
        if (!string.IsNullOrWhiteSpace(vm.OtherLinks) && TextUtil.TryLinkList(vm.OtherLinks, out var links, out _))
            profile.OtherLinks = links;
        // Özgeçmişten gelen eğitim ve deneyim, geçerli olanlarıyla taslağa yazılır; Eğitim adımında kontrol edilir.
        var scratch = new Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary();
        var education = CareerForm.ReadEducation(vm.Educations, scratch);
        var experience = CareerForm.ReadExperience(vm.Experiences, scratch);
        if (!onlyFilled || education.Count > 0) profile.Education = education;
        if (!onlyFilled || experience.Count > 0) profile.Experience = experience;
        var projects = CareerForm.ReadProjects(vm.Projects, scratch);
        var certifications = CareerForm.ReadCertifications(vm.Certifications, scratch);
        if (!onlyFilled || projects.Count > 0) profile.Projects = projects;
        if (!onlyFilled || certifications.Count > 0) profile.Certifications = certifications;
        var languages = CareerForm.ReadLanguages(vm.Languages, scratch);
        if (!onlyFilled || languages.Count > 0) profile.Languages = languages;
        if (profile.WizardStep < nextStep) profile.WizardStep = nextStep;
        profile.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
    }

    private static int? MissingStudentStep(StudentProfileVm vm)
    {
        if (vm.FullName.Trim().Length < 3 || string.IsNullOrWhiteSpace(vm.University) || (vm.DepartmentId is null && string.IsNullOrWhiteSpace(vm.DepartmentCustom)))
            return 3;
        if (!Catalog.IsCity(vm.City) || vm.HoursPerWeek is < 1 or > 40 || (!vm.Remote && !vm.Hybrid && !vm.OnSite))
            return 4;
        if (vm.Goal.Trim().Length < 20) return 5;
        return null;
    }

    /// <summary>Yalnızca bu adımın alanlarının hataları kalır. Liste alanları ("Educations[0].Field") önekiyle eşlenir.</summary>
    private void KeepOnly(params string[] keys)
    {
        foreach (var key in ModelState.Keys.Where(k => !keys.Any(x => k == x || k.StartsWith(x + "[", StringComparison.Ordinal))).ToList())
            ModelState.Remove(key);
    }

    private static StudentProfileVm ToVm(StudentProfile? p) => p is null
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
            Educations = p.Education.Ordered().Select(EducationRowVm.From).ToList(),
            Experiences = p.Experience.Ordered().Select(ExperienceRowVm.From).ToList(),
            Projects = p.Projects.Select(ProjectRowVm.From).ToList(),
            Certifications = p.Certifications.Select(CertificationRowVm.From).ToList(),
            Languages = p.Languages.Select(LanguageRowVm.From).ToList(),
        };

    [HttpGet("/ogrenci/basvurular")]
    public async Task<IActionResult> Applications()
    {
        var apps = await db.Applications.AsNoTracking()
            .Where(a => a.StudentId == CurrentUserId)
            .Include(a => a.Listing).ThenInclude(l => l.Mentor).ThenInclude(u => u.MentorProfile)
            .Include(a => a.Project)
            .OrderByDescending(a => a.CreatedAt).ToListAsync();
        var me = CurrentUserId;
        var ids = apps.Select(a => a.Id).ToList();
        var unread = await db.Messages.AsNoTracking()
            .Where(m => ids.Contains(m.ApplicationId) && m.SenderId != me && m.ReadAt == null)
            .GroupBy(m => m.ApplicationId).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
        var lastMessage = await db.Messages.AsNoTracking()
            .Where(m => ids.Contains(m.ApplicationId))
            .GroupBy(m => m.ApplicationId).Select(g => new { g.Key, At = g.Max(m => m.CreatedAt) })
            .ToDictionaryAsync(x => x.Key, x => x.At);
        // Kabul edilip projesi henüz başlamayanlar: öğrenci "Katılmıyorum" diyebilir.
        var declinable = new HashSet<Guid>();
        foreach (var a in apps.Where(a => a.Status == ApplicationStatus.Accepted && a.Project is not null))
            if (await applications.ProjectNotStartedAsync(a.Project!.Id)) declinable.Add(a.Id);
        return View(new StudentApplicationsVm { Applications = apps, Unread = unread, LastMessage = lastMessage, Declinable = declinable });
    }

    [HttpPost("/ogrenci/basvurular/{id:guid}/katilmiyorum")]
    public async Task<IActionResult> Decline(Guid id)
    {
        var result = await applications.DeclineAcceptedAsync(CurrentUserId, id);
        if (result.Ok) Flash("Hocana katılmayacağını bildirdik; yerin başka bir adaya açıldı.");
        else FlashError(result.Error!);
        return RedirectToAction(nameof(Applications));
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
