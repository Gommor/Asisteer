using System.Net;
using Asisteer.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Asisteer.Services;

public sealed record AccountMessage(bool Ok, string Text);

public sealed record AccountConfirmResult(bool Ok, string Text, Guid UserId, UserRole Role);

/// <summary>
/// Hesap e-postası ve şifre sıfırlama. Kayıtta yazılan adres doğrulanmaz; profildeki Doğrula düğmesiyle ya da
/// "Şifremi unuttum" bağlantısına basılınca sahibi kanıtlanmış sayılır. Bağlantılar tek kullanımlıktır ve
/// veritabanında yalnızca jetonun özeti durur (kurumsal rozet doğrulamasıyla aynı tablo, ayrı amaç).
/// </summary>
public sealed class AccountEmailService(
    AppDbContext db,
    IEmailSender mail,
    Microsoft.Extensions.Options.IOptions<EmailOptions> options,
    TimeProvider time,
    ILogger<AccountEmailService> log)
{
    public static readonly TimeSpan ResetLifetime = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan ConfirmLifetime = TimeSpan.FromHours(24);
    public static readonly TimeSpan DeletionLifetime = TimeSpan.FromHours(1);

    /// <summary>Silme onayı istenmeli mi: hesap e-postası doğrulanmışsa (Google hesabında hep doğrulanmış) evet.</summary>
    public static bool DeletionNeedsEmail(User user) =>
        user.AccountEmailConfirmedAt is not null && !string.IsNullOrWhiteSpace(user.Email);

    /// <summary>"Şifremi unuttum" sonrasında her durumda aynı cümle: kimin kayıtlı olduğu bu sayfadan öğrenilemez.</summary>
    public const string ForgotReply =
        "Bu adrese kayıtlı bir hesap varsa e-posta gönderdik. Bağlantı 30 dakika geçerlidir; gelen kutunu ve spam klasörünü kontrol et.";

    private const string SendFailed = "E-posta şu an gönderilemedi. Biraz sonra tekrar dene.";
    private const string GoogleOwned = "Google ile açılan hesabın e-postası Google hesabından gelir; değiştirmek için Google hesabını kullan.";

    private readonly EmailOptions _email = options.Value;

    /// <summary>Şifreli hesapta henüz doğrulanmamış adresi yazar ya da değiştirir.</summary>
    public async Task<AccountMessage> SetUnconfirmedAsync(Guid userId, string? raw, CancellationToken ct = default)
    {
        var user = await ActiveUserAsync(userId, ct);
        if (user is null) return new(false, "Hesap bulunamadı.");
        if (user.GoogleSubject is not null) return new(false, GoogleOwned);
        if (user.AccountEmailConfirmedAt is not null)
            return new(false, "Doğrulanmış adresi değiştirmek için Değiştir düğmesini kullan.");
        if (!AuthService.IsValidEmail(raw)) return new(false, "Geçerli bir e-posta adresi gir.");

        var email = User.NormalizeEmail(raw!);
        if (string.Equals(email, user.Email, StringComparison.Ordinal)) return new(true, "Bu adres zaten kayıtlı.");
        if (await db.Users.AnyAsync(u => u.Id != userId && u.Email == email, ct))
            return new(false, "Bu e-posta başka bir hesapta kullanılıyor.");

        user.Email = email;
        if (!await TrySaveAsync(ct)) return new(false, "Bu e-posta başka bir hesapta kullanılıyor.");
        return new(true, "E-posta adresin kaydedildi. Doğrula düğmesiyle adresini onaylayabilirsin.");
    }

    /// <summary>Kayıtlı ama doğrulanmamış adrese doğrulama bağlantısı gönderir.</summary>
    public async Task<AccountMessage> RequestConfirmAsync(Guid userId, string origin, CancellationToken ct = default)
    {
        var user = await ActiveUserAsync(userId, ct);
        if (user is null) return new(false, "Hesap bulunamadı.");
        if (string.IsNullOrWhiteSpace(user.Email)) return new(false, "Önce bir e-posta adresi yaz ve kaydet.");
        if (user.AccountEmailConfirmedAt is not null) return new(true, "Adresin zaten doğrulanmış.");

        var sent = await SendLinkAsync(user, user.Email, EmailPurpose.AccountEmail, ConfirmLifetime, origin, ct);
        return sent.Ok
            ? new(true, "Doğrulama e-postası gönderildi. Gelen kutundaki düğmeye bas; bağlantı 24 saat geçerlidir. Spam klasörüne de bak.")
            : sent;
    }

    /// <summary>
    /// Doğrulanmış adresi değiştirme: mevcut şifre istenir, bağlantı yeni adrese gider. Bağlantıya basılana kadar
    /// eski adres geçerli kalır; değişince eski adrese bilgi e-postası gider.
    /// </summary>
    public async Task<AccountMessage> RequestChangeAsync(Guid userId, string? raw, string? currentPassword, string origin, CancellationToken ct = default)
    {
        var user = await ActiveUserAsync(userId, ct);
        if (user is null) return new(false, "Hesap bulunamadı.");
        if (user.GoogleSubject is not null) return new(false, GoogleOwned);
        if (user.AccountEmailConfirmedAt is null) return await SetUnconfirmedAsync(userId, raw, ct);
        if (user.PasswordHash is null || !PasswordHasher.Verify(currentPassword ?? "", user.PasswordHash))
            return new(false, "Mevcut şifren hatalı.");
        if (!AuthService.IsValidEmail(raw)) return new(false, "Geçerli bir e-posta adresi gir.");

        var email = User.NormalizeEmail(raw!);
        if (string.Equals(email, user.Email, StringComparison.Ordinal)) return new(false, "Bu zaten hesap e-postan.");
        if (await db.Users.AnyAsync(u => u.Id != userId && u.Email == email && u.AccountEmailConfirmedAt != null, ct))
            return new(false, "Bu e-posta başka bir hesapta kullanılıyor.");

        var sent = await SendLinkAsync(user, email, EmailPurpose.AccountEmail, ConfirmLifetime, origin, ct);
        return sent.Ok
            ? new(true, "Yeni adresine doğrulama e-postası gönderildi. Bağlantıya basana kadar eski adresin geçerli kalır.")
            : sent;
    }

    /// <summary>
    /// Hesap silme onayı: doğrulanmış hesap e-postasına bir saat geçerli, tek kullanımlık bağlantı gider.
    /// Bağlantıya basılıp açılan sayfada düğmeye basılınca hesap silinir; e-posta tarayıcılarının bağlantıyı açması silmez.
    /// </summary>
    public async Task<AccountMessage> RequestDeletionAsync(Guid userId, string origin, CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.DeletedAt == null, ct);
        if (user is null) return new(false, "Hesap bulunamadı.");
        if (!DeletionNeedsEmail(user)) return new(false, "Hesap e-postan doğrulanmamış.");

        var sent = await SendLinkAsync(user, user.Email!, EmailPurpose.AccountDeletion, DeletionLifetime, origin, ct);
        return sent.Ok
            ? new(true, $"Hesabını silmek için onay bağlantısı {MaskEmail(user.Email!)} adresine gönderildi. Bağlantı 1 saat geçerlidir; e-postadaki düğmeye basmadan hesabın silinmez. Spam klasörüne de bak.")
            : sent;
    }

    /// <summary>Silme bağlantısı açıldığında: geçerliyse onay düğmesi gösterilir.</summary>
    public async Task<EmailConfirmVm> InspectDeletionAsync(string? token, CancellationToken ct = default)
    {
        var row = await FindAsync(token, EmailPurpose.AccountDeletion, ct);
        var error = Check(row);
        if (error is null && await ActiveUserAsync(row!.UserId, ct) is null) error = "Hesap bulunamadı.";
        return error is not null ? new EmailConfirmVm { Error = DeletionError(error) } : new EmailConfirmVm { Token = token, Email = row!.Email };
    }

    /// <summary>Silme bağlantısını tüketir ve kimin hesabı olduğunu döner. Silmeyi çağıran yapar.</summary>
    public async Task<AccountConfirmResult> ConsumeDeletionAsync(string? token, CancellationToken ct = default)
    {
        var row = await FindAsync(token, EmailPurpose.AccountDeletion, ct);
        if (Check(row) is string error) return Fail(DeletionError(error));
        var user = await ActiveUserAsync(row!.UserId, ct);
        if (user is null) return Fail("Hesap bulunamadı.");
        var now = time.GetUtcNow();
        await ConsumeAsync(user.Id, EmailPurpose.AccountDeletion, now, ct);
        row.ConsumedAt = now;
        await db.SaveChangesAsync(ct);
        return new(true, "", user.Id, user.Role);
    }

    private static string DeletionError(string _) =>
        "Bağlantı geçersiz, kullanılmış ya da süresi dolmuş. Hesabın silinmedi; silmek istiyorsan profilindeki Hesap bölümünden yeniden iste.";

    /// <summary>"ab***@gmail.com": adresin tamamı ekranda görünmez.</summary>
    public static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 0) return email;
        var name = email[..at];
        return (name.Length <= 2 ? name[..1] : name[..2]) + "***" + email[at..];
    }

    /// <summary>Bağlantı açıldığında: geçerliyse onay düğmesi gösterilir. E-posta tarayıcıları bağlantıyı açsa da adres değişmez.</summary>
    public async Task<EmailConfirmVm> InspectConfirmAsync(string? token, CancellationToken ct = default)
    {
        var row = await FindAsync(token, EmailPurpose.AccountEmail, ct);
        var error = Check(row);
        return error is not null ? new EmailConfirmVm { Error = error } : new EmailConfirmVm { Token = token, Email = row!.Email };
    }

    public async Task<AccountConfirmResult> ConfirmAsync(string? token, CancellationToken ct = default)
    {
        var row = await FindAsync(token, EmailPurpose.AccountEmail, ct);
        if (Check(row) is string error) return Fail(error);

        var user = await ActiveUserAsync(row!.UserId, ct);
        if (user is null) return Fail("Hesap bulunamadı.");
        if (user.GoogleSubject is not null) return Fail(GoogleOwned);
        if (!AuthService.IsValidEmail(row.Email)) return Fail("Bağlantı geçersiz. Profilinden yeni bir doğrulama e-postası iste.");

        var email = User.NormalizeEmail(row.Email);
        var holder = await db.Users.FirstOrDefaultAsync(u => u.Id != user.Id && u.Email == email, ct);
        if (holder is { AccountEmailConfirmedAt: not null }) return Fail("Bu e-posta başka bir hesapta doğrulanmış.");
        // Aynı adresi yalnızca yazmış hesap adresi bırakır: sahibi bu bağlantıyla kanıtlandı.
        if (holder is not null) holder.Email = null;

        var now = time.GetUtcNow();
        var oldEmail = user.AccountEmailConfirmedAt is not null && !string.Equals(user.Email, email, StringComparison.Ordinal) ? user.Email : null;
        await ConsumeAsync(user.Id, EmailPurpose.AccountEmail, now, ct);
        row.ConsumedAt = now;
        if (holder is not null && !await TrySaveAsync(ct)) return Fail("Bu e-posta başka bir hesapta kullanılıyor.");
        user.Email = email;
        user.AccountEmailConfirmedAt = now;
        if (!await TrySaveAsync(ct)) return Fail("Bu e-posta başka bir hesapta kullanılıyor.");

        if (oldEmail is not null)
            await mail.SendAsync(oldEmail, "Asisteer hesap e-postan değiştirildi", ChangedBody(user.Username, email));
        log.LogInformation("Hesap e-postası doğrulandı. Kullanıcı {UserId}", user.Id);
        return new(true, "E-posta adresin doğrulandı.", user.Id, user.Role);
    }

    /// <summary>
    /// "Şifremi unuttum": şifreli hesaba sıfırlama bağlantısı, Google hesabına "Google ile giriş yap" e-postası gider.
    /// Kayıt yoksa hiçbir şey gönderilmez. Çağıran taraf her durumda <see cref="ForgotReply"/> gösterir.
    /// </summary>
    public async Task ForgotAsync(string? raw, string origin, CancellationToken ct = default)
    {
        if (!AuthService.IsValidEmail(raw)) return;
        var email = User.NormalizeEmail(raw!);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email && u.DeletedAt == null && u.SuspendedAt == null, ct);
        if (user is null) return;

        if (user.PasswordHash is null)
        {
            if (user.GoogleSubject is not null && !await RecentlySentAsync(user.Id, EmailPurpose.PasswordReset, ct))
            {
                await RecordAsync(user.Id, email, EmailPurpose.PasswordReset, ct);
                await mail.SendAsync(email, "Asisteer girişin", GoogleOnlyBody(user.Username, origin));
            }
            return;
        }

        var sent = await SendLinkAsync(user, email, EmailPurpose.PasswordReset, ResetLifetime, origin, ct);
        if (!sent.Ok) log.LogWarning("Şifre sıfırlama e-postası gönderilmedi. Kullanıcı {UserId}: {Reason}", user.Id, sent.Text);
    }

    public async Task<(string? Error, string? Username)> InspectResetAsync(string? token, CancellationToken ct = default)
    {
        var row = await FindAsync(token, EmailPurpose.PasswordReset, ct);
        if (Check(row) is string error) return (ResetError(error), null);
        var user = await ActiveUserAsync(row!.UserId, ct);
        return user is null || user.PasswordHash is null ? (ResetError(null), null) : (null, user.Username);
    }

    /// <summary>Yeni şifreyi yazar, bütün oturumları kapatır, adresi doğrulanmış sayar ve bilgi e-postası gönderir.</summary>
    public async Task<AccountMessage> ResetPasswordAsync(string? token, string? password, CancellationToken ct = default)
    {
        var row = await FindAsync(token, EmailPurpose.PasswordReset, ct);
        if (Check(row) is string error) return new(false, ResetError(error));

        var user = await ActiveUserAsync(row!.UserId, ct);
        if (user is null || user.PasswordHash is null) return new(false, ResetError(null));
        if (AuthService.NewPasswordError(user.Username, password, user.Email) is string passwordError) return new(false, passwordError);

        var now = time.GetUtcNow();
        await ConsumeAsync(user.Id, EmailPurpose.PasswordReset, now, ct);
        row.ConsumedAt = now;
        user.PasswordHash = PasswordHasher.Hash(password!);
        user.SecurityStamp = NewStamp();
        user.FailedLogins = 0;
        user.LockedUntil = null;
        if (string.Equals(user.Email, row.Email, StringComparison.Ordinal)) user.AccountEmailConfirmedAt ??= now;
        await db.SaveChangesAsync(ct);

        await mail.SendAsync(user.Email, "Asisteer şifren değiştirildi", PasswordChangedBody(user.Username));
        log.LogInformation("Şifre sıfırlandı. Kullanıcı {UserId}", user.Id);
        return new(true, "Şifren değiştirildi. Yeni şifrenle giriş yap. Açık olan diğer oturumların kapatıldı.");
    }

    public static string NewStamp() => Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16));

    private async Task<AccountMessage> SendLinkAsync(User user, string email, EmailPurpose purpose, TimeSpan lifetime, string origin, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var since = now - TimeSpan.FromHours(24);
        var recent = await db.EmailVerifications.AsNoTracking()
            .Where(x => x.UserId == user.Id && x.Purpose == purpose && x.CreatedAt >= since)
            .Select(x => x.CreatedAt)
            .ToListAsync(ct);
        if (EmailVerificationRules.SendBlockReason(now, recent) is string block) return new(false, block);

        if (!_email.IsConfigured)
        {
            log.LogWarning("E-posta anahtarı yok; {Purpose} bağlantısı gönderilemedi. Kullanıcı {UserId}", purpose, user.Id);
            return new(false, SendFailed);
        }

        var token = EmailVerificationTokens.Create();
        if (!EmailVerificationTokens.TryHash(token, out var hash)) return new(false, SendFailed);

        await ConsumeAsync(user.Id, purpose, now, ct);
        var row = new EmailVerification
        {
            UserId = user.Id,
            Purpose = purpose,
            Email = email,
            TokenHash = hash,
            CreatedAt = now,
            ExpiresAt = now + lifetime,
        };
        db.EmailVerifications.Add(row);
        await db.SaveChangesAsync(ct);

        var (path, subject, body) = purpose switch
        {
            EmailPurpose.PasswordReset => ("/sifre-sifirla?t=", "Asisteer şifre sıfırlama", (Func<string, string>)(url => ResetBody(user.Username, url))),
            EmailPurpose.AccountDeletion => ("/hesap/sil/onay?t=", "Asisteer hesabını silme onayı", url => DeletionBody(user.Username, url)),
            _ => ("/hesap/eposta/onay?t=", "Asisteer e-posta doğrulama", url => ConfirmBody(email, url)),
        };
        var link = origin.TrimEnd('/') + path + token;
        if (!await mail.SendAsync(email, subject, body(link)))
        {
            db.EmailVerifications.Remove(row);
            await db.SaveChangesAsync(ct);
            return new(false, SendFailed);
        }
        return new(true, "");
    }

    private async Task<bool> RecentlySentAsync(Guid userId, EmailPurpose purpose, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var since = now - TimeSpan.FromHours(24);
        var recent = await db.EmailVerifications.AsNoTracking()
            .Where(x => x.UserId == userId && x.Purpose == purpose && x.CreatedAt >= since)
            .Select(x => x.CreatedAt).ToListAsync(ct);
        return EmailVerificationRules.SendBlockReason(now, recent) is not null;
    }

    /// <summary>Bağlantısız gönderimi de hız sınırına saymak için kullanılmış bir satır yazar.</summary>
    private async Task RecordAsync(Guid userId, string email, EmailPurpose purpose, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        if (!EmailVerificationTokens.TryHash(EmailVerificationTokens.Create(), out var hash)) return;
        db.EmailVerifications.Add(new EmailVerification
        {
            UserId = userId, Purpose = purpose, Email = email, TokenHash = hash,
            CreatedAt = now, ExpiresAt = now, ConsumedAt = now,
        });
        await db.SaveChangesAsync(ct);
    }

    private async Task ConsumeAsync(Guid userId, EmailPurpose purpose, DateTimeOffset now, CancellationToken ct)
    {
        var pending = await db.EmailVerifications
            .Where(x => x.UserId == userId && x.Purpose == purpose && x.ConsumedAt == null)
            .ToListAsync(ct);
        foreach (var old in pending) old.ConsumedAt = now;
    }

    private async Task<EmailVerification?> FindAsync(string? token, EmailPurpose purpose, CancellationToken ct)
    {
        if (!EmailVerificationTokens.TryHash(token, out var hash)) return null;
        return await db.EmailVerifications.FirstOrDefaultAsync(x => x.TokenHash == hash && x.Purpose == purpose, ct);
    }

    private string? Check(EmailVerification? row)
    {
        if (row is null) return EmailVerificationRules.ConfirmMessage(ConfirmOutcome.Mismatch);
        var outcome = EmailVerificationRules.Decide(true, row.ExpiresAt, row.ConsumedAt, time.GetUtcNow());
        return outcome == ConfirmOutcome.Ok ? null : EmailVerificationRules.ConfirmMessage(outcome);
    }

    private static string ResetError(string? _) =>
        "Bağlantı geçersiz, kullanılmış ya da süresi dolmuş. Giriş sayfasındaki \"Şifremi unuttum\" ile yeni bir bağlantı iste.";

    private Task<User?> ActiveUserAsync(Guid userId, CancellationToken ct) =>
        db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.SuspendedAt == null && u.DeletedAt == null, ct);

    private async Task<bool> TrySaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
    }

    private static AccountConfirmResult Fail(string text) => new(false, text, Guid.Empty, UserRole.Student);

    private static string Wrap(string inner) => $"""
        <div style="font-family:Segoe UI,Arial,sans-serif;color:#10324a;line-height:1.5">
        {inner}
        </div>
        """;

    private static string Button(string url, string label)
    {
        var safe = WebUtility.HtmlEncode(url);
        return $"""
            <p><a href="{safe}" style="display:inline-block;background:#14506e;color:#ffffff;text-decoration:none;padding:10px 16px;border-radius:10px;font-weight:600">{label}</a></p>
            <p>Düğme açılmazsa bu adresi tarayıcına yapıştır:</p>
            <p style="word-break:break-all">{safe}</p>
            """;
    }

    private static string ResetBody(string username, string url) => Wrap($"""
        <p>Merhaba {WebUtility.HtmlEncode(username)},</p>
        <p>Asisteer hesabın için şifre sıfırlama istendi. Yeni şifreni belirlemek için düğmeye bas.</p>
        {Button(url, "Yeni şifre belirle")}
        <p>Bağlantı 30 dakika geçerlidir ve bir kez kullanılabilir. İsteyen sen değilsen bu iletiyi yok say; şifren değişmez.</p>
        """);

    private static string DeletionBody(string username, string url) => Wrap($"""
        <p>Merhaba {WebUtility.HtmlEncode(username)},</p>
        <p>Asisteer hesabının silinmesi istendi. Silmeyi onaylamak için düğmeye bas; açılan sayfada son bir kez onay istenecek.</p>
        {Button(url, "Hesabımı silmeyi onayla")}
        <p>Silinince profilin, CV'n, başvuru gerekçelerin ve iletişim bilgilerin kalıcı olarak silinir; bu işlem geri alınamaz.</p>
        <p>Bağlantı 1 saat geçerlidir ve bir kez kullanılabilir. İsteyen sen değilsen bu iletiyi yok say; hesabın silinmez. Hesabına başkası girmiş olabilir diye düşünüyorsan şifreni değiştir.</p>
        """);

    private static string ConfirmBody(string email, string url) => Wrap($"""
        <p>Merhaba,</p>
        <p><strong>{WebUtility.HtmlEncode(email)}</strong> adresini Asisteer hesap e-postan olarak doğrulamak için düğmeye bas. Şifre sıfırlama ve bildirimler bu adrese gelir.</p>
        {Button(url, "E-postamı doğrula")}
        <p>Bağlantı 24 saat geçerlidir. İsteyen sen değilsen bu iletiyi yok say.</p>
        """);

    private static string GoogleOnlyBody(string username, string origin) => Wrap($"""
        <p>Merhaba {WebUtility.HtmlEncode(username)},</p>
        <p>Asisteer hesabın Google ile açıldığı için şifresi yok. Giriş sayfasında <strong>Google ile devam et</strong> düğmesini kullan.</p>
        <p><a href="{WebUtility.HtmlEncode(origin.TrimEnd('/') + "/giris")}">Giriş sayfasına git</a></p>
        <p>Google şifreni unuttuysan Google'ın kendi şifre kurtarma sayfasını kullanabilirsin.</p>
        """);

    private static string PasswordChangedBody(string username) => Wrap($"""
        <p>Merhaba {WebUtility.HtmlEncode(username)},</p>
        <p>Asisteer hesabının şifresi az önce değiştirildi ve açık olan oturumların kapatıldı.</p>
        <p>Bunu sen yapmadıysan hemen giriş sayfasındaki "Şifremi unuttum" ile şifreni yeniden belirle.</p>
        """);

    private static string ChangedBody(string username, string newEmail) => Wrap($"""
        <p>Merhaba {WebUtility.HtmlEncode(username)},</p>
        <p>Asisteer hesap e-postan <strong>{WebUtility.HtmlEncode(newEmail)}</strong> olarak değiştirildi. Bundan sonra bildirimler ve şifre sıfırlama o adrese gider.</p>
        <p>Bunu sen yapmadıysan hemen şifreni değiştir.</p>
        """);
}
