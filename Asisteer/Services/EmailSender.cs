using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Asisteer.Services;

public class EmailOptions
{
    public string? SendGridApiKey { get; set; }
    public string FromAddress { get; set; } = "bildirim@asisteer.com";
    public string FromName { get; set; } = "Asisteer";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(SendGridApiKey);
}

public interface IEmailSender
{
    /// <summary>Gönderilirse true. Anahtar yoksa ya da SendGrid reddederse false döner.</summary>
    Task<bool> SendAsync(string? to, string subject, string htmlBody);
}

/// <summary>SendGrid v3 mail/send. Anahtar boşsa mektup gönderilmez.</summary>
public class SendGridEmailSender(HttpClient http, Microsoft.Extensions.Options.IOptions<EmailOptions> options, ILogger<SendGridEmailSender> log) : IEmailSender
{
    private readonly EmailOptions _o = options.Value;

    public async Task<bool> SendAsync(string? to, string subject, string htmlBody)
    {
        if (string.IsNullOrWhiteSpace(to) || !to.Contains('@'))
        {
            log.LogWarning("Alıcı adresi yok; e-posta gönderilmedi. Konu: {Subject}", subject);
            return false;
        }
        if (!_o.IsConfigured)
        {
            log.LogWarning("SendGrid anahtarı yok; e-posta gönderilmedi. Konu: {Subject}", subject);
            return false;
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.sendgrid.com/v3/mail/send")
            {
                Content = JsonContent.Create(new
                {
                    personalizations = new[] { new { to = new[] { new { email = to } } } },
                    from = new { email = _o.FromAddress, name = _o.FromName },
                    subject,
                    content = new[] { new { type = "text/html", value = htmlBody } },
                    // Bağlantı olduğu gibi kalsın; SendGrid adresi kendi yönlendirmesiyle değiştirmesin.
                    tracking_settings = new { click_tracking = new { enable = false, enable_text = false } },
                }),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _o.SendGridApiKey);

            using var response = await http.SendAsync(request);
            if (response.IsSuccessStatusCode)
            {
                log.LogInformation("E-posta gönderildi. Konu: {Subject}", subject);
                return true;
            }

            var detail = await response.Content.ReadAsStringAsync();
            log.LogError("SendGrid {Status} döndü. Konu: {Subject}. {Detail}", (int)response.StatusCode, subject, detail);
            return false;
        }
        catch (Exception ex)
        {
            log.LogError(ex, "E-posta gönderilemedi. Konu: {Subject}", subject);
            return false;
        }
    }
}
