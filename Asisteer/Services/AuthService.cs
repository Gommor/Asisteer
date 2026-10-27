using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Asisteer.Data;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Services;

public record LoginRequestResult(bool Ok, string? Error, string? Link, bool EmailSent);

public class AuthService(AppDbContext db, IEmailSender mail, ILogger<AuthService> log)
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromMinutes(20);
    private const int MaxRequestsPerHour = 5;

    public static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 254) return false;
        try
        {
            var addr = new MailAddress(email.Trim());
            return addr.Address.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase)
                && addr.Host.Contains('.');
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    /// <summary>Giriş bağlantısı üretir ve e-postayla yollar. Rol yalnızca yeni kullanıcıda kullanılır.</summary>
    public async Task<LoginRequestResult> RequestLoginAsync(string email, UserRole? role, string origin, string? returnUrl)
    {
        if (!IsValidEmail(email)) return new(false, "Geçerli bir e-posta adresi gir.", null, false);
        var normalized = User.NormalizeEmail(email);

        var since = DateTimeOffset.UtcNow.AddHours(-1);
        var recent = await db.LoginTokens.CountAsync(t => t.Email == normalized && t.CreatedAt > since);
        if (recent >= MaxRequestsPerHour)
            return new(false, "Bu adres için çok fazla giriş bağlantısı istendi. Biraz sonra yeniden dene.", null, false);

        var existing = await db.Users.AnyAsync(u => u.Email == normalized);
        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        db.LoginTokens.Add(new LoginToken
        {
            Email = normalized,
            Role = existing ? null : role ?? UserRole.Student,
            TokenHash = Hash(token),
            ExpiresAt = DateTimeOffset.UtcNow.Add(TokenLifetime),
        });
        await db.SaveChangesAsync();

        var link = $"{origin}/giris/dogrula?token={Uri.EscapeDataString(token)}";
        if (!string.IsNullOrEmpty(returnUrl)) link += $"&returnUrl={Uri.EscapeDataString(returnUrl)}";

        var body = $"""
            <p>Merhaba,</p>
            <p>Asisteer'e giriş yapmak için aşağıdaki bağlantıya tıkla. Bağlantı 20 dakika geçerli ve yalnızca bir kez kullanılabilir.</p>
            <p><a href="{WebUtility.HtmlEncode(link)}">Asisteer'e giriş yap</a></p>
            <p>Bu isteği sen yapmadıysan bu e-postayı yok sayabilirsin.</p>
            """;
        var sent = await mail.SendAsync(normalized, "Asisteer giriş bağlantın", body);
        log.LogInformation("Giriş bağlantısı oluşturuldu: {Email}", normalized);
        return new(true, null, link, sent);
    }

    /// <summary>Anahtarı doğrular, kullanıcıyı bulur ya da oluşturur. Geçersizse null.</summary>
    public async Task<User?> ConsumeAsync(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        var hash = Hash(token);
        var now = DateTimeOffset.UtcNow;

        var lt = await db.LoginTokens.FirstOrDefaultAsync(t => t.TokenHash == hash);
        if (lt is null || lt.UsedAt is not null || lt.ExpiresAt < now) return null;

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == lt.Email);
        if (user is null)
        {
            user = new User
            {
                Email = lt.Email,
                Role = lt.Role ?? UserRole.Student,
                KvkkConsentAt = lt.CreatedAt,
            };
            db.Users.Add(user);
        }
        if (user.SuspendedAt is not null) return null;

        lt.UsedAt = now;
        await db.SaveChangesAsync();
        return user;
    }
}
