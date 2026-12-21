using System.Text.Json;
using Asisteer.Data;
using Asisteer.Models;
using Asisteer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

[Authorize(Roles = nameof(UserRole.Mentor))]
public class MentorController(AppDbContext db, GeminiClient gemini, LlmThrottle throttle) : AppController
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
        await SetDocViewAsync();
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
        string? links = null;
        if (!string.IsNullOrWhiteSpace(vm.Links) && !TextUtil.TryLinkList(vm.Links, out links, out var linkError))
            ModelState.AddModelError(nameof(vm.Links), linkError);
        var education = CareerForm.ReadEducation(vm.Educations, ModelState);
        var experience = CareerForm.ReadExperience(vm.Experiences, ModelState);
        if (!ModelState.IsValid)
        {
            await SetDocViewAsync();
            return View(vm);
        }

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
        p.Links = string.IsNullOrEmpty(links) ? null : links;
        p.ProfileUrl = null;
        p.About = string.IsNullOrWhiteSpace(vm.About) ? null : vm.About.Trim();
        p.Education = education;
        p.Experience = experience;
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

    private static readonly string[] MentorStepTitles = ["Sen", "Kurum", "Çalışma", "Bağlantılar", "Doğrulama", "Önizleme"];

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
                vm.FullName ??= "";
                vm.Title ??= "";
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
                KeepOnly(nameof(vm.FieldsText), nameof(vm.About), nameof(vm.Educations), nameof(vm.Experiences));
                var fields = TextUtil.ParseTags(vm.FieldsText, 12);
                if (fields.Count == 0) ModelState.AddModelError(nameof(vm.FieldsText), "En az bir çalışma alanı yaz.");
                var education = CareerForm.ReadEducation(vm.Educations, ModelState);
                var experience = CareerForm.ReadExperience(vm.Experiences, ModelState);
                if (!ModelState.IsValid) return await ShowMentorStart(3, vm, listing: listing);
                tracked = await EnsureMentorDraft(tracked);
                tracked.Fields = fields;
                tracked.About = string.IsNullOrWhiteSpace(vm.About) ? null : vm.About.Trim();
                tracked.Education = education;
                tracked.Experience = experience;
                tracked.WizardStep = Math.Max(tracked.WizardStep, 4);
                tracked.UpdatedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync();
                return Redirect(Go(4));
            case 4:
                KeepOnly(nameof(vm.Links));
                string? links = null;
                if (!string.IsNullOrWhiteSpace(vm.Links) && !TextUtil.TryLinkList(vm.Links, out links, out var linkError))
                    ModelState.AddModelError(nameof(vm.Links), linkError);
                if (!ModelState.IsValid) return await ShowMentorStart(4, vm, listing: listing);
                tracked = await EnsureMentorDraft(tracked);
                tracked.Links = string.IsNullOrEmpty(links) ? null : links;
                tracked.ProfileUrl = null;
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
        if (step == 1) await SetDocViewAsync();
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

    /// <summary>Yalnızca bu adımın alanlarının hataları kalır. Liste alanları ("Educations[0].Field") önekiyle eşlenir.</summary>
    private void KeepOnly(params string[] keys)
    {
        foreach (var key in ModelState.Keys.Where(k => !keys.Any(x => k == x || k.StartsWith(x + "[", StringComparison.Ordinal))).ToList())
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
            Links = string.Join('\n', p.LinkList),
            About = p.About,
            Educations = p.Education.Ordered().Select(EducationRowVm.From).ToList(),
            Experiences = p.Experience.Ordered().Select(ExperienceRowVm.From).ToList(),
        };

    // ------------------------------------------------------------------ yapay zekâ onayı ve özgeçmişten doldurma

    /// <summary>Onay ve dönüş adresi: yalnızca akademisyen sayfalarına dönülür.</summary>
    private static string Back(string? donus) =>
        donus is not null && donus.StartsWith("/akademisyen/", StringComparison.Ordinal) && !donus.StartsWith("//", StringComparison.Ordinal)
            ? donus
            : "/akademisyen/profil/duzenle";

    [HttpPost("/akademisyen/yapay-zeka/onay")]
    public async Task<IActionResult> GiveLlmConsent(string? llmonay, string? donus)
    {
        if (llmonay != LlmConsent.FormValue)
        {
            FlashError("Onay vermek için kutuyu işaretle.");
            return Redirect(Back(donus));
        }
        await LlmConsent.GrantAsync(db, CurrentUserId);
        Flash("Onayın kaydedildi. Özgeçmişinden profilini, belgenden ilanını doldurabilirsin. İstediğin zaman geri alabilirsin.");
        return Redirect(Back(donus));
    }

    [HttpPost("/akademisyen/yapay-zeka/onay-geri-al")]
    public async Task<IActionResult> WithdrawLlmConsent(string? donus)
    {
        await LlmConsent.WithdrawAsync(db, CurrentUserId);
        Flash("Onayın geri alındı. Belgelerin artık yapay zekâya gönderilmez; alanları kendin doldurabilirsin.");
        return Redirect(Back(donus));
    }

    /// <summary>
    /// Özgeçmişi (PDF veya Word) okur ve profil formunu doldurur. Kaydetmez: düzenleme sayfasında form dolu döner,
    /// ilk girişte ise yalnızca taslak profil güncellenir ve kullanıcı adımları kontrol eder.
    /// Onay yoksa ya da model kapalıysa belgeden yerel olarak çıkarılabilenler (ad, kurum, bölüm, şehir, bağlantılar) kullanılır.
    /// </summary>
    [HttpPost("/akademisyen/profil/cv"), RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> ReadCv(IFormFile? cv, string? llmonay, string? sihirbaz, string? devam)
    {
        var wizard = sihirbaz == "1";
        var listing = devam == "ilan";
        var existing = await db.MentorProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == CurrentUserId);
        if (wizard && existing?.PublishedAt is not null) wizard = false;
        if (!wizard && existing?.PublishedAt is null) return Redirect("/akademisyen/baslangic" + (listing ? "?devam=ilan" : ""));
        var vm = ToMentorVm(existing, listing);
        await SetDocViewAsync();

        if (cv is null || cv.Length == 0) return DocMissed(vm, "Bir özgeçmiş dosyası seç.", wizard, listing);

        byte[] bytes;
        await using (var buffer = new MemoryStream())
        {
            await cv.CopyToAsync(buffer);
            bytes = buffer.ToArray();
        }
        if (!CvFile.TryRead(cv.FileName, bytes, out var pdf, out var text, out var docxLinks, out var error))
            return DocMissed(vm, error, wizard, listing);

        string? documentText = text;
        IReadOnlyList<string> documentLinks = docxLinks;
        if (string.IsNullOrWhiteSpace(documentText) && pdf is { Length: > 0 })
        {
            var extracted = PdfText.TryExtract(pdf);
            documentLinks = extracted.Links;
            if (!extracted.Success) return DocMissed(vm, CvFile.UnreadablePdfMessage("Özgeçmiş"), wizard, listing);
            documentText = extracted.Text;
        }

        var canAskModel = gemini.Enabled && await LlmConsent.EnsureAsync(db, CurrentUserId, llmonay);
        if (!canAskModel)
        {
            var local = MentorCvExtractor.Extract(documentText, documentLinks);
            var filledLocal = ApplyLocal(vm, local);
            if (filledLocal == 0)
                return DocMissed(vm, gemini.Enabled
                    ? "Özgeçmişi okutmak için belgelerinin yapay zekâ ile işlenmesine onay ver. İstersen alanları kendin doldurabilirsin."
                    : "Özgeçmişten okunabilir bilgi çıkmadı ve Gemini anahtarı ayarlı değil. Alanları kendin doldur.", wizard, listing);
            return await DocFilled(vm, ai: false, wizard, listing);
        }

        await SetDocViewAsync();
        if (!throttle.TryAcquire(CurrentUserId, out var wait))
            return DocMissed(vm, LlmThrottle.Message(wait), wizard, listing);

        try
        {
            var account = await db.Users.AsNoTracking().Where(u => u.Id == CurrentUserId).Select(u => u.Email).FirstOrDefaultAsync();
            var result = await gemini.ReadMentorCvAsync(
                pdf, text, KnownPersonalData.ForMentor(existing, account), HttpContext.RequestAborted, documentLinks);
            if (!result.Value.HasAnyData)
                return DocMissed(vm, "Özgeçmişten profil bilgisi çıkmadı. Alanları kendin doldur.", wizard, listing);
            FlashNotice(result.Info.Notice());
            ApplyModel(vm, result.Value);
            // Model eğitim ya da deneyim döndürmediyse (ya da doğrulamadan geçmediyse) yerel okuyucunun bulduğu kullanılır.
            if (result.Value.Education.Count == 0 || result.Value.Experience.Count == 0)
            {
                var local = MentorCvExtractor.Extract(documentText, documentLinks);
                if (result.Value.Experience.Count == 0 && local.Experience.Count > 0)
                    vm.Experiences = local.Experience.Ordered().Select(ExperienceRowVm.From).ToList();
                if (result.Value.Education.Count == 0 && local.Education.Count > 0)
                    vm.Educations = local.Education.Ordered().Select(EducationRowVm.From).ToList();
            }
            return await DocFilled(vm, ai: true, wizard, listing);
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            return new EmptyResult();
        }
        catch (GeminiException ex) when (ex.Failure == GeminiFailure.RateLimit)
        {
            return DocMissed(vm, "Ücretsiz kota doldu. Yarın tekrar dene ya da alanları kendin doldur.", wizard, listing);
        }
        catch (GeminiException ex) when (ex.Failure == GeminiFailure.BadKey)
        {
            return DocMissed(vm, "Gemini anahtarı geçersiz. Alanları kendin doldur.", wizard, listing);
        }
        catch (GeminiException ex) when (ex.Failure == GeminiFailure.InvalidOutput)
        {
            return DocMissed(vm, "Yapay zekâ çıktısı doğrulamadan geçmedi, kullanılmadı. Tekrar dene ya da alanları kendin doldur.", wizard, listing);
        }
        catch (GeminiException ex) when (ex.Failure == GeminiFailure.UnreadablePdf)
        {
            return DocMissed(vm, CvFile.UnreadablePdfMessage("Özgeçmiş"), wizard, listing);
        }
        catch (Exception ex) when (ex is GeminiException or JsonException)
        {
            return DocMissed(vm, "Özgeçmiş şu an okunamadı. Biraz sonra tekrar dene.", wizard, listing);
        }
    }

    private IActionResult DocMissed(MentorProfileVm vm, string message, bool wizard, bool listing)
    {
        if (wizard)
        {
            FlashError(message);
            return Redirect("/akademisyen/baslangic?adim=1" + (listing ? "&devam=ilan" : ""));
        }
        ViewData["CvError"] = message;
        return View("Profile", vm);
    }

    private async Task<IActionResult> DocFilled(MentorProfileVm vm, bool ai, bool wizard, bool listing)
    {
        if (!wizard)
        {
            ViewData["CvFilled"] = true;
            ViewData["CvAi"] = ai;
            return View("Profile", vm);
        }

        // İlk giriş: bulunan değerler taslağa yazılır; yayınlamadan önce her adım kontrol edilir.
        var tracked = await EnsureMentorDraft(await db.MentorProfiles.FirstOrDefaultAsync(x => x.UserId == CurrentUserId));
        if (vm.FullName.Trim().Length >= 3) tracked.FullName = vm.FullName.Trim();
        if (!string.IsNullOrWhiteSpace(vm.Title)) tracked.Title = vm.Title.Trim();
        if (vm.InstitutionType is InstitutionType type) tracked.InstitutionType = type;
        if (!string.IsNullOrWhiteSpace(vm.Institution)) tracked.Institution = vm.Institution.Trim();
        if (!string.IsNullOrWhiteSpace(vm.Department)) tracked.Department = vm.Department.Trim();
        if (Catalog.IsCity(vm.City)) tracked.City = vm.City;
        var fields = TextUtil.ParseTags(vm.FieldsText, 12);
        if (fields.Count > 0) tracked.Fields = fields;
        if (!string.IsNullOrWhiteSpace(vm.About)) tracked.About = vm.About.Trim();
        if (!string.IsNullOrWhiteSpace(vm.Links) && TextUtil.TryLinkList(vm.Links, out var links, out _))
        {
            tracked.Links = links;
            tracked.ProfileUrl = null;
        }
        // Özgeçmişten gelen eğitim ve deneyim, geçerli olanlarıyla taslağa yazılır; 3. adımda kontrol edilir.
        var scratch = new Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary();
        var education = CareerForm.ReadEducation(vm.Educations, scratch);
        var experience = CareerForm.ReadExperience(vm.Experiences, scratch);
        if (education.Count > 0) tracked.Education = education;
        if (experience.Count > 0) tracked.Experience = experience;
        tracked.WizardStep = Math.Max(tracked.WizardStep, 1);
        tracked.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        Flash((ai ? "Yapay zekâ kullanıldı. " : "") + "Özgeçmişinden bulunan bilgiler profiline dolduruldu. Her adımı kontrol edip Devam'a bas.");
        return Redirect("/akademisyen/baslangic?adim=1" + (listing ? "&devam=ilan" : ""));
    }

    /// <summary>Modelin önerisini forma yazar. Boş gelen alanlara dokunmaz.</summary>
    internal static void ApplyModel(MentorProfileVm vm, MentorCvSuggestion s)
    {
        if (s.FullName.Length >= 3) vm.FullName = s.FullName;
        if (s.Title.Length > 0) vm.Title = s.Title;
        ApplyInstitution(vm, s.Institution);
        if (s.Department.Length >= 2) vm.Department = Catalog.MatchDepartment(s.Department)?.Name ?? s.Department;
        if (Catalog.IsCity(s.City)) vm.City = s.City;
        var fields = TextUtil.ParseTags(string.Join(", ", s.Fields), 12);
        if (fields.Count > 0) vm.FieldsText = TextUtil.JoinTags(fields);
        if (s.About.Length >= 20) vm.About = s.About.Length <= 1500 ? s.About : s.About[..1500];
        if (s.Links.Count > 0) vm.Links = string.Join('\n', s.Links);
        if (s.Education.Count > 0) vm.Educations = s.Education.Ordered().Select(EducationRowVm.From).ToList();
        if (s.Experience.Count > 0) vm.Experiences = s.Experience.Ordered().Select(ExperienceRowVm.From).ToList();
    }

    /// <summary>
    /// Yapay zekâ kullanılmadığında özgeçmişten yerelde okunanları forma yazar: ad, unvan, kurum ve tipi, bölüm, il,
    /// çalışma alanları, kısa tanıtım ve bağlantılar. Boş gelen alana dokunmaz; kaç alanın dolduğunu döner.
    /// </summary>
    internal static int ApplyLocal(MentorProfileVm vm, MentorLocalExtraction local)
    {
        var filled = 0;
        if (local.FullName.Length >= 3) { vm.FullName = local.FullName; filled++; }
        if (local.Title.Length > 0) { vm.Title = local.Title; filled++; }
        if (local.Institution.Length >= 2)
        {
            vm.Institution = local.Institution;
            if (local.InstitutionType is InstitutionType type) vm.InstitutionType = type;
            filled++;
        }
        if (local.Department.Length >= 2) { vm.Department = local.Department; filled++; }
        if (Catalog.IsCity(local.City)) { vm.City = local.City; filled++; }
        var fields = TextUtil.ParseTags(string.Join(", ", local.Fields), 12);
        if (fields.Count > 0) { vm.FieldsText = TextUtil.JoinTags(fields); filled++; }
        if (local.About.Length >= 20) { vm.About = local.About; filled++; }
        if (local.Links.Count > 0) { vm.Links = string.Join('\n', local.Links); filled++; }
        if (local.Education.Count > 0) { vm.Educations = local.Education.Ordered().Select(EducationRowVm.From).ToList(); filled++; }
        if (local.Experience.Count > 0) { vm.Experiences = local.Experience.Ordered().Select(ExperienceRowVm.From).ToList(); filled++; }
        return filled;
    }

    private static void ApplyInstitution(MentorProfileVm vm, string institution)
    {
        if (institution.Length < 2) return;
        if (Catalog.MatchInstitution(institution) is { } match)
        {
            vm.InstitutionType = match.Type;
            vm.Institution = match.Name;
            return;
        }
        vm.Institution = institution;
        var folded = institution.ToLower(Catalog.Tr);
        if (folded.Contains("üniversite") || folded.Contains("university")) vm.InstitutionType = InstitutionType.University;
    }

    private async Task SetDocViewAsync()
    {
        var consentAt = await db.Users.AsNoTracking()
            .Where(u => u.Id == CurrentUserId)
            .Select(u => u.LlmConsentAt)
            .FirstOrDefaultAsync();
        ViewData["LlmConsent"] = consentAt is not null;
        ViewData["LlmConsentAt"] = consentAt;
        ViewData["LlmEnabled"] = gemini.Enabled;
    }
}
