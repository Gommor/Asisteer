using Asisteer.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Services;

/// <summary>
/// Öğrenci verisine (profil sayfası, CV dosyası) erişimin tek kuralı: öğrencinin kendisi, ya da ona ait bir
/// başvuruyu kendi ilanında alan akademisyen. Başka herkes için sayfa yokmuş gibi 404 döner (varlık sızdırılmaz).
/// Hem /ogrenciler/{id} hem /cv/{id} bu sınıfı kullanır; iki yerde ayrı kural bırakılmaz.
/// </summary>
public static class StudentDataAccess
{
    /// <summary>Saf karar; veritabanı sorgusunun sonucu parametre olarak verilir.</summary>
    public static bool Decide(Guid viewerId, bool viewerIsMentor, Guid studentId, bool mentorHasApplication)
        => viewerId != Guid.Empty && (viewerId == studentId || (viewerIsMentor && mentorHasApplication));

    public static async Task<bool> CanViewAsync(AppDbContext db, Guid viewerId, bool viewerIsMentor, Guid studentId, CancellationToken ct = default)
    {
        if (viewerId == Guid.Empty) return false;
        if (viewerId == studentId) return true;
        if (!viewerIsMentor) return false;
        var hasApplication = await db.Applications.AsNoTracking()
            .AnyAsync(a => a.StudentId == studentId && a.Listing.MentorId == viewerId, ct);
        return Decide(viewerId, viewerIsMentor, studentId, hasApplication);
    }

    /// <summary>
    /// CV için daha dar kural: akademisyen CV'yi yalnızca başvuru hâlâ açıkken (bekliyor, yedek listede) ya da
    /// kabul edildiyse görür. Reddedilen, geri çekilen veya kapanan başvuruda CV 404 döner.
    /// </summary>
    public static bool IsCvOpen(ApplicationStatus status)
        => status is ApplicationStatus.Pending or ApplicationStatus.Waitlisted or ApplicationStatus.Accepted;

    public static async Task<bool> CanViewCvAsync(AppDbContext db, Guid viewerId, bool viewerIsMentor, Guid studentId, CancellationToken ct = default)
    {
        if (viewerId == Guid.Empty) return false;
        if (viewerId == studentId) return true;
        if (!viewerIsMentor) return false;
        var hasOpenApplication = await db.Applications.AsNoTracking()
            .AnyAsync(a => a.StudentId == studentId && a.Listing.MentorId == viewerId
                && (a.Status == ApplicationStatus.Pending || a.Status == ApplicationStatus.Waitlisted || a.Status == ApplicationStatus.Accepted)
                // İsimsiz incelemede CV, akademisyen adayı açana ya da kabul edene kadar kapalı.
                && (!a.Listing.BlindReview || a.RevealedAt != null || a.Status == ApplicationStatus.Accepted), ct);
        return Decide(viewerId, viewerIsMentor, studentId, hasOpenApplication);
    }

    /// <summary>
    /// CV yanıtına güvenlik başlıkları: ara belleğe ve paylaşımlı önbelleğe yazılmaz, tarayıcı türü tahmin etmez,
    /// başka sayfaya gömülemez, adres bilgisi sızmaz.
    /// </summary>
    public static void ApplyCvHeaders(IHeaderDictionary headers)
    {
        headers["Cache-Control"] = "private, no-store";
        headers["Pragma"] = "no-cache";
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Content-Security-Policy"] = "frame-ancestors 'none'";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Content-Disposition"] = "inline; filename=\"cv.pdf\"";
    }
}
