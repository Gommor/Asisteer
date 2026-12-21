using System.Net;
using Asisteer.Data;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Services;

/// <summary>
/// Dakikada bir çalışan arka plan işleri: e-posta kuyruğu, son başvuru tarihi geçen ilanları kapatma, son tarih
/// hatırlatması, kayıtlı aramaların haftalık özeti ve eski kayıtların temizliği. Her iş ayrı denenir; biri hata
/// verirse diğerleri sürer.
/// </summary>
public sealed class BackgroundJobs(IServiceScopeFactory scopes, ILogger<BackgroundJobs> log) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan DigestEvery = TimeSpan.FromDays(7);
    public const int ReminderDays = 2;

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        // Açılışta veritabanı hazırlığı bitsin diye kısa bekleme.
        try { await Task.Delay(TimeSpan.FromSeconds(10), stop); } catch (OperationCanceledException) { return; }
        // İlan vektörleri önceden hesaplanır: ilk profil yayını yalnızca öğrencinin kendi metinlerini bekler.
        await StepAsync("ilan vektörleri", (sp, c) => sp.GetRequiredService<MatchService>().WarmListingsAsync(c), stop);
        while (!stop.IsCancellationRequested)
        {
            await RunOnceAsync(stop);
            try { await Task.Delay(Interval, stop); } catch (OperationCanceledException) { return; }
        }
    }

    public async Task RunOnceAsync(CancellationToken ct)
    {
        await StepAsync("e-posta kuyruğu", (sp, c) => SendOutboxAsync(sp, c), ct);
        await StepAsync("süresi dolan ilanlar", (sp, c) => CloseExpiredAsync(sp, c), ct);
        await StepAsync("son tarih hatırlatması", (sp, c) => RemindDeadlinesAsync(sp, c), ct);
        await StepAsync("haftalık özet", (sp, c) => WeeklyDigestAsync(sp, c), ct);
        await StepAsync("uygun ilan özeti", (sp, c) => FitDigestAsync(sp, c), ct);
        await StepAsync("temizlik", (sp, c) => PruneAsync(sp, c), ct);
        await StepAsync("eşleşme sürümü", (sp, c) => sp.GetRequiredService<MatchService>().RecomputeStaleAsync(c), ct);
    }

    private async Task StepAsync(string name, Func<IServiceProvider, CancellationToken, Task> step, CancellationToken ct)
    {
        try
        {
            using var scope = scopes.CreateScope();
            await step(scope.ServiceProvider, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception ex)
        {
            log.LogError(ex, "Arka plan işi hata verdi: {Job}", name);
        }
    }

    public static async Task SendOutboxAsync(IServiceProvider sp, CancellationToken ct)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        var sender = sp.GetRequiredService<IEmailSender>();
        var now = DateTimeOffset.UtcNow;
        var batch = await db.OutboxEmails
            .Where(e => e.SentAt == null && e.Attempts < EmailQueue.MaxAttempts && e.NextAttemptAt <= now)
            .OrderBy(e => e.CreatedAt).Take(20).ToListAsync(ct);
        foreach (var e in batch)
        {
            e.Attempts++;
            if (await sender.SendAsync(e.To, e.Subject, e.Html))
            {
                e.SentAt = DateTimeOffset.UtcNow;
                e.LastError = null;
            }
            else
            {
                e.NextAttemptAt = DateTimeOffset.UtcNow + EmailQueue.Backoff(e.Attempts);
                e.LastError = "Gönderilemedi (ayrıntı uygulama günlüğünde).";
            }
            await db.SaveChangesAsync(ct);
        }
    }

    public static async Task CloseExpiredAsync(IServiceProvider sp, CancellationToken ct)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        var notes = sp.GetRequiredService<NotificationService>();
        var today = Clock.Today();
        var expired = await db.Listings
            .Where(l => (l.Status == ListingStatus.Published || l.Status == ListingStatus.Full) && l.ApplyBy != null && l.ApplyBy < today)
            .ToListAsync(ct);
        foreach (var l in expired)
        {
            l.Status = ListingStatus.Closed;
            l.UpdatedAt = DateTimeOffset.UtcNow;
            await notes.AddAsync(l.MentorId, NotificationKind.DeadlineSoon,
                $"“{l.Title}” ilanının son başvuru tarihi geçti; ilan yeni başvurulara kapandı. Bekleyen başvurular için karar verebilirsin.",
                $"/akademisyen/ilanlar/{l.Id}");
        }
        if (expired.Count > 0) await db.SaveChangesAsync(ct);
    }

    public static async Task RemindDeadlinesAsync(IServiceProvider sp, CancellationToken ct)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        var notes = sp.GetRequiredService<NotificationService>();
        var target = Clock.Today().AddDays(ReminderDays);
        var rows = await db.SavedListings.AsNoTracking()
            .Where(s => s.Listing.ApplyBy == target
                && (s.Listing.Status == ListingStatus.Published || s.Listing.Status == ListingStatus.Full)
                && !db.Applications.Any(a => a.ListingId == s.ListingId && a.StudentId == s.StudentId && a.Status != ApplicationStatus.Withdrawn))
            .Select(s => new { s.StudentId, s.Listing.Slug, s.Listing.Title })
            .ToListAsync(ct);
        foreach (var r in rows)
        {
            var link = $"/ilan/{r.Slug}";
            var already = await db.Notifications.AnyAsync(n => n.UserId == r.StudentId && n.Kind == NotificationKind.DeadlineSoon && n.Link == link, ct);
            if (already) continue;
            await notes.AddAsync(r.StudentId, NotificationKind.DeadlineSoon,
                $"Kaydettiğin “{r.Title}” ilanına başvuru için {ReminderDays} gün kaldı.", link, "Son başvuruya 2 gün: " + r.Title);
        }
        if (rows.Count > 0) await db.SaveChangesAsync(ct);
    }

    public static async Task WeeklyDigestAsync(IServiceProvider sp, CancellationToken ct)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        var emails = sp.GetRequiredService<EmailQueue>();
        var site = sp.GetRequiredService<SiteOptions>();
        var now = DateTimeOffset.UtcNow;
        var due = now - DigestEvery;
        var searches = await db.SavedSearches
            .Where(s => s.LastSentAt <= due && db.Users.Any(u => u.Id == s.StudentId && u.WeeklyDigest && u.DeletedAt == null && u.SuspendedAt == null))
            .Take(200).ToListAsync(ct);

        foreach (var group in searches.GroupBy(s => s.StudentId))
        {
            var found = new Dictionary<Guid, Listing>();
            foreach (var s in group)
            {
                var since = s.LastSentAt;
                var q = ListingSearch.Apply(db.Listings.AsNoTracking()
                        .Where(l => (l.Status == ListingStatus.Published || l.Status == ListingStatus.Full) && l.PublishedAt > since),
                    s.Query, s.City, s.Mode, s.Level, s.Pay, s.DepartmentId);
                foreach (var l in await q.OrderByDescending(l => l.PublishedAt).Take(10).ToListAsync(ct)) found.TryAdd(l.Id, l);
                s.LastSentAt = now;
            }

            if (found.Count > 0)
            {
                var user = await db.Users.AsNoTracking().Where(u => u.Id == group.Key)
                    .Select(u => new { u.Email, Contact = u.StudentProfile != null ? u.StudentProfile.ContactEmail : null }).FirstAsync(ct);
                var to = !string.IsNullOrWhiteSpace(user.Contact) ? user.Contact : user.Email;
                var items = string.Join("", found.Values.Take(10).Select(l =>
                    $"<li><a href=\"{WebUtility.HtmlEncode(site.BaseUrl.TrimEnd('/') + "/ilan/" + l.Slug)}\">{WebUtility.HtmlEncode(l.Title)}</a></li>"));
                emails.Add(to, $"Kayıtlı aramana uyan {found.Count} yeni ilan", EmailQueue.Wrap(
                    $"<p>Geçen haftadan bu yana kayıtlı aramalarına uyan yeni ilanlar:</p><ul>{items}</ul>"
                    + "<p style=\"color:#5e6a75;font-size:12px\">Haftalık özeti Kaydettiklerim sayfasından kapatabilirsin.</p>"));
                db.Notifications.Add(new Notification
                {
                    UserId = group.Key,
                    Kind = NotificationKind.NewListings,
                    Text = $"Kayıtlı aramalarına uyan {found.Count} yeni ilan var.",
                    Link = "/ogrenci/kaydettiklerim",
                });
            }
        }
        if (searches.Count > 0) await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Uygun ilan özeti: öğrencinin son özetten bu yana yayınlanan ve eşleştirmenin "Çok uyumlu" bulduğu, henüz başvurmadığı
    /// ilanlar. Saklanan eşleşmelerden okunur (dil modeli çağrılmaz). Yalnızca özeti açan öğrencilere gider.
    /// </summary>
    public static async Task FitDigestAsync(IServiceProvider sp, CancellationToken ct)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        var emails = sp.GetRequiredService<EmailQueue>();
        var site = sp.GetRequiredService<SiteOptions>();
        var version = sp.GetRequiredService<MatchService>().CurrentVersion;
        var now = DateTimeOffset.UtcNow;
        var due = now - DigestEvery;
        var users = await db.Users
            .Where(u => u.FitDigest && u.Role == UserRole.Student && u.DeletedAt == null && u.SuspendedAt == null
                && (u.FitDigestSentAt == null || u.FitDigestSentAt <= due)
                && u.StudentProfile != null && u.StudentProfile.PublishedAt != null)
            .Take(200).ToListAsync(ct);
        foreach (var u in users)
        {
            var since = u.FitDigestSentAt ?? due;
            var found = await db.MatchResults.AsNoTracking()
                .Where(m => m.StudentId == u.Id && m.EngineVersion == version && m.Band == FitScale.VeryGood
                    && m.Listing.Status == ListingStatus.Published && m.Listing.PublishedAt > since
                    && !db.Applications.Any(a => a.ListingId == m.ListingId && a.StudentId == u.Id))
                .OrderByDescending(m => m.Score).Take(10)
                .Select(m => new { m.Listing.Slug, m.Listing.Title }).ToListAsync(ct);
            u.FitDigestSentAt = now;
            if (found.Count == 0) continue;

            var contact = await db.StudentProfiles.AsNoTracking().Where(p => p.UserId == u.Id).Select(p => p.ContactEmail).FirstOrDefaultAsync(ct);
            var to = !string.IsNullOrWhiteSpace(contact) ? contact : u.Email;
            if (!string.IsNullOrWhiteSpace(to))
            {
                var items = string.Join("", found.Select(l =>
                    $"<li><a href=\"{WebUtility.HtmlEncode(site.BaseUrl.TrimEnd('/') + "/ilan/" + l.Slug)}\">{WebUtility.HtmlEncode(l.Title)}</a></li>"));
                emails.Add(to, $"Sana çok uyumlu {found.Count} yeni ilan", EmailQueue.Wrap(
                    $"<p>Geçen haftadan bu yana yayınlanan ve profiline çok uyumlu bulunan ilanlar:</p><ul>{items}</ul>"
                    + "<p>Neden uygun olduklarını ilan sayfasında görebilirsin.</p>"
                    + "<p style=\"color:#5e6a75;font-size:12px\">Bu özeti Kaydettiklerim sayfasından kapatabilirsin.</p>"));
            }
            db.Notifications.Add(new Notification
            {
                UserId = u.Id,
                Kind = NotificationKind.NewListings,
                Text = $"Sana çok uyumlu {found.Count} yeni ilan var.",
                Link = "/ogrenci",
            });
        }
        if (users.Count > 0) await db.SaveChangesAsync(ct);
    }

    public static async Task PruneAsync(IServiceProvider sp, CancellationToken ct)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        var now = DateTimeOffset.UtcNow;
        var callCutoff = now - TimeSpan.FromDays(2);
        await db.LlmCalls.Where(c => c.At < callCutoff).ExecuteDeleteAsync(ct);
        var readCutoff = now - TimeSpan.FromDays(120);
        await db.Notifications.Where(n => n.ReadAt != null && n.ReadAt < readCutoff).ExecuteDeleteAsync(ct);
        var mailCutoff = now - TimeSpan.FromDays(30);
        await db.OutboxEmails.Where(e => (e.SentAt != null && e.SentAt < mailCutoff) || (e.SentAt == null && e.Attempts >= EmailQueue.MaxAttempts && e.CreatedAt < mailCutoff)).ExecuteDeleteAsync(ct);
    }
}
