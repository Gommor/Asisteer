using System.Globalization;
using System.Net;
using Asisteer.Data;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Services;

public record ServiceResult(bool Ok, string? Error = null);

public class ApplicationService(AppDbContext db, MatchService matches, ListingService listings, NotificationService notes)
{
    public const int MinMotivation = 20;
    public const int MaxMotivation = 1000;

    /// <summary>Aynı anda bekleyen (karar verilmemiş) başvuru sınırı: özensiz toplu başvuruyu önler.</summary>
    public const int MaxOpenApplications = 5;

    public async Task<ServiceResult> ApplyAsync(Guid studentId, Guid listingId, string? motivation,
        IReadOnlyDictionary<Guid, string[]> answers)
    {
        var listing = await db.Listings.Include(l => l.Mentor).FirstOrDefaultAsync(l => l.Id == listingId);
        if (listing is null || !listing.IsOpenForApplications) return new(false, "Bu ilan başvuruya açık değil.");
        if (Deadline.IsPast(listing.ApplyBy, Clock.Today())) return new(false, "Bu ilanın son başvuru tarihi geçti.");

        var profile = await db.StudentProfiles.AsNoTracking().Include(s => s.Department).FirstOrDefaultAsync(s => s.UserId == studentId);
        if (profile?.PublishedAt is null) return new(false, "Başvurmadan önce profilini tamamla.");

        if (MatchService.Block(profile, listing) is string block) return new(false, block);

        motivation = motivation?.Trim() ?? "";
        if (motivation.Length < MinMotivation) return new(false, $"Gerekçeni en az {MinMotivation} karakterle yaz.");
        if (motivation.Length > MaxMotivation) return new(false, $"Gerekçe en fazla {MaxMotivation} karakter olabilir.");

        var snapshots = new List<AnswerSnapshot>();
        foreach (var q in listing.Questions)
        {
            answers.TryGetValue(q.Id, out var raw);
            var values = (raw ?? []).Select(v => v.Trim()).Where(v => v.Length > 0).ToArray();
            if (values.Length == 0)
            {
                if (q.Required) return new(false, $"“{q.Text}” sorusu zorunlu.");
                continue;
            }
            var error = ValidateAnswer(q, values);
            if (error is not null) return new(false, $"“{q.Text}”: {error}");
            snapshots.Add(new AnswerSnapshot
            {
                QuestionId = q.Id,
                Text = q.Text,
                Type = q.Type,
                Answer = string.Join(" | ", values),
            });
        }

        var existing = await db.Applications.FirstOrDefaultAsync(a => a.ListingId == listingId && a.StudentId == studentId);
        if (existing is not null && existing.Status != ApplicationStatus.Withdrawn)
            return new(false, "Bu ilana zaten başvurdun.");

        var open = await db.Applications.CountAsync(a => a.StudentId == studentId
            && (a.Status == ApplicationStatus.Pending || a.Status == ApplicationStatus.Waitlisted));
        if (OpenLimitReached(open))
            return new(false, $"Aynı anda en fazla {MaxOpenApplications} başvurun karar bekleyebilir. Yeni başvuru için bir karar gelmesini bekle ya da bir başvurunu geri çek.");

        var status = listing.AcceptedCount >= listing.Capacity ? ApplicationStatus.Waitlisted : ApplicationStatus.Pending;
        if (existing is null)
        {
            db.Applications.Add(new Application
            {
                ListingId = listingId,
                StudentId = studentId,
                Motivation = motivation,
                Answers = snapshots,
                Status = status,
            });
        }
        else
        {
            existing.Motivation = motivation;
            existing.Answers = snapshots;
            existing.Status = status;
            existing.CreatedAt = DateTimeOffset.UtcNow;
            existing.DecidedAt = null;
        }
        // Eşleştirmenin yinelemeli iyileştirmesi için kullanım olayı (kişisel veri içermez).
        db.MatchEvents.Add(await matches.NewEventAsync(studentId, listingId, MatchEventKind.Applied));
        await db.SaveChangesAsync();

        await notes.AddAsync(listing.MentorId, NotificationKind.ApplicationReceived,
            listing.BlindReview ? $"“{listing.Title}” ilanına yeni bir başvuru geldi (isimsiz inceleme)." : $"“{listing.Title}” ilanına {profile.FullName} başvurdu.",
            $"/akademisyen/ilanlar/{listing.Id}", "Yeni başvuru: " + listing.Title);
        await db.SaveChangesAsync();
        return new(true);
    }

    public static bool OpenLimitReached(int openApplications) => openApplications >= MaxOpenApplications;

    /// <summary>Bilgilendirme e-postalarının altındaki kapatma notu. Hesap güvenliği e-postalarında yoktur.</summary>
    public const string NotificationFooter =
        "<p style=\"color:#5e6a75;font-size:12px\">Bu e-postaları almak istemiyorsan Asisteer'de Bildirimler ve hesap sayfasından kapatabilirsin.</p>";

    private static string? ValidateAnswer(ListingQuestion q, string[] values)
    {
        var single = values[0];
        switch (q.Type)
        {
            case QuestionType.Paragraph:
                return single.Length > 2000 ? "Cevap en fazla 2000 karakter olabilir." : null;
            case QuestionType.ShortText:
                return single.Length > 300 ? "Cevap en fazla 300 karakter olabilir." : null;
            case QuestionType.YesNo:
                return single is "Evet" or "Hayır" ? null : "Evet ya da hayır seç.";
            case QuestionType.Dropdown:
                return values.Length == 1 && q.Options.Contains(single) ? null : "Listeden bir seçenek seç.";
            case QuestionType.MultipleChoice:
                return values.All(q.Options.Contains) ? null : "Geçersiz seçenek.";
            case QuestionType.Date:
                return DateOnly.TryParseExact(single, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
                    ? null : "Geçerli bir tarih gir.";
            case QuestionType.Number:
                return decimal.TryParse(single, NumberStyles.Number, CultureInfo.InvariantCulture, out _)
                    || decimal.TryParse(single, NumberStyles.Number, Catalog.Tr, out _)
                    ? null : "Geçerli bir sayı gir.";
            default:
                return null;
        }
    }

    /// <summary>Ret gerekçesi seçenekleri. Serbest metin yok: öğrenciye giden metin denetimli kalsın.</summary>
    public static readonly IReadOnlyList<string> RejectReasons =
    [
        "Kontenjan doldu",
        "Gerekli becerilerden bazıları eksik",
        "Haftalık saat ya da dönem uymuyor",
        "Konuya ilgi ya da deneyim yeterince örtüşmüyor",
        "Başka bir adayla devam edildi",
    ];

    public async Task<ServiceResult> DecideAsync(Guid mentorId, Guid applicationId, bool accept, string? rejectReason = null)
    {
        var app = await db.Applications
            .Include(a => a.Listing).ThenInclude(l => l.Mentor)
            .Include(a => a.Student).ThenInclude(u => u.StudentProfile)
            .FirstOrDefaultAsync(a => a.Id == applicationId);
        if (app is null || app.Listing.MentorId != mentorId) return new(false, "Başvuru bulunamadı.");
        var listing = app.Listing;

        if (accept)
        {
            if (app.Status != ApplicationStatus.Pending)
                return new(false, app.Status == ApplicationStatus.Waitlisted
                    ? "Bekleme listesindeki başvuru kapasite açılınca değerlendirilir."
                    : "Bu başvuru için karar zaten verilmiş.");
            if (listing.AcceptedCount >= listing.Capacity) return new(false, "İlanın kapasitesi dolu.");

            app.Status = ApplicationStatus.Accepted;
            app.DecidedAt = DateTimeOffset.UtcNow;
            listing.AcceptedCount++;
            await listings.SyncCapacityStatusAsync(listing);
            db.Projects.Add(new Project { ApplicationId = app.Id });
            db.MatchEvents.Add(await matches.NewEventAsync(app.StudentId, listing.Id, MatchEventKind.Accepted));
        }
        else
        {
            if (app.Status is not (ApplicationStatus.Pending or ApplicationStatus.Waitlisted))
                return new(false, "Bu başvuru için karar zaten verilmiş.");
            app.Status = ApplicationStatus.Rejected;
            app.DecidedAt = DateTimeOffset.UtcNow;
            app.RejectReason = rejectReason is not null && RejectReasons.Contains(rejectReason) ? rejectReason : null;
        }

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return new(false, "İlan aynı anda güncellendi. Sayfayı yenileyip yeniden dene.");
        }

        if (accept) await matches.RecomputeForListingAsync(listing.Id);

        var subject = accept ? "Başvurun kabul edildi" : "Başvurun hakkında karar verildi";
        var text = accept
            ? $"“{listing.Title}” ilanına başvurun kabul edildi. Akademisyenle iletişim bilgilerini proje sayfandan görebilirsin."
            : $"“{listing.Title}” ilanı için başvurun bu kez olumlu sonuçlanmadı.{(app.RejectReason is null ? "" : $" Hocanın belirttiği neden: {app.RejectReason}.")} Sana uyan başka ilanlara göz atabilirsin.";
        await notes.AddAsync(app.StudentId, NotificationKind.ApplicationDecided, text,
            accept ? "/projeler" : "/ogrenci/basvurular", subject);
        await db.SaveChangesAsync();
        return new(true);
    }

    public async Task<ServiceResult> WithdrawAsync(Guid studentId, Guid applicationId)
    {
        var app = await db.Applications.FirstOrDefaultAsync(a => a.Id == applicationId && a.StudentId == studentId);
        if (app is null) return new(false, "Başvuru bulunamadı.");
        if (app.Status is not (ApplicationStatus.Pending or ApplicationStatus.Waitlisted))
            return new(false, "Bu başvuru artık geri çekilemez.");
        app.Status = ApplicationStatus.Withdrawn;
        app.DecidedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        return new(true);
    }

    /// <summary>
    /// Kabul edilen öğrenci, proje başlamadan (görüşme, aşama, değerlendirme, mektup yokken) katılmayacağını bildirir:
    /// başvuru geri çekilmiş sayılır, proje kaydı silinir, kontenjandaki yer boşalır ve akademisyene bildirim gider.
    /// </summary>
    public async Task<ServiceResult> DeclineAcceptedAsync(Guid studentId, Guid applicationId)
    {
        var app = await db.Applications.Include(a => a.Listing).Include(a => a.Project)
            .FirstOrDefaultAsync(a => a.Id == applicationId && a.StudentId == studentId);
        if (app is null) return new(false, "Başvuru bulunamadı.");
        if (app.Status != ApplicationStatus.Accepted) return new(false, "Yalnızca kabul edilen başvuru için katılmadığını bildirebilirsin.");
        if (app.Project is { } p && !await ProjectNotStartedAsync(p.Id))
            return new(false, "Proje başladı (görüşme, aşama ya da değerlendirme var). Ayrılmak için hocana mesaj yaz.");

        var listing = app.Listing;
        app.Status = ApplicationStatus.Withdrawn;
        app.DeclinedAt = DateTimeOffset.UtcNow;
        if (app.Project is not null) db.Projects.Remove(app.Project);
        listing.AcceptedCount = Math.Max(0, listing.AcceptedCount - 1);
        await listings.SyncCapacityStatusAsync(listing);
        await notes.AddAsync(listing.MentorId, NotificationKind.ApplicationDecided,
            $"Kabul ettiğin aday “{listing.Title}” projesine katılmayacağını bildirdi; kontenjanda bir yer boşaldı.",
            $"/akademisyen/ilanlar/{listing.Id}", "Kabul ettiğin aday katılmayacak");
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return new(false, "İlan aynı anda güncellendi. Sayfayı yenileyip yeniden dene.");
        }
        await matches.RecomputeForListingAsync(listing.Id);
        return new(true);
    }

    /// <summary>Projede henüz hiçbir kayıt yoksa (görüşme, aşama, değerlendirme, mektup) başlamamış sayılır.</summary>
    public async Task<bool> ProjectNotStartedAsync(Guid projectId) =>
        !await db.CheckIns.AnyAsync(c => c.ProjectId == projectId)
        && !await db.Milestones.AnyAsync(m => m.ProjectId == projectId)
        && !await db.Evaluations.AnyAsync(e => e.ProjectId == projectId)
        && !await db.ReferenceLetters.AnyAsync(r => r.ProjectId == projectId);

    public async Task<ServiceResult> CloseListingAsync(Guid mentorId, Guid listingId)
    {
        var listing = await db.Listings.FirstOrDefaultAsync(l => l.Id == listingId && l.MentorId == mentorId);
        if (listing is null) return new(false, "İlan bulunamadı.");
        if (listing.Status == ListingStatus.Draft) return new(false, "Taslak ilan kapatılamaz; sil.");
        if (listing.Status == ListingStatus.Closed) return new(true);

        listing.Status = ListingStatus.Closed;
        listing.UpdatedAt = DateTimeOffset.UtcNow;
        var open = await db.Applications
            .Where(a => a.ListingId == listingId && (a.Status == ApplicationStatus.Pending || a.Status == ApplicationStatus.Waitlisted))
            .ToListAsync();
        foreach (var a in open)
        {
            a.Status = ApplicationStatus.Closed;
            a.DecidedAt = DateTimeOffset.UtcNow;
        }
        await db.SaveChangesAsync();
        await matches.RecomputeForListingAsync(listingId);
        return new(true);
    }
}
