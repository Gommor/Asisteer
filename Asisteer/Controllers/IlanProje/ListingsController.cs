using System.Text.Json;
using Asisteer.Data;
using Asisteer.Models;
using Asisteer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

public class ListingsController(AppDbContext db, ApplicationService applications, MatchService matches, GeminiClient gemini, LlmThrottle throttle, CvProtector cvs, NotificationService notes, MatchQueue matchQueue) : AppController
{
    private const int PageSize = 6;

    [HttpGet("/ilanlar")]
    public async Task<IActionResult> Index(string? q, string? sehir, WorkMode? mod, string? seviye, Compensation? ucret, int? bolum, string? sira, bool dogrulanmis = false, int sayfa = 1)
    {
        if (bolum is int b && !Catalog.Departments.Any(d => d.Id == b)) bolum = null;
        var query = ListingSearch.Apply(
            db.Listings.AsNoTracking().Where(l => l.Status == ListingStatus.Published || l.Status == ListingStatus.Full),
            q, sehir, mod, seviye, ucret, bolum);
        if (dogrulanmis) query = query.Where(l => ((l.Mentor.EmailVerifiedAt != null && l.Mentor.VerifiedEmail != null) || l.Mentor.DocumentVerifiedAt != null));

        StudentProfile? profile = null;
        var stored = new Dictionary<Guid, MatchResult>();
        if (IsStudent)
        {
            var uid = CurrentUserId;
            profile = await db.StudentProfiles.AsNoTracking().Include(p => p.Department).FirstOrDefaultAsync(p => p.UserId == uid);
            // Profil yeni kaydedildi, eşleşmeler arka planda hesaplanıyor: bitene kadar uyum gösterilmez (eski profile göre olurdu).
            if (profile?.PublishedAt is null || matchQueue.IsPending(uid)) profile = null;
            else stored = await matches.StoredAsync(uid);
        }
        // Sıra: yeni (varsayılan), uyum (yalnızca profili yayında öğrenci), son başvuru tarihi yakın olan önce.
        sira = sira switch { "uyum" when profile is not null => "uyum", "son-tarih" => "son-tarih", _ => "yeni" };

        var total = await query.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        sayfa = Math.Clamp(sayfa, 1, pages);
        List<Listing> items;
        if (sira == "uyum")
        {
            // Saklanan puanlar başvurulabilir ilanlar içindir; satırı olmayan (başvurulamayan, dolu) ilanlar sona.
            var all = await query.Select(l => new { l.Id, l.Status, l.PublishedAt }).ToListAsync();
            var pageIds = all
                .OrderBy(x => x.Status == ListingStatus.Published ? 0 : 1)
                .ThenByDescending(x => stored.TryGetValue(x.Id, out var m) ? m.Score : -1)
                .ThenByDescending(x => x.PublishedAt)
                .Skip((sayfa - 1) * PageSize).Take(PageSize).Select(x => x.Id).ToList();
            var byId = await db.Listings.AsNoTracking().Where(l => pageIds.Contains(l.Id))
                .Include(l => l.Mentor).ThenInclude(u => u.MentorProfile).ToDictionaryAsync(l => l.Id);
            items = pageIds.Where(byId.ContainsKey).Select(id => byId[id]).ToList();
        }
        else
        {
            var ordered = query.OrderBy(l => l.Status == ListingStatus.Published ? 0 : 1);
            ordered = sira == "son-tarih"
                ? ordered.ThenBy(l => l.ApplyBy == null).ThenBy(l => l.ApplyBy).ThenByDescending(l => l.PublishedAt)
                : ordered.ThenByDescending(l => l.PublishedAt);
            items = await ordered.Skip((sayfa - 1) * PageSize).Take(PageSize)
                .Include(l => l.Mentor).ThenInclude(u => u.MentorProfile)
                .ToListAsync();
        }

        var saved = new HashSet<Guid>();
        var reports = new Dictionary<Guid, FitReport>();
        if (IsStudent)
        {
            var uid = CurrentUserId;
            var ids = items.Select(i => i.Id).ToList();
            saved = (await db.SavedListings.AsNoTracking().Where(s => s.StudentId == uid && ids.Contains(s.ListingId))
                .Select(s => s.ListingId).ToListAsync()).ToHashSet();
            // Tüm ilanlar sayfası: her ilan görünür; uymayanda "Başvuramazsın" ya da "Düşük uyum" satırı.
            // Saklanan rapor okunur (profil/ilan değişince yenilenir); yalnızca satırı olmayan ilan anında hesaplanır.
            if (profile is not null)
                foreach (var l in items)
                    reports[l.Id] = matches.ReportOrStored(profile, l, stored);
        }

        return View(new ListingIndexVm
        {
            Q = q, City = sehir, Mode = mod, Level = seviye, Pay = ucret, Department = bolum, Sort = sira, VerifiedOnly = dogrulanmis,
            CanSortByFit = profile is not null,
            Page = sayfa, TotalPages = pages, TotalCount = total, Items = items,
            SavedIds = saved,
            Reports = reports,
            CanSaveSearch = IsStudent && ListingSearch.HasAnyFilter(q, sehir, mod, seviye, ucret, bolum),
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
            Today = Clock.Today(),
            CanReport = User.Identity?.IsAuthenticated == true && !isOwner,
            PublicEnquiries = await db.ListingEnquiries.AsNoTracking()
                .Where(e => e.ListingId == listing.Id && e.IsPublic && e.Answer != null)
                .OrderBy(e => e.AnsweredAt).ToListAsync(),
        };

        // Görüntülenme: sahibinin kendi bakışı sayılmaz. Sayaç tek bir UPDATE ile artar.
        if (!isOwner)
            await db.Listings.Where(x => x.Id == listing.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.ViewCount, x => x.ViewCount + 1));

        if (IsStudent)
        {
            var uid = CurrentUserId;
            var profile = await db.StudentProfiles.AsNoTracking().Include(p => p.Department).FirstOrDefaultAsync(p => p.UserId == uid);
            vm.StudentProfileReady = profile?.PublishedAt is not null;
            vm.Existing = await db.Applications.AsNoTracking().FirstOrDefaultAsync(a => a.ListingId == listing.Id && a.StudentId == uid);
            vm.IsSaved = await db.SavedListings.AsNoTracking().AnyAsync(s => s.StudentId == uid && s.ListingId == listing.Id);
            vm.MyEnquiries = await db.ListingEnquiries.AsNoTracking()
                .Where(e => e.ListingId == listing.Id && e.AskerId == uid).OrderBy(e => e.CreatedAt).ToListAsync();
            vm.CanAsk = listing.AllowEnquiries && listing.Status != ListingStatus.Closed && vm.MyEnquiries.Count < EnquiryRules.MaxPerListing;
            vm.StudentSkills = profile?.Skills ?? [];
            if (profile?.PublishedAt is not null)
            {
                var report = matches.Report(profile, listing);
                vm.Report = report;
                vm.Eligible = report.Eligible;
                vm.BlockReason = report.BlockReason;
                vm.Reasons = report.Strengths.ToList();
                if (report.Eligible) vm.Fit = report.Band;
                await matches.LogAsync(uid, listing.Id, MatchEventKind.Opened);
                if (report.Eligible && (await matches.FeedbackAsync(uid)).TryGetValue(listing.Id, out var fb)) vm.Feedback = fb;
                vm.HasCv = await db.StudentCvs.AsNoTracking().AnyAsync(c => c.UserId == uid);
                vm.LlmConsent = await LlmConsent.HasAsync(db, uid);
                var summary = await db.ListingSummaries.AsNoTracking()
                    .FirstOrDefaultAsync(s => s.StudentId == uid && s.ListingId == listing.Id);
                vm.Summary = summary?.Text;
                vm.SummaryOutdated = summary?.IsTextOutdated(profile.UpdatedAt) ?? false;
            }
        }
        return View(vm);
    }

    /// <summary>"Bu ilan sana neden uyuyor?" bölümünün bilgisi, Gemini'ye verilecek düz metin olarak (puan yok).</summary>
    internal static string StudentMatchText(FitReport rep)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"genel: {rep.BandLabel}. {rep.Summary}");
        if (rep.BlockReason is not null) sb.AppendLine($"koşul: {rep.BlockReason}");
        foreach (var r in rep.Requirements)
        {
            var mark = r.Mark switch { FitKind.Yes => "var", FitKind.Partial => "kısmen", _ => "yok" };
            sb.AppendLine($"- {r.Skill} ({r.ImportanceLabel}): {mark}; {r.Evidence}");
        }
        foreach (var x in rep.Strengths) sb.AppendLine($"güçlü yan: {x}");
        foreach (var x in rep.Weaknesses) sb.AppendLine($"zayıf yan: {x}");
        return sb.ToString().TrimEnd();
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
                StudentBrief.From(profile),
                listing.Title,
                listing.Description,
                string.Join(", ", listing.Skills.Select(SkillOntology.DisplayName)),
                known: KnownPersonalData.ForStudent(profile),
                matchReport: StudentMatchText(matches.Report(profile, listing)));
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

    /// <summary>İlanı kaydeder ya da kayıttan çıkarır.</summary>
    [Authorize(Roles = nameof(UserRole.Student)), HttpPost("/ilan/{slug}/kaydet")]
    public async Task<IActionResult> ToggleSave(string slug, string? donus)
    {
        var listing = await db.Listings.AsNoTracking().FirstOrDefaultAsync(l => l.Slug == slug && l.Status != ListingStatus.Draft);
        if (listing is null) return NotFound();
        var uid = CurrentUserId;
        var row = await db.SavedListings.FirstOrDefaultAsync(s => s.StudentId == uid && s.ListingId == listing.Id);
        if (row is null)
        {
            db.SavedListings.Add(new SavedListing { StudentId = uid, ListingId = listing.Id });
            db.MatchEvents.Add(await matches.NewEventAsync(uid, listing.Id, MatchEventKind.Saved));
            Flash("İlan kaydedildi. Kaydettiklerim sayfasından ulaşabilirsin.");
        }
        else
        {
            db.SavedListings.Remove(row);
            Flash("İlan kayıtlardan çıkarıldı.");
        }
        await db.SaveChangesAsync();
        return LocalRedirect(SafeBack(donus, $"/ilan/{slug}"));
    }

    /// <summary>İlan listesindeki filtreleri kayıtlı arama olarak saklar.</summary>
    [Authorize(Roles = nameof(UserRole.Student)), HttpPost("/ilanlar/aramayi-kaydet")]
    public async Task<IActionResult> SaveSearch(string? q, string? sehir, WorkMode? mod, string? seviye, Compensation? ucret, int? bolum, bool haftalik)
    {
        if (bolum is int b && !Catalog.Departments.Any(d => d.Id == b)) bolum = null;
        if (!ListingSearch.HasAnyFilter(q, sehir, mod, seviye, ucret, bolum))
        {
            FlashError("Kaydetmek için önce en az bir filtre seç.");
            return Redirect("/ilanlar");
        }
        var uid = CurrentUserId;
        if (await db.SavedSearches.CountAsync(s => s.StudentId == uid) >= SavedSearchRules.MaxPerStudent)
        {
            FlashError($"En fazla {SavedSearchRules.MaxPerStudent} arama kaydedebilirsin. Kaydettiklerim sayfasından birini sil.");
            return Redirect("/ogrenci/kaydettiklerim");
        }
        db.SavedSearches.Add(new SavedSearch
        {
            StudentId = uid,
            Query = string.IsNullOrWhiteSpace(q) ? null : q.Trim()[..Math.Min(100, q.Trim().Length)],
            City = string.IsNullOrWhiteSpace(sehir) || !Catalog.IsCity(sehir) ? null : sehir,
            Mode = mod is WorkMode m && Enum.IsDefined(m) ? m : null,
            Level = !string.IsNullOrWhiteSpace(seviye) && Labels.AllLevelKeys.Contains(seviye) ? seviye : null,
            Pay = ucret is Compensation c && Enum.IsDefined(c) ? c : null,
            DepartmentId = bolum,
        });
        if (haftalik)
            await db.Users.Where(u => u.Id == uid).ExecuteUpdateAsync(s => s.SetProperty(u => u.WeeklyDigest, true));
        await db.SaveChangesAsync();
        Flash(haftalik
            ? "Arama kaydedildi. Uyan yeni ilanlar haftada bir e-postayla gelecek."
            : "Arama kaydedildi. Kaydettiklerim sayfasından tek tıkla açabilirsin.");
        return Redirect("/ogrenci/kaydettiklerim");
    }

    /// <summary>Başvurmadan önce hocaya soru. Hoca cevaplayınca öğrenciye bildirim gider.</summary>
    [Authorize(Roles = nameof(UserRole.Student)), HttpPost("/ilan/{slug}/soru")]
    public async Task<IActionResult> Ask(string slug, string? soru)
    {
        var listing = await db.Listings.AsNoTracking().FirstOrDefaultAsync(l => l.Slug == slug && l.Status != ListingStatus.Draft);
        if (listing is null) return NotFound();
        if (!listing.AllowEnquiries)
        {
            FlashError("Bu ilan başvuru öncesi soru kabul etmiyor. Sorunu başvurduktan sonra mesajla iletebilirsin.");
            return Redirect($"/ilan/{slug}#sorular");
        }
        var uid = CurrentUserId;
        var count = await db.ListingEnquiries.CountAsync(e => e.ListingId == listing.Id && e.AskerId == uid);
        var error = EnquiryRules.QuestionError(soru, count, listing.Status);
        if (error is not null)
        {
            FlashError(error);
            return Redirect($"/ilan/{slug}#sorular");
        }
        db.ListingEnquiries.Add(new ListingEnquiry { ListingId = listing.Id, AskerId = uid, Question = soru!.Trim() });
        await notes.AddAsync(listing.MentorId, NotificationKind.EnquiryReceived,
            $"“{listing.Title}” ilanına başvurmadan önce bir soru soruldu.", $"/akademisyen/ilanlar/{listing.Id}#sorular",
            "İlanına soru soruldu: " + listing.Title);
        await db.SaveChangesAsync();
        Flash("Sorun hocaya iletildi. Cevaplanınca bildirim gelecek.");
        return Redirect($"/ilan/{slug}#sorular");
    }

    private string SafeBack(string? donus, string fallback) =>
        !string.IsNullOrWhiteSpace(donus) && Url.IsLocalUrl(donus) && donus.StartsWith('/') && !donus.StartsWith("//", StringComparison.Ordinal)
            ? donus : fallback;

    private async Task<RatingVm?> RatingAsync(Guid mentorId)
    {
        var scores = await db.Evaluations.AsNoTracking()
            .Where(e => e.ToUserId == mentorId && e.FromSide == UserRole.Student)
            .Select(e => (e.Score1 + e.Score2 + e.Score3) / 3.0).ToListAsync();
        // Anonimlik: en az üç değerlendirme birikmeden ortalama gösterilmez.
        return scores.Count >= 3 ? new RatingVm { Average = scores.Average(), Count = scores.Count } : null;
    }
}
