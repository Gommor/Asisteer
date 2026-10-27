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
    public bool GoogleEnabled { get; init; }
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

    public async Task<AuthResult> RegisterPasswordAsync(string? rawUsername, string? password, UserRole role)
    {
        if (!Enum.IsDefined(role)) return new(null, "Hesap türünü seç.");
        if (!TryNormalizeUsername(rawUsername, out var username, out var nameError)) return new(null, nameError);
        if (string.IsNullOrEmpty(password) || password.Length is < 8 or > 72)
            return new(null, "Şifre 8-72 karakter olmalı.");
        if (password.Equals(username, StringComparison.OrdinalIgnoreCase))
            return new(null, "Şifre kullanıcı adınla aynı olmasın.");
        if (await db.Users.AnyAsync(u => u.Username == username))
            return new(null, "Bu kullanıcı adı kullanılıyor. Başka bir ad dene.");

        var user = new User
        {
            Username = username,
            PasswordHash = PasswordHasher.Hash(password),
            Role = role,
            KvkkConsentAt = DateTimeOffset.UtcNow,
        };
        db.Users.Add(user);
        return await SaveNewUserAsync(user);
    }

    public async Task<AuthResult> LoginPasswordAsync(string? rawUsername, string? password)
    {
        if (!TryNormalizeUsername(rawUsername, out var username, out _))
            return new(null, "Kullanıcı adı ya da şifre hatalı.");

        var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username);
        var hash = user?.PasswordHash ?? DummyHash;
        var matches = PasswordHasher.Verify(password ?? "", hash);
        if (user is null || user.PasswordHash is null || !matches)
        {
            if (user is { PasswordHash: null, GoogleSubject: not null })
                return new(null, "Bu hesap Google ile açıldı. Google ile giriş yap.");
            return new(null, "Kullanıcı adı ya da şifre hatalı.");
        }
        if (user.SuspendedAt is not null) return new(null, "Bu hesap askıya alınmış.");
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

        var bySubject = await db.Users.FirstOrDefaultAsync(u => u.GoogleSubject == subject);
        if (bySubject is not null)
        {
            if (bySubject.SuspendedAt is not null) return new(null, "Bu hesap askıya alınmış.");
            if (!string.Equals(bySubject.Email, normalized, StringComparison.Ordinal))
                bySubject.Email = normalized;
            await db.SaveChangesAsync();
            return new(bySubject, null);
        }

        var byEmail = await db.Users.FirstOrDefaultAsync(u => u.Email == normalized);
        if (byEmail is not null)
        {
            if (byEmail.GoogleSubject is not null && byEmail.GoogleSubject != subject)
                return new(null, "Bu e-posta başka bir hesaba bağlı.");
            if (byEmail.SuspendedAt is not null) return new(null, "Bu hesap askıya alınmış.");
            byEmail.GoogleSubject = subject;
            await db.SaveChangesAsync();
            return new(byEmail, null);
        }

        if (!signup)
            return new(null, "Bu Google hesabıyla kayıt yok. Önce kayıt ol.", NeedsSignup: true);
        if (!Enum.IsDefined(role)) role = UserRole.Student;

        var user = new User
        {
            Username = await UniqueUsernameAsync(BaseFromEmail(normalized)),
            Email = normalized,
            GoogleSubject = subject,
            Role = role,
            KvkkConsentAt = DateTimeOffset.UtcNow,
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
