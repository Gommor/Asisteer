using Asisteer.Data;
using Asisteer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

/// <summary>
/// Şikâyet gönderme (her kullanıcı) ve yönetim paneli (yalnızca yönetici): şikâyet kuyruğu, kullanıcıyı askıya
/// alma, ilanı kaldırma. Yöneticiler yapılandırmadaki "Yonetim:Kullanicilar" listesinden atanır.
/// </summary>
public class ModerationController(AppDbContext db, NotificationService notes, DocumentVerificationService docs) : AppController
{
    public const string AdminRole = "Admin";

    [Authorize, HttpPost("/sikayet"), EnableRateLimiting(RateLimits.Auth)]
    public async Task<IActionResult> Report(ReportTarget hedef, Guid id, string? neden, string? donus)
    {
        var back = !string.IsNullOrWhiteSpace(donus) && Url.IsLocalUrl(donus) && donus.StartsWith('/') && !donus.StartsWith("//", StringComparison.Ordinal) ? donus : "/";
        if (ReportRules.ReasonError(neden) is string error)
        {
            FlashError(error);
            return LocalRedirect(back);
        }
        var exists = hedef switch
        {
            ReportTarget.Listing => await db.Listings.AnyAsync(l => l.Id == id && l.Status != ListingStatus.Draft),
            ReportTarget.User => await db.Users.AnyAsync(u => u.Id == id && u.DeletedAt == null),
            _ => false,
        };
        var me = CurrentUserId;
        if (!exists || id == me)
        {
            FlashError("Şikâyet edilecek kayıt bulunamadı.");
            return LocalRedirect(back);
        }
        if (await db.Reports.CountAsync(r => r.ReporterId == me && r.ResolvedAt == null) >= ReportRules.MaxOpenPerUser)
        {
            FlashError("Açık şikâyetlerin incelenmeden yeni şikâyet gönderemezsin.");
            return LocalRedirect(back);
        }
        db.Reports.Add(new Report { ReporterId = me, Target = hedef, TargetId = id, Reason = neden!.Trim() });
        await db.SaveChangesAsync();
        Flash("Şikâyetin alındı. Yönetici inceleyecek; teşekkürler.");
        return LocalRedirect(back);
    }

    public sealed class ReportRow
    {
        public Report Report { get; init; } = null!;
        public string TargetLabel { get; init; } = "";
        public string? TargetLink { get; init; }
        public string Reporter { get; init; } = "";
    }

    public sealed class PanelVm
    {
        public List<ReportRow> Open { get; set; } = [];
        public List<ReportRow> Resolved { get; set; } = [];
        public string? Q { get; set; }
        public List<User> Users { get; set; } = [];
        public int UserCount { get; set; }
        public int ListingCount { get; set; }
        public int ApplicationCount { get; set; }
        public int PendingEmails { get; set; }
        public List<VerifyRow> Verifications { get; set; } = [];
    }

    public sealed class VerifyRow
    {
        public VerificationRequest Request { get; init; } = null!;
        public string Username { get; init; } = "";
        public UserRole Role { get; init; }
        public string? Name { get; init; }
        public string? Institution { get; init; }
        public string? OrcidId { get; init; }
        public string? ProfileLink { get; init; }
    }

    public sealed class MatchMetricsVm
    {
        public string Version { get; set; } = "";
        public bool AllVersions { get; set; }
        public MatchMetrics.Result Result { get; set; } = null!;
        public int PublishedStudents { get; set; }
        public int PublishedListings { get; set; }
        public int MatchRows { get; set; }
        public Dictionary<int, int> RowsByBand { get; set; } = [];
    }

    /// <summary>Eşleştirmenin çevrim içi göstergeleri: etikete göre huni, sıraya göre açılma, açık geri bildirim.</summary>
    [Authorize(Roles = AdminRole), HttpGet("/yonetim/eslestirme")]
    public async Task<IActionResult> MatchMetricsPage([FromServices] MatchService matches, bool tum = false)
    {
        var version = matches.CurrentVersion;
        var q = db.MatchEvents.AsNoTracking();
        if (!tum) q = q.Where(e => e.EngineVersion == version);
        var events = await q.ToListAsync();
        var rows = await db.MatchResults.AsNoTracking().Where(m => m.EngineVersion == version)
            .GroupBy(m => m.Band).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
        return View("MatchMetrics", new MatchMetricsVm
        {
            Version = version,
            AllVersions = tum,
            Result = MatchMetrics.Compute(events),
            PublishedStudents = await db.StudentProfiles.CountAsync(p => p.PublishedAt != null),
            PublishedListings = await db.Listings.CountAsync(l => l.Status == ListingStatus.Published),
            MatchRows = rows.Sum(r => r.Count),
            RowsByBand = rows.ToDictionary(r => r.Key, r => r.Count),
        });
    }

    [Authorize(Roles = AdminRole), HttpGet("/yonetim")]
    public async Task<IActionResult> Panel(string? q)
    {
        var reports = await db.Reports.AsNoTracking().OrderBy(r => r.ResolvedAt != null).ThenByDescending(r => r.CreatedAt).Take(100).ToListAsync();
        var listingIds = reports.Where(r => r.Target == ReportTarget.Listing).Select(r => r.TargetId).ToList();
        var userIds = reports.Where(r => r.Target == ReportTarget.User).Select(r => r.TargetId).Concat(reports.Select(r => r.ReporterId)).Distinct().ToList();
        var listings = await db.Listings.AsNoTracking().Where(l => listingIds.Contains(l.Id)).ToDictionaryAsync(l => l.Id);
        var users = await db.Users.AsNoTracking().Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id);

        ReportRow Row(Report r) => new()
        {
            Report = r,
            Reporter = users.TryGetValue(r.ReporterId, out var rep) ? rep.Username : "?",
            TargetLabel = r.Target == ReportTarget.Listing
                ? listings.TryGetValue(r.TargetId, out var l) ? $"İlan: {l.Title} ({l.Status.Label()})" : "İlan (silinmiş)"
                : users.TryGetValue(r.TargetId, out var u) ? $"Kullanıcı: {u.Username}{(u.SuspendedAt is not null ? " (askıda)" : "")}" : "Kullanıcı (silinmiş)",
            TargetLink = r.Target == ReportTarget.Listing
                ? listings.TryGetValue(r.TargetId, out var l2) ? $"/ilan/{l2.Slug}" : null
                : users.TryGetValue(r.TargetId, out var u2) ? (u2.Role == UserRole.Mentor ? $"/akademisyenler/{u2.Id}" : null) : null,
        };

        var found = new List<User>();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pattern = ListingSearch.LikePattern(q.Trim());
            found = await db.Users.AsNoTracking()
                .Where(u => u.DeletedAt == null && (EF.Functions.ILike(u.Username, pattern) || (u.Email != null && EF.Functions.ILike(u.Email, pattern))))
                .OrderBy(u => u.Username).Take(30).ToListAsync();
        }

        var pending = await db.VerificationRequests.AsNoTracking().Include(r => r.User)
            .Where(r => r.Status == VerificationRequestStatus.Pending).OrderBy(r => r.CreatedAt).Take(50).ToListAsync();
        var pendingIds = pending.Select(r => r.UserId).ToList();
        var mentorInfo = await db.MentorProfiles.AsNoTracking().Where(m => pendingIds.Contains(m.UserId))
            .ToDictionaryAsync(m => m.UserId, m => new { Name = m.Title + " " + m.FullName, m.Institution, m.OrcidId, m.OrcidVerifiedAt });
        var studentInfo = await db.StudentProfiles.AsNoTracking().Where(s => pendingIds.Contains(s.UserId))
            .ToDictionaryAsync(s => s.UserId, s => new { s.FullName, s.University, s.PublishedAt });
        var verifications = pending.Select(r =>
        {
            mentorInfo.TryGetValue(r.UserId, out var m);
            studentInfo.TryGetValue(r.UserId, out var st);
            return new VerifyRow
            {
                Request = r,
                Username = r.User.Username,
                Role = r.User.Role,
                Name = m?.Name.Trim() ?? st?.FullName,
                Institution = m?.Institution ?? st?.University,
                OrcidId = m?.OrcidVerifiedAt is not null ? m.OrcidId : null,
                ProfileLink = r.User.Role == UserRole.Mentor ? $"/akademisyenler/{r.UserId}" : st?.PublishedAt is not null ? $"/ogrenciler/{r.UserId}" : null,
            };
        }).ToList();

        return View(new PanelVm
        {
            Verifications = verifications,
            Open = reports.Where(r => r.ResolvedAt is null).Select(Row).ToList(),
            Resolved = reports.Where(r => r.ResolvedAt is not null).Take(20).Select(Row).ToList(),
            Q = q,
            Users = found,
            UserCount = await db.Users.CountAsync(u => u.DeletedAt == null),
            ListingCount = await db.Listings.CountAsync(l => l.Status == ListingStatus.Published || l.Status == ListingStatus.Full),
            ApplicationCount = await db.Applications.CountAsync(),
            PendingEmails = await db.OutboxEmails.CountAsync(e => e.SentAt == null && e.Attempts < EmailQueue.MaxAttempts),
        });
    }

    [Authorize(Roles = AdminRole), HttpPost("/yonetim/sikayet/{id:guid}/kapat")]
    public async Task<IActionResult> Resolve(Guid id, string? sonuc)
    {
        var r = await db.Reports.FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return NotFound();
        r.ResolvedAt = DateTimeOffset.UtcNow;
        r.Resolution = string.IsNullOrWhiteSpace(sonuc) ? "İncelendi" : sonuc.Trim()[..Math.Min(300, sonuc.Trim().Length)];
        await db.SaveChangesAsync();
        Flash("Şikâyet kapatıldı.");
        return Redirect("/yonetim");
    }

    [Authorize(Roles = AdminRole), HttpPost("/yonetim/ilan/{id:guid}/kaldir")]
    public async Task<IActionResult> RemoveListing(Guid id, string? neden)
    {
        var l = await db.Listings.FirstOrDefaultAsync(x => x.Id == id);
        if (l is null) return NotFound();
        l.Status = ListingStatus.Closed;
        l.UpdatedAt = DateTimeOffset.UtcNow;
        var waiting = await db.Applications.Where(a => a.ListingId == id && (a.Status == ApplicationStatus.Pending || a.Status == ApplicationStatus.Waitlisted)).ToListAsync();
        foreach (var a in waiting)
        {
            a.Status = ApplicationStatus.Closed;
            a.DecidedAt = DateTimeOffset.UtcNow;
        }
        await notes.AddAsync(l.MentorId, NotificationKind.Moderation,
            $"“{l.Title}” ilanın yönetici tarafından yayından kaldırıldı.{(string.IsNullOrWhiteSpace(neden) ? "" : " Neden: " + neden.Trim())}",
            $"/akademisyen/ilanlar/{l.Id}", "İlanın yayından kaldırıldı");
        await db.SaveChangesAsync();
        Flash("İlan yayından kaldırıldı; bekleyen başvurular kapatıldı ve akademisyene bildirildi.");
        return Redirect("/yonetim");
    }

    [Authorize(Roles = AdminRole), HttpPost("/yonetim/kullanici/{id:guid}/askiya")]
    public async Task<IActionResult> Suspend(Guid id, bool ac)
    {
        if (id == CurrentUserId)
        {
            FlashError("Kendi hesabını askıya alamazsın.");
            return Redirect("/yonetim");
        }
        var u = await db.Users.FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null);
        if (u is null) return NotFound();
        u.SuspendedAt = ac ? null : DateTimeOffset.UtcNow;
        if (!ac)
        {
            // Askıya alınan akademisyenin yayındaki ilanları da kapanır.
            var open = await db.Listings.Where(l => l.MentorId == id && (l.Status == ListingStatus.Published || l.Status == ListingStatus.Full)).ToListAsync();
            foreach (var l in open) l.Status = ListingStatus.Closed;
        }
        await db.SaveChangesAsync();
        Flash(ac ? $"{u.Username} hesabı yeniden açıldı." : $"{u.Username} askıya alındı; oturumları kapandı.");
        return Redirect("/yonetim?q=" + Uri.EscapeDataString(u.Username));
    }

    /// <summary>Yöneticinin belgeyi açması. İndirilir, tarayıcıda çalıştırılmaz.</summary>
    [Authorize(Roles = AdminRole), HttpGet("/yonetim/dogrulama/{id:guid}/belge")]
    public async Task<IActionResult> VerificationFile(Guid id, CancellationToken ct)
    {
        var file = await docs.ReadFileAsync(id, ct);
        if (file is null) return NotFound();
        Response.Headers.CacheControl = "no-store";
        return File(file.Value.Bytes, file.Value.Type, file.Value.Name);
    }

    [Authorize(Roles = AdminRole), HttpPost("/yonetim/dogrulama/{id:guid}/karar")]
    public async Task<IActionResult> DecideVerification(Guid id, bool onay, string? neden, CancellationToken ct)
    {
        if (!onay && string.IsNullOrWhiteSpace(neden))
        {
            FlashError("Reddederken kullanıcıya gidecek nedeni yaz.");
            return Redirect("/yonetim#dogrulama");
        }
        var result = await docs.DecideAsync(id, onay, neden, ct);
        if (result.Ok) Flash(result.Text); else FlashError(result.Text);
        return Redirect("/yonetim#dogrulama");
    }
}
