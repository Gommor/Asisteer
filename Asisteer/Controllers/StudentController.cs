using System.Text.Json;
using Asisteer.Data;
using Asisteer.Models;
using Asisteer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

[Authorize(Roles = nameof(UserRole.Student))]
public class StudentController(AppDbContext db, MatchService matches, ApplicationService applications, GeminiClient gemini, LlmThrottle throttle) : AppController
{
    [HttpGet("/ogrenci")]
    public async Task<IActionResult> Index(int sayfa = 1)
    {
        var uid = CurrentUserId;
        var profile = await db.StudentProfiles.AsNoTracking().Include(p => p.Department).FirstOrDefaultAsync(p => p.UserId == uid);
        if (profile?.PublishedAt is null) return RedirectToAction(nameof(Profile));

        var matchRows = await db.MatchResults.AsNoTracking()
            .Where(m => m.StudentId == uid && m.Listing.Status == ListingStatus.Published
                && !db.Applications.Any(a => a.ListingId == m.ListingId && a.StudentId == uid && a.Status != ApplicationStatus.Withdrawn))
            .Include(m => m.Listing).ThenInclude(l => l.Mentor).ThenInclude(u => u.MentorProfile)
            .ToListAsync();

        var ordered = matchRows
            .Select(m =>
            {
                var coverage = FitScale.Coverage(profile.Skills, m.Listing.Skills);
                var live = MatchService.Evaluate(profile, m.Listing);
                return new
                {
                    Card = new MatchCardVm
                    {
                        Listing = m.Listing,
                        Reasons = live.PassesFilters ? live.Reasons : m.Reasons,
                        Fit = FitScale.FromSkills(profile.Skills, m.Listing.Skills),
                    },
                    coverage.Ratio,
                    coverage.Matched,
                    m.Score,
                    m.Listing.PublishedAt,
                };
            })
            .OrderBy(x => x.Card.Fit)
            .ThenByDescending(x => x.Ratio)
            .ThenByDescending(x => x.Matched)
            .ThenByDescending(x => x.Score)
            .ThenByDescending(x => x.PublishedAt)
            .Select(x => x.Card)
            .ToList();
        const int pageSize = 4;
        var pages = Math.Max(1, (int)Math.Ceiling(ordered.Count / (double)pageSize));
        sayfa = Math.Clamp(sayfa, 1, pages);
        var matches = ordered.Skip((sayfa - 1) * pageSize).Take(pageSize).ToList();

        var apps = await db.Applications.AsNoTracking()
            .Where(a => a.StudentId == uid && a.Status != ApplicationStatus.Withdrawn)
            .Include(a => a.Listing).OrderByDescending(a => a.CreatedAt).Take(5).ToListAsync();

        var projects = await db.Projects.AsNoTracking()
            .Where(p => p.Application.StudentId == uid && p.Status == ProjectStatus.Active)
            .Include(p => p.Application).ThenInclude(a => a.Listing).ToListAsync();

        return View(new StudentDashboardVm
        {
            Profile = profile,
            Matches = matches,
            Page = sayfa,
            TotalPages = pages,
            TotalCount = ordered.Count,
            Applications = apps,
            Projects = projects,
        });
    }

    [HttpGet("/ogrenci/profil")]
    public async Task<IActionResult> Profile()
    {
        var p = await db.StudentProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == CurrentUserId);
        await SetCvViewAsync();
        return View(ToVm(p));
    }

    [HttpPost("/ogrenci/profil/cv"), RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> ReadCv(IFormFile? cv, string? llmonay)
    {
        var existing = await db.StudentProfiles.AsNoTracking().Include(x => x.Department).FirstOrDefaultAsync(x => x.UserId == CurrentUserId);
        var vm = ToVm(existing);
        await SetCvViewAsync();
        if (cv is null || cv.Length == 0)
        {
            ViewData["CvError"] = "Bir CV dosyası seç.";
            return View(nameof(Profile), vm);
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
            return View(nameof(Profile), vm);
        }

        string? documentText = text;
        IReadOnlyList<string> documentLinks = docxLinks;
        if (string.IsNullOrWhiteSpace(documentText) && pdf is { Length: > 0 })
        {
            var extracted = PdfText.TryExtract(pdf);
            documentLinks = extracted.Links;
            if (extracted.Success) documentText = extracted.Text;
        }

        var canAskModel = gemini.Enabled && await LlmConsent.EnsureAsync(db, CurrentUserId, llmonay);
        if (!canAskModel)
        {
            var local = CvExtractor.Extract(documentText, documentLinks, existing?.University, existing?.DepartmentLabel, existing?.Skills);
            return CvReadLocal(vm, local, gemini.Enabled
                ? "Bu CV'yi okutmak için verilerinin yapay zekâ ile işlenmesine onay ver. İstersen alanları kendin doldurabilirsin."
                : "CV'den okunabilir bilgi çıkmadı ve Gemini anahtarı ayarlı değil. Alanları kendin doldur.");
        }

        ViewData["LlmConsent"] = true;
        if (!throttle.TryAcquire(CurrentUserId, out var wait))
            return CvModelMissed(vm, LlmThrottle.Message(wait));

        // 12 saniye yalnızca bağlantı kurulumu içindir (HttpClient). CV yollandıktan sonra yanıtın bitmesi beklenir.
        try
        {
            var result = await gemini.ReadCvAsync(
                pdf, text, existing is null ? null : KnownPersonalData.ForStudent(existing), HttpContext.RequestAborted, documentLinks);
            var suggestion = result.Value;
            if (!ModelFilledProfile(suggestion))
                return CvModelMissed(vm, "CV'den profil bilgisi çıkmadı. Alanları kendin doldur.");

            FlashNotice(result.Info.Notice());
            ApplyModelToVm(vm, suggestion);
            ViewData["CvFilled"] = true;
            ViewData["CvAi"] = true;
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            return new EmptyResult();
        }
        catch (GeminiException ex) when (ex.Failure == GeminiFailure.RateLimit)
        {
            return CvModelMissed(vm, "Ücretsiz kota doldu. Yarın tekrar dene ya da alanları kendin doldur.");
        }
        catch (GeminiException ex) when (ex.Failure == GeminiFailure.BadKey)
        {
            return CvModelMissed(vm, "Gemini anahtarı geçersiz. Alanları kendin doldur.");
        }
        catch (GeminiException ex) when (ex.Failure == GeminiFailure.InvalidOutput)
        {
            return CvModelMissed(vm, "Yapay zekâ çıktısı doğrulamadan geçmedi, kullanılmadı. Tekrar dene ya da alanları kendin doldur.");
        }
        catch (Exception ex) when (ex is GeminiException or JsonException)
        {
            return CvModelMissed(vm, "CV şu an okunamadı. Biraz sonra tekrar dene.");
        }
        return View(nameof(Profile), vm);
    }

    private IActionResult CvModelMissed(StudentProfileVm vm, string message)
    {
        ViewData["CvError"] = message;
        return View(nameof(Profile), vm);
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
        || suggestion.Goal.Length >= 20;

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

        var name = Path.GetFileName(cv.FileName);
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
        row.Content = pdf;
        row.UploadedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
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
        Flash("Onayın kaydedildi. İstediğin zaman geri alabilirsin. Öneri sıralaması bir sonraki yenilemede yapay zekâ ile yapılır.");
        return RedirectToAction(nameof(Profile));
    }

    /// <summary>Onayı geri alır: modelle üretilmiş özetler silinir, eşleşmeler yalnızca kurala göre yeniden dizilir.</summary>
    [HttpPost("/ogrenci/yapay-zeka/onay-geri-al")]
    public async Task<IActionResult> WithdrawLlmConsent()
    {
        var uid = CurrentUserId;
        await LlmConsent.WithdrawAsync(db, uid);
        var published = await db.StudentProfiles.AsNoTracking().AnyAsync(p => p.UserId == uid && p.PublishedAt != null);
        if (published) await matches.RecomputeForStudentAsync(uid);
        Flash("Onayın geri alındı. Üretilmiş özetlerin silindi, eşleşmelerin yalnızca kurala göre sıralanıyor.");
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
        p.UpdatedAt = DateTimeOffset.UtcNow;
        p.PublishedAt ??= DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();

        var rank = await matches.RecomputeForStudentAsync(uid);
        var rankNote = rank switch
        {
            RankOutcome.Llm => " Sana uyan ilanlar uyum sırasına göre dizildi.",
            RankOutcome.Unavailable => " Sıralama şu an yenilenemedi. Eşleşmeler kurala göre duruyor.",
            _ => "",
        };
        Flash((isNew || vm.IsNew ? "Profilin yayında. Sana uyan ilanlar aşağıda." : "Profilin güncellendi.") + rankNote);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/ogrenci/eslesmeler")]
    public async Task<IActionResult> RefreshMatches()
    {
        var profile = await db.StudentProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == CurrentUserId);
        if (profile?.PublishedAt is null) return RedirectToAction(nameof(Profile));
        var rank = await matches.RecomputeForStudentAsync(CurrentUserId);
        Flash(rank switch
        {
            RankOutcome.Llm => "İlanlar uyum sırasına göre dizildi.",
            RankOutcome.Unavailable => "Sıralama şu an yenilenemedi. Eşleşmeler kurala göre duruyor.",
            _ => "İlanlar profiline göre dizildi.",
        });
        return RedirectToAction(nameof(Index));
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
        };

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
