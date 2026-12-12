using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;
using Asisteer.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Asisteer.Services;

public sealed class AuthSettings
{
    public const string ExternalScheme = "External";

    /// <summary>Oturum çerezindeki güvenlik damgası. Şifre değişince veritabanındaki damga yenilenir, eski çerez reddedilir.</summary>
    public const string StampClaim = "asisteer:stamp";
    public bool GoogleEnabled { get; init; }
    public bool OrcidEnabled { get; init; }
}

public record AuthResult(User? User, string? Error, bool NeedsSignup = false)
{
    public bool Ok => User is not null;
}

public partial class AuthService(AppDbContext db)
{
    private static readonly string DummyHash = PasswordHasher.Hash("asisteer-zaman-dengeleme");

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

    public static bool TryNormalizeUsername(string? raw, out string username, out string? error)
    {
        username = (raw ?? "").Trim().ToLowerInvariant();
        if (username.Length is < 3 or > 24 || !UsernameRegex().IsMatch(username))
        {
            error = "Kullanıcı adı 3-24 karakter olmalı; yalnızca İngilizce harf, rakam ve alt çizgi.";
            username = "";
            return false;
        }
        error = null;
        return true;
    }

    /// <summary>Yeni şifre kuralı: 8-72 karakter, kullanıcı adıyla aynı değil. Uygunsa null.</summary>
    public static string? NewPasswordError(string? username, string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length is < 8 or > 72)
            return "Şifre 8-72 karakter olmalı.";
        if (!string.IsNullOrEmpty(username) && password.Equals(username, StringComparison.OrdinalIgnoreCase))
            return "Şifre kullanıcı adınla aynı olmasın.";
        return null;
    }

    /// <summary>
    /// Kullanıcı adı, e-posta ve şifreyle kayıt. E-posta kayıtta doğrulanmaz; "Şifremi unuttum" ya da profildeki
    /// Doğrula düğmesiyle gelen bağlantıya basılınca doğrulanmış sayılır.
    /// </summary>
    public async Task<AuthResult> RegisterPasswordAsync(string? rawUsername, string? rawEmail, string? password, UserRole role)
    {
        if (!Enum.IsDefined(role)) return new(null, "Hesap türünü seç.");
        if (!TryNormalizeUsername(rawUsername, out var username, out var nameError)) return new(null, nameError);
        if (!IsValidEmail(rawEmail)) return new(null, "Geçerli bir e-posta adresi gir.");
        var email = User.NormalizeEmail(rawEmail!);
        if (NewPasswordError(username, password) is string passwordError) return new(null, passwordError);
        if (await db.Users.AnyAsync(u => u.Username == username))
            return new(null, "Bu kullanıcı adı kullanılıyor. Başka bir ad dene.");
        if (await db.Users.AnyAsync(u => u.Email == email))
            return new(null, "Bu e-posta başka bir hesapta kullanılıyor. Hesabın varsa giriş yap ya da şifreni sıfırla.");

        var user = new User
        {
            Username = username,
            Email = email,
            PasswordHash = PasswordHasher.Hash(password!),
            Role = role,
            KvkkConsentAt = DateTimeOffset.UtcNow,
        };
        db.Users.Add(user);
        return await SaveNewUserAsync(user);
    }

    public async Task<AuthResult> LoginPasswordAsync(string? rawUsername, string? password)
    {
        const string wrong = "Kullanıcı adı ya da şifre hatalı.";
        if (!TryNormalizeUsername(rawUsername, out var username, out _))
            return new(null, wrong);

        var now = DateTimeOffset.UtcNow;
        var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username && u.DeletedAt == null);
        if (user is not null && LoginLockout.IsLocked(user.LockedUntil, now))
            return new(null, LoginLockout.LockedMessage);

        var hash = user?.PasswordHash ?? DummyHash;
        var matches = PasswordHasher.Verify(password ?? "", hash);
        if (user is null || user.PasswordHash is null || !matches)
        {
            if (user is { PasswordHash: null, GoogleSubject: not null })
                return new(null, "Bu hesap Google ile açıldı. Google ile giriş yap.");
            if (user is { PasswordHash: not null })
            {
                (user.FailedLogins, user.LockedUntil) = LoginLockout.AfterFailure(user.FailedLogins, now);
                await db.SaveChangesAsync();
                if (user.LockedUntil is not null) return new(null, LoginLockout.LockedMessage);
            }
            return new(null, wrong);
        }
        if (user.SuspendedAt is not null) return new(null, "Bu hesap askıya alınmış.");
        if (user.FailedLogins != 0 || user.LockedUntil is not null)
        {
            user.FailedLogins = 0;
            user.LockedUntil = null;
            await db.SaveChangesAsync();
        }
        return new(user, null);
    }

    /// <summary>Google dönüşündeki kimlikle kullanıcıyı bulur ya da kayıt sayfasından geldiyse oluşturur.</summary>
    public async Task<AuthResult> CompleteGoogleAsync(string? subject, string? email, bool emailVerified, bool signup, UserRole role)
    {
        subject = subject?.Trim() ?? "";
        if (subject.Length is < 1 or > 128) return new(null, "Google kimliği alınamadı. Yeniden dene.");
        if (!emailVerified || !IsValidEmail(email))
            return new(null, "Google e-posta adresini paylaşmadan ve doğrulamadan hesap açılamaz.");
        var normalized = User.NormalizeEmail(email!);

        var now = DateTimeOffset.UtcNow;

        var bySubject = await db.Users.FirstOrDefaultAsync(u => u.GoogleSubject == subject);
        if (bySubject is not null)
        {
            if (bySubject.SuspendedAt is not null) return new(null, "Bu hesap askıya alınmış.");
            if (!string.Equals(bySubject.Email, normalized, StringComparison.Ordinal))
            {
                // Google adresin sahibini doğruladı. Aynı adresi yalnızca yazmış (doğrulamamış) başka hesap adresi bırakır.
                var holder = await db.Users.FirstOrDefaultAsync(u => u.Id != bySubject.Id && u.Email == normalized);
                if (holder is null || holder.AccountEmailConfirmedAt is null)
                {
                    if (holder is not null) holder.Email = null;
                    bySubject.Email = normalized;
                }
            }
            bySubject.AccountEmailConfirmedAt ??= now;
            await db.SaveChangesAsync();
            return new(bySubject, null);
        }

        var byEmail = await db.Users.FirstOrDefaultAsync(u => u.Email == normalized);
        if (byEmail is not null)
        {
            if (byEmail.GoogleSubject is not null && byEmail.GoogleSubject != subject)
                return new(null, "Bu e-posta başka bir hesaba bağlı.");
            if (byEmail.SuspendedAt is not null) return new(null, "Bu hesap askıya alınmış.");

            if (GoogleLink.CanLinkByEmail(byEmail.AccountEmailConfirmedAt))
            {
                byEmail.GoogleSubject = subject;
                await db.SaveChangesAsync();
                return new(byEmail, null);
            }

            // Adres şifreli bir hesapta yazılı ama doğrulanmamış: hesaba Google ile bağlanmak, adresi yazan herkese
            // o adresin sahibinin hesabını devretmek olurdu. Girişte bağlanmaz; kayıtta adres yeni hesaba geçer.
            if (!signup) return new(null, GoogleLink.UnconfirmedMessage);
            byEmail.Email = null;
            await db.SaveChangesAsync();
        }

        if (!signup)
            return new(null, "Bu Google hesabıyla kayıt yok. Önce kayıt ol.", NeedsSignup: true);
        if (!Enum.IsDefined(role)) role = UserRole.Student;

        var user = new User
        {
            Username = await UniqueUsernameAsync(BaseFromEmail(normalized)),
            Email = normalized,
            AccountEmailConfirmedAt = now,
            GoogleSubject = subject,
            Role = role,
            KvkkConsentAt = now,
        };
        db.Users.Add(user);
        return await SaveNewUserAsync(user);
    }

    private async Task<AuthResult> SaveNewUserAsync(User user)
    {
        try
        {
            await db.SaveChangesAsync();
            return new(user, null);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            return new(null, "Bu kullanıcı adı ya da e-posta kullanılıyor. Başka bir ad dene ya da giriş yap.");
        }
    }

    private async Task<string> UniqueUsernameAsync(string baseName)
    {
        for (var i = 0; i < 100; i++)
        {
            var suffix = i == 0 ? "" : $"_{i + 1}";
            var room = 24 - suffix.Length;
            var stem = baseName.Length <= room ? baseName : baseName[..room].Trim('_');
            if (stem.Length < 3) stem = "kullanici";
            var candidate = stem + suffix;
            if (!await db.Users.AnyAsync(u => u.Username == candidate)) return candidate;
        }
        return "kullanici_" + Guid.NewGuid().ToString("N")[..8];
    }

    private static string BaseFromEmail(string email)
    {
        var local = email.Split('@')[0];
        var sb = new StringBuilder();
        foreach (var c in local)
        {
            if (c is >= 'a' and <= 'z' or >= '0' and <= '9') sb.Append(c);
            else if (sb.Length > 0 && sb[^1] != '_') sb.Append('_');
        }
        var name = sb.ToString().Trim('_');
        if (name.Length > 20) name = name[..20].Trim('_');
        return name.Length >= 3 ? name : "kullanici";
    }

    [GeneratedRegex("^[a-z0-9_]+$")]
    private static partial Regex UsernameRegex();
}

/// <summary>Art arda hatalı şifre denemesinde geçici kilit. Veritabanı kullanmaz.</summary>
public static class LoginLockout
{
    public const int MaxFailures = 5;
    public static readonly TimeSpan Duration = TimeSpan.FromMinutes(15);
    public const string LockedMessage = "Çok fazla hatalı deneme yapıldı. 15 dakika sonra tekrar dene ya da \"Şifremi unuttum\" ile şifreni sıfırla.";

    public static bool IsLocked(DateTimeOffset? lockedUntil, DateTimeOffset now) => lockedUntil is DateTimeOffset until && now < until;

    /// <summary>Hatalı denemeden sonraki sayaç ve kilit. Beşinci hatada 15 dakika kilitlenir, sayaç sıfırlanır.</summary>
    public static (int Failed, DateTimeOffset? LockedUntil) AfterFailure(int failed, DateTimeOffset now)
    {
        var next = failed + 1;
        return next >= MaxFailures ? (0, now + Duration) : (next, null);
    }
}

/// <summary>Google girişinin mevcut hesaba e-postadan bağlanma kuralı.</summary>
public static class GoogleLink
{
    public const string UnconfirmedMessage =
        "Bu e-posta kullanıcı adı ve şifreyle açılmış bir hesapta kayıtlı ama doğrulanmamış. Kullanıcı adınla giriş yap ve Bildirimler ve hesap sayfasındaki Doğrula düğmesiyle adresini onayla; sonra Google ile de girebilirsin.";

    /// <summary>Yalnızca sahibi kanıtlanmış adres bağlanır; yazılmış ama doğrulanmamış adres bağlanmaz.</summary>
    public static bool CanLinkByEmail(DateTimeOffset? accountEmailConfirmedAt) => accountEmailConfirmedAt is not null;
}

/// <summary>İstek sınırı politikaları. Program.cs'te tanımlanır.</summary>
public static class RateLimits
{
    /// <summary>Giriş, kayıt, şifre sıfırlama ve e-posta gönderen istekler: aynı IP'den dakikada 30 (okul ağlarında birçok kişi aynı IP'yi paylaşır; hesap başına kilit ayrıca var).</summary>
    public const string Auth = "auth";
}
