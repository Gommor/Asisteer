using Asisteer.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Services;

/// <summary>
/// Belgeyle doğrulama kuralları. Kurum e-postası olmayan mezun ya da üniversite dışındaki araştırmacı, belge
/// ya da kurum sayfası bağlantısı gönderir; yönetici bakıp onaylar. Veritabanı kullanmaz.
/// </summary>
public static class DocumentVerificationRules
{
    public const int MaxFileBytes = 4 * 1024 * 1024;
    public const int MaxPerMonth = 3;
    public const int NoteMin = 10;
    public const int NoteMax = 1000;

    /// <summary>Rozetin üzerine gelince görünen cümle: neyle doğrulandığı açıkça yazılır.</summary>
    public static string BadgeTip(UserRole role, bool byEmail, VerificationDocKind? docKind)
    {
        if (byEmail) return role == UserRole.Mentor ? "Akademisyen maili onaylanmış" : "Öğrenci maili onaylanmış";
        return docKind switch
        {
            VerificationDocKind.Graduate => "Mezun belgesiyle doğrulandı",
            VerificationDocKind.Institution => "Kurum belgesiyle doğrulandı",
            _ => "Belgeyle doğrulandı",
        };
    }

    /// <summary>Listelerdeki tikin açıklaması.</summary>
    public static string TickTitle(bool byEmail) => byEmail ? "Kurum e-postasıyla doğrulandı" : "Belgeyle doğrulandı";

    public static bool IsAllowedFile(ReadOnlySpan<byte> head, out string contentType)
    {
        contentType = "";
        if (head.Length >= 5 && head[..5].SequenceEqual("%PDF-"u8)) { contentType = "application/pdf"; return true; }
        if (head.Length >= 8 && head[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) { contentType = "image/png"; return true; }
        if (head.Length >= 3 && head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF) { contentType = "image/jpeg"; return true; }
        return false;
    }

    /// <summary>Bağlantı yalnızca https ve gerçek bir alan adı olabilir.</summary>
    public static bool IsValidLink(string? link) =>
        Uri.TryCreate(link?.Trim(), UriKind.Absolute, out var u)
        && u.Scheme == Uri.UriSchemeHttps
        && u.Host.Contains('.')
        && link!.Trim().Length <= 300;

    /// <summary>İsteğin hatası; yoksa null.</summary>
    public static string? RequestError(string? note, string? link, bool hasFile, bool hasPending, int sentLastMonth, bool alreadyVerified)
    {
        if (alreadyVerified) return "Hesabın zaten doğrulanmış.";
        if (hasPending) return "İncelenmeyi bekleyen bir isteğin var. Sonuçlanınca bildirim gelecek.";
        if (sentLastMonth >= MaxPerMonth) return "Son 30 günde çok fazla istek gönderdin. Daha sonra tekrar dene.";
        var n = note?.Trim() ?? "";
        if (n.Length < NoteMin) return "Kısa bir açıklama yaz: hangi okuldan mezunsun ya da hangi kurumda çalışıyorsun.";
        if (n.Length > NoteMax) return $"Açıklama en fazla {NoteMax} karakter olabilir.";
        var hasLink = !string.IsNullOrWhiteSpace(link);
        if (hasLink && !IsValidLink(link)) return "Bağlantı https:// ile başlayan geçerli bir adres olmalı.";
        if (!hasFile && !hasLink) return "Bir belge yükle ya da kurum sayfasındaki profilinin bağlantısını yaz.";
        return null;
    }
}

/// <summary>Belgeyle doğrulama isteklerini kaydeder, yöneticinin kararını uygular, belgeyi siler.</summary>
public sealed class DocumentVerificationService(AppDbContext db, IDataProtectionProvider provider, NotificationService notes)
{
    private readonly IDataProtector _protector = provider.CreateProtector("Asisteer.VerificationDoc.v1");

    public sealed record Result(bool Ok, string Text);

    public async Task<Result> SubmitAsync(Guid userId, VerificationDocKind kind, string? note, string? link, IFormFile? file, CancellationToken ct = default)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return new(false, "Hesap bulunamadı.");
        var monthAgo = DateTimeOffset.UtcNow.AddDays(-30);
        var mine = await db.VerificationRequests.AsNoTracking().Where(r => r.UserId == userId)
            .Select(r => new { r.Status, r.CreatedAt }).ToListAsync(ct);
        var hasFile = file is { Length: > 0 };
        var error = DocumentVerificationRules.RequestError(note, link, hasFile,
            mine.Any(r => r.Status == VerificationRequestStatus.Pending),
            mine.Count(r => r.CreatedAt >= monthAgo), user.IsVerified);
        if (error is not null) return new(false, error);
        if (!Enum.IsDefined(kind)) return new(false, "Durumunu seç.");

        byte[]? stored = null;
        string? type = null, name = null;
        if (hasFile)
        {
            if (file!.Length > DocumentVerificationRules.MaxFileBytes) return new(false, "Belge en fazla 4 MB olabilir.");
            using var ms = new MemoryStream();
            await file.CopyToAsync(ms, ct);
            var bytes = ms.ToArray();
            if (!DocumentVerificationRules.IsAllowedFile(bytes, out type)) return new(false, "Belge PDF, PNG ya da JPG olmalı.");
            stored = _protector.Protect(bytes);
            name = Path.GetFileName(file.FileName);
            if (name.Length > 200) name = name[^200..];
        }

        db.VerificationRequests.Add(new VerificationRequest
        {
            UserId = userId,
            Kind = kind,
            Note = note!.Trim(),
            Link = string.IsNullOrWhiteSpace(link) ? null : link.Trim(),
            File = stored,
            FileType = type,
            FileName = name,
        });
        await db.SaveChangesAsync(ct);
        return new(true, "İsteğin alındı. Yönetici inceleyince bildirim gelecek; belge karardan sonra silinir.");
    }

    public async Task<(byte[] Bytes, string Type, string Name)?> ReadFileAsync(Guid requestId, CancellationToken ct = default)
    {
        var r = await db.VerificationRequests.AsNoTracking().FirstOrDefaultAsync(x => x.Id == requestId, ct);
        if (r?.File is not { Length: > 0 } || r.FileType is null) return null;
        try
        {
            var ext = r.FileType switch { "application/pdf" => ".pdf", "image/png" => ".png", _ => ".jpg" };
            return (_protector.Unprotect(r.File), r.FileType, "belge" + ext);
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return null;
        }
    }

    public async Task<Result> DecideAsync(Guid requestId, bool approve, string? reason, CancellationToken ct = default)
    {
        var r = await db.VerificationRequests.Include(x => x.User).FirstOrDefaultAsync(x => x.Id == requestId, ct);
        if (r is null) return new(false, "İstek bulunamadı.");
        if (r.Status != VerificationRequestStatus.Pending) return new(false, "Bu istek zaten sonuçlanmış.");
        var now = DateTimeOffset.UtcNow;
        r.Status = approve ? VerificationRequestStatus.Approved : VerificationRequestStatus.Rejected;
        r.ReviewedAt = now;
        r.ReviewNote = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim()[..Math.Min(300, reason.Trim().Length)];
        // Karar verildi: belgeye artık gerek yok.
        r.File = null;
        r.FileType = null;
        r.FileName = null;
        if (approve)
        {
            r.User.DocumentVerifiedAt = now;
            r.User.DocumentVerifiedKind = r.Kind;
        }
        var text = approve
            ? "Hesabın belgeyle doğrulandı; profilinde mavi rozet görünüyor."
            : "Doğrulama isteğin onaylanmadı" + (r.ReviewNote is null ? "." : ": " + r.ReviewNote);
        // Bildirim karar ile aynı kayıtta yazılır.
        await notes.AddAsync(r.UserId, NotificationKind.Verification, text, "/hesap/dogrulama", "Hesap doğrulaman sonuçlandı");
        await db.SaveChangesAsync(ct);
        return new(true, approve ? "Onaylandı." : "Reddedildi.");
    }
}
