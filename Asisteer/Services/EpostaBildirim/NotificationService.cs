using System.Net;
using Asisteer.Data;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Services;

/// <summary>
/// Site içi bildirim yazar; kullanıcı e-posta bildirimlerini açık tuttuysa aynı metni kuyruğa da ekler.
/// Kaydetmeyi çağıran yapar, böylece bildirim ve asıl değişiklik tek işlemde yazılır.
/// </summary>
public sealed class NotificationService(AppDbContext db, EmailQueue emails, SiteOptions site)
{
    public const int MaxText = 300;

    public async Task AddAsync(Guid userId, NotificationKind kind, string text, string link, string? emailSubject = null)
    {
        if (text.Length > MaxText) text = text[..(MaxText - 1)] + "…";
        db.Notifications.Add(new Notification { UserId = userId, Kind = kind, Text = text, Link = SafeLink(link) });
        if (emailSubject is null) return;

        var user = await db.Users.AsNoTracking()
            .Where(u => u.Id == userId && u.DeletedAt == null && u.SuspendedAt == null)
            .Select(u => new { u.NotifyByEmail, u.Email, Contact = u.StudentProfile != null ? u.StudentProfile.ContactEmail : null })
            .FirstOrDefaultAsync();
        if (user is null || !user.NotifyByEmail) return;
        var to = !string.IsNullOrWhiteSpace(user.Contact) ? user.Contact : user.Email;
        emails.Add(to, emailSubject, EmailQueue.Wrap(
            $"<p>{WebUtility.HtmlEncode(text)}</p>" + EmailQueue.Link(site.BaseUrl, link, "Asisteer'de aç") + EmailQueue.Footer));
    }

    /// <summary>Bildirim bağlantısı yalnızca sitenin kendi yolu olabilir.</summary>
    public static string SafeLink(string link) =>
        link.StartsWith('/') && !link.StartsWith("//", StringComparison.Ordinal) && !link.Contains('\\') && link.Length <= 300 ? link : "/";
}

/// <summary>E-postalardaki bağlantılar için sitenin adresi. Ayar yoksa yerel geliştirme adresi.</summary>
public sealed class SiteOptions
{
    public string BaseUrl { get; set; } = "http://localhost:5019";
}
