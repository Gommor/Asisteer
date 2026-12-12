using System.Net;
using Asisteer.Data;

namespace Asisteer.Services;

/// <summary>
/// Bilgilendirme e-postaları kuyruğa yazılır, arka plan işi gönderir. Sayfa SendGrid'i beklemez; hata olursa
/// artan aralıklarla 5 kez yeniden denenir. Hesap güvenliği e-postaları (doğrulama, şifre sıfırlama) kuyruğa
/// girmez, kullanıcı sonucu hemen görsün diye doğrudan gönderilir.
/// </summary>
public sealed class EmailQueue(AppDbContext db)
{
    public const int MaxAttempts = 5;

    /// <summary>Kuyruğa ekler; kaydetmeyi çağıran yapar. Adres yoksa hiçbir şey eklemez.</summary>
    public void Add(string? to, string subject, string html)
    {
        if (string.IsNullOrWhiteSpace(to) || !to.Contains('@')) return;
        db.OutboxEmails.Add(new OutboxEmail
        {
            To = to.Trim(),
            Subject = subject.Length > 300 ? subject[..300] : subject,
            Html = html,
        });
    }

    /// <summary>Hata sonrası bir sonraki deneme: 1, 4, 9, 16 dakika.</summary>
    public static TimeSpan Backoff(int attempts) => TimeSpan.FromMinutes(Math.Max(1, attempts * attempts));

    public const string Footer =
        "<p style=\"color:#5e6a75;font-size:12px\">Bu e-postaları almak istemiyorsan Asisteer'de Bildirimler ve hesap sayfasından kapatabilirsin.</p>";

    public static string Wrap(string inner) =>
        "<div style=\"font-family:Segoe UI,Arial,sans-serif;color:#10324a;line-height:1.5\">" + inner + "</div>";

    public static string Link(string origin, string path, string label) =>
        $"<p><a href=\"{WebUtility.HtmlEncode(origin.TrimEnd('/') + path)}\">{WebUtility.HtmlEncode(label)}</a></p>";
}
