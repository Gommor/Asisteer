using System.Globalization;
using System.Net;
using Asisteer.Data;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Services;

public record ServiceResult(bool Ok, string? Error = null);

public class ApplicationService(AppDbContext db, MatchService matches, ListingService listings, IEmailSender mail)
{
    public const int MinMotivation = 20;
    public const int MaxMotivation = 1000;

    public async Task<ServiceResult> ApplyAsync(Guid studentId, Guid listingId, string? motivation,
        IReadOnlyDictionary<Guid, string[]> answers)
    {
        var listing = await db.Listings.Include(l => l.Mentor).FirstOrDefaultAsync(l => l.Id == listingId);
        if (listing is null || !listing.IsOpenForApplications) return new(false, "Bu ilan başvuruya açık değil.");

        var profile = await db.StudentProfiles.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == studentId);
        if (profile?.PublishedAt is null) return new(false, "Başvurmadan önce profilini tamamla.");

        var ev = MatchService.Evaluate(profile, listing);
        if (!ev.Eligible) return new(false, ev.BlockReason ?? "Bu ilana başvuramazsın.");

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
        await db.SaveChangesAsync();

        if (listing.Mentor.NotifyByEmail)
            await mail.SendAsync(listing.Mentor.ReachableEmail(), "Yeni başvuru: " + listing.Title,
                $"<p>“{WebEncoder(listing.Title)}” ilanına {WebEncoder(profile.FullName)} başvurdu. Başvuruyu Asisteer akademisyen panelinden görebilirsin.</p>" + NotificationFooter);
        return new(true);
    }

    private static string WebEncoder(string s) => WebUtility.HtmlEncode(s);

    /// <summary>Bilgilendirme e-postalarının altındaki kapatma notu. Hesap güvenliği e-postalarında yoktur.</summary>
    public const string NotificationFooter =
        "<p style=\"color:#5e6a75;font-size:12px\">Bu e-postaları almak istemiyorsan profilindeki Hesap bölümünden kapatabilirsin.</p>";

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

    public async Task<ServiceResult> DecideAsync(Guid mentorId, Guid applicationId, bool accept)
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
        }
        else
        {
            if (app.Status is not (ApplicationStatus.Pending or ApplicationStatus.Waitlisted))
                return new(false, "Bu başvuru için karar zaten verilmiş.");
            app.Status = ApplicationStatus.Rejected;
            app.DecidedAt = DateTimeOffset.UtcNow;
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
        var body = accept
            ? $"<p>“{WebEncoder(listing.Title)}” ilanına başvurun kabul edildi. Akademisyenle iletişim bilgilerini Asisteer'deki proje sayfandan görebilirsin.</p>"
            : $"<p>“{WebEncoder(listing.Title)}” ilanı için başvurun bu kez olumlu sonuçlanmadı. Asisteer'de sana uyan başka ilanlara göz atabilirsin.</p>";
        if (app.Student.NotifyByEmail)
            await mail.SendAsync(app.Student.ReachableEmail(app.Student.StudentProfile), subject, body + NotificationFooter);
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
