using System.Net;
using Asisteer.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Asisteer.Services;

public sealed record VerificationMessage(bool Ok, string Text);

public sealed class EmailConfirmVm
{
    public string? Token { get; init; }
    public string? Email { get; init; }
    public string? Error { get; init; }
    public bool CanConfirm => Token is not null && Error is null;
}

public sealed record EmailConfirmResult(bool Ok, string Text, Guid UserId, UserRole Role);

/// <summary>
/// Kurumsal adrese tek kullanımlık doğrulama e-postası gönderir ve bağlantı onaylanınca rozeti yazar.
/// Giriş hesabının e-postasına ve şifresine dokunmaz.
/// </summary>
public sealed class EmailVerificationService(
    AppDbContext db,
    IEmailSender mail,
    Microsoft.Extensions.Options.IOptions<EmailOptions> options,
    TimeProvider time,
    ILogger<EmailVerificationService> log)
{
    private readonly EmailOptions _email = options.Value;

    public async Task<VerificationMessage> RequestAsync(Guid userId, string? rawEmail, string origin, CancellationToken ct = default)
    {
        if (!InstitutionalEmail.TryAccept(rawEmail, out var email, out var error))
            return new VerificationMessage(false, error ?? InstitutionalEmail.RejectMessage);

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.SuspendedAt == null, ct);
        if (user is null) return new VerificationMessage(false, "Hesap bulunamadı.");

        if (string.Equals(user.VerifiedEmail, email, StringComparison.Ordinal) && user.EmailVerifiedAt is not null)
            return new VerificationMessage(true, "Bu adres zaten onaylı. Mavi rozet profilinde görünür.");

        var taken = await db.Users.AsNoTracking().AnyAsync(u => u.Id != userId && u.VerifiedEmail == email, ct);
        if (taken) return new VerificationMessage(false, "Bu adres başka bir hesapta doğrulanmış.");

        var now = time.GetUtcNow();
        var since = now - TimeSpan.FromHours(24);
        var recent = await db.EmailVerifications.AsNoTracking()
            .Where(x => x.UserId == userId && x.Purpose == EmailPurpose.Institutional && x.CreatedAt >= since)
            .Select(x => x.CreatedAt)
            .ToListAsync(ct);
        var block = EmailVerificationRules.SendBlockReason(now, recent);
        if (block is not null) return new VerificationMessage(false, block);

        if (!_email.IsConfigured)
        {
            log.LogWarning("Doğrulama e-postası gönderilemedi; e-posta anahtarı yok. Kullanıcı {UserId}", userId);
            return new VerificationMessage(false, "Doğrulama e-postası şu an gönderilemedi. Biraz sonra tekrar dene.");
        }

        var token = EmailVerificationTokens.Create();
        if (!EmailVerificationTokens.TryHash(token, out var hash))
            return new VerificationMessage(false, "Doğrulama e-postası şu an gönderilemedi. Biraz sonra tekrar dene.");

        var pending = await db.EmailVerifications
            .Where(x => x.UserId == userId && x.Purpose == EmailPurpose.Institutional && x.ConsumedAt == null).ToListAsync(ct);
        foreach (var old in pending) old.ConsumedAt = now;

        var row = new EmailVerification
        {
            UserId = userId,
            Purpose = EmailPurpose.Institutional,
            Email = email,
            TokenHash = hash,
            CreatedAt = now,
            ExpiresAt = now + EmailVerificationRules.TokenLifetime,
        };
        db.EmailVerifications.Add(row);
        await db.SaveChangesAsync(ct);

        var url = origin.TrimEnd('/') + "/dogrula/eposta?t=" + token;
        var sent = await mail.SendAsync(email, "Asisteer e-posta doğrulama", Body(email, url));
        if (!sent)
        {
            db.EmailVerifications.Remove(row);
            await db.SaveChangesAsync(ct);
            log.LogWarning("Doğrulama e-postası gönderilemedi. Kullanıcı {UserId}, alan adı {Domain}", userId, DomainOf(email));
            return new VerificationMessage(false, "Doğrulama e-postası şu an gönderilemedi. Biraz sonra tekrar dene.");
        }

        log.LogInformation("Doğrulama e-postası gönderildi. Kullanıcı {UserId}, alan adı {Domain}", userId, DomainOf(email));
        return new VerificationMessage(true, "Doğrulama e-postası gönderildi. Gelen kutundaki düğmeye bas. İleti 24 saat geçerlidir. Spam klasörüne de bak.");
    }

    public async Task<EmailConfirmVm> InspectAsync(string? token, CancellationToken ct = default)
    {
        var row = await FindAsync(token, ct);
        if (row is null)
            return new EmailConfirmVm { Error = EmailVerificationRules.ConfirmMessage(ConfirmOutcome.Mismatch) };

        var outcome = EmailVerificationRules.Decide(true, row.ExpiresAt, row.ConsumedAt, time.GetUtcNow());
        if (outcome != ConfirmOutcome.Ok)
            return new EmailConfirmVm { Error = EmailVerificationRules.ConfirmMessage(outcome) };

        return new EmailConfirmVm { Token = token, Email = row.Email };
    }

    public async Task<EmailConfirmResult> ConfirmAsync(string? token, CancellationToken ct = default)
    {
        var row = await FindAsync(token, ct);
        if (row is null)
            return Fail(EmailVerificationRules.ConfirmMessage(ConfirmOutcome.Mismatch));

        var outcome = EmailVerificationRules.Decide(true, row.ExpiresAt, row.ConsumedAt, time.GetUtcNow());
        if (outcome != ConfirmOutcome.Ok)
            return Fail(EmailVerificationRules.ConfirmMessage(outcome));

        if (!InstitutionalEmail.TryAccept(row.Email, out var email, out _))
            return Fail(InstitutionalEmail.RejectMessage);

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == row.UserId, ct);
        if (user is null) return Fail("Hesap bulunamadı.");

        var taken = await db.Users.AnyAsync(u => u.Id != user.Id && u.VerifiedEmail == email, ct);
        if (taken) return Fail("Bu adres başka bir hesapta doğrulanmış.");

        var now = time.GetUtcNow();
        var others = await db.EmailVerifications
            .Where(x => x.UserId == user.Id && x.Purpose == EmailPurpose.Institutional && x.ConsumedAt == null && x.Id != row.Id).ToListAsync(ct);
        foreach (var other in others) other.ConsumedAt = now;
        row.ConsumedAt = now;
        user.VerifiedEmail = email;
        user.EmailVerifiedAt = now;

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return Fail("Bu adres başka bir hesapta doğrulanmış.");
        }

        log.LogInformation("Kurumsal e-posta doğrulandı. Kullanıcı {UserId}, alan adı {Domain}", user.Id, DomainOf(email));
        return new EmailConfirmResult(true, "Kurumsal e-postan onaylandı. Profilinde mavi rozet görünür.", user.Id, user.Role);
    }

    private async Task<EmailVerification?> FindAsync(string? token, CancellationToken ct)
    {
        if (!EmailVerificationTokens.TryHash(token, out var hash)) return null;
        return await db.EmailVerifications.FirstOrDefaultAsync(x => x.TokenHash == hash && x.Purpose == EmailPurpose.Institutional, ct);
    }

    private static EmailConfirmResult Fail(string text) => new(false, text, Guid.Empty, UserRole.Student);

    private static string DomainOf(string email)
    {
        var at = email.LastIndexOf('@');
        return at < 0 ? "" : email[(at + 1)..];
    }

    private static string Body(string email, string url)
    {
        var safeEmail = WebUtility.HtmlEncode(email);
        var safeUrl = WebUtility.HtmlEncode(url);
        return $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;color:#10324a;line-height:1.5">
              <p>Merhaba,</p>
              <p>Asisteer hesabın için <strong>{safeEmail}</strong> adresini doğrulamak üzere bu iletiyi gönderdik. Giriş yöntemin değişmez; onay yalnızca profilindeki rozet içindir.</p>
              <p><a href="{safeUrl}" style="display:inline-block;background:#14506e;color:#ffffff;text-decoration:none;padding:10px 16px;border-radius:10px;font-weight:600">E-postamı doğrula</a></p>
              <p>Düğme açılmazsa bu adresi tarayıcına yapıştır:</p>
              <p style="word-break:break-all">{safeUrl}</p>
              <p>Bağlantı 24 saat geçerlidir. İstekte bulunan sen değilsen bu iletiyi yok say.</p>
            </div>
            """;
    }
}
