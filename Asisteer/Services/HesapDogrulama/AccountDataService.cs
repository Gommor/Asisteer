using System.Text.Json;
using Asisteer.Data;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Services;

/// <summary>
/// KVKK md. 11 kapsamında kullanıcının kendi verilerini indirmesi ve hesabını silmesi.
/// Silme, kişisel verileri siler ve hesabı anonim hale getirir (KVKK md. 7): başvuru ve proje kayıtları karşı tarafın
/// geçmişi için kalır ama ad, iletişim, CV, gerekçe, cevaplar ve yorumlar silinir; hesap bir daha girişe açılmaz.
/// </summary>
public sealed class AccountDataService(AppDbContext db, TimeProvider time, ILogger<AccountDataService> log)
{
    public const string DeletedName = "Silinmiş kullanıcı";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Kullanıcının hesabında tutulan bilgilerin JSON dökümü. CV dosyası profilden ayrıca indirilir.</summary>
    public async Task<byte[]> ExportAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await db.Users.AsNoTracking()
            .Include(u => u.StudentProfile).ThenInclude(p => p!.Department)
            .Include(u => u.MentorProfile)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new InvalidOperationException("Hesap bulunamadı.");

        var cv = await db.StudentCvs.AsNoTracking().Where(c => c.UserId == userId)
            .Select(c => new { c.FileName, c.UploadedAt }).FirstOrDefaultAsync(ct);

        var applications = await db.Applications.AsNoTracking()
            .Where(a => a.StudentId == userId)
            .Include(a => a.Listing)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync(ct);

        var listings = await db.Listings.AsNoTracking()
            .Where(l => l.MentorId == userId)
            .OrderBy(l => l.CreatedAt)
            .ToListAsync(ct);

        var projects = await db.Projects.AsNoTracking()
            .Where(p => p.Application.StudentId == userId || p.Application.Listing.MentorId == userId)
            .Include(p => p.Application).ThenInclude(a => a.Listing)
            .Include(p => p.CheckIns)
            .Include(p => p.Evaluations)
            .Include(p => p.ReferenceLetter)
            .ToListAsync(ct);

        var summaries = await db.ListingSummaries.AsNoTracking()
            .Where(s => s.StudentId == userId)
            .Select(s => new { s.ListingId, s.Text, s.CreatedAt })
            .ToListAsync(ct);

        var s = user.StudentProfile;
        var m = user.MentorProfile;
        var export = new
        {
            olusturulma = time.GetUtcNow(),
            aciklama = "Asisteer hesabında seninle ilgili tutulan bilgiler. CV dosyan profil sayfasından ayrıca indirilebilir.",
            hesap = new
            {
                kullaniciAdi = user.Username,
                eposta = user.Email,
                epostaDogrulandi = user.AccountEmailConfirmedAt,
                googleIleBagli = user.GoogleSubject is not null,
                rol = user.Role.ToString(),
                kurumsalEposta = user.VerifiedEmail,
                kurumsalEpostaDogrulandi = user.EmailVerifiedAt,
                belgeyleDogrulandi = user.DocumentVerifiedAt,
                belgeTuru = user.DocumentVerifiedKind?.Label(),
                aydinlatmaOnayi = user.KvkkConsentAt,
                yapayZekaOnayi = user.LlmConsentAt,
                epostaBildirimleri = user.NotifyByEmail,
                kayit = user.CreatedAt,
            },
            ogrenciProfili = s is null ? null : new
            {
                s.FullName, s.University, bolum = s.DepartmentLabel, seviye = s.Stage.ToString(), durum = s.Status.ToString(),
                s.Skills, s.HoursPerWeek, calismaSekilleri = s.AcceptedModes.ToString(), s.City, s.CanRelocate,
                s.Goal, s.ContactEmail, s.GithubUrl, digerBaglantilar = s.OtherLinkList, s.OrcidId,
                egitim = s.Education, deneyim = s.Experience, s.PublishedAt, s.UpdatedAt,
            },
            cv,
            akademisyenProfili = m is null ? null : new
            {
                m.FullName, m.Title, m.Institution, m.Department, kurumTipi = m.InstitutionType.ToString(), m.City,
                m.Fields, baglantilar = m.LinkList, m.OrcidId, m.About, egitim = m.Education, deneyim = m.Experience, m.PublishedAt, m.UpdatedAt,
            },
            basvurular = applications.Select(a => new
            {
                ilan = a.Listing.Title, durum = a.Status.ToString(), gerekce = a.Motivation,
                cevaplar = a.Answers.Select(x => new { soru = x.Text, cevap = x.Answer }), a.CreatedAt, a.DecidedAt,
            }),
            ilanlar = listings.Select(l => new
            {
                l.Title, l.Description, l.Skills, durum = l.Status.ToString(), l.Capacity, l.AcceptedCount, l.CreatedAt, l.PublishedAt,
            }),
            projeler = projects.Select(p => new
            {
                ilan = p.Application.Listing.Title, durum = p.Status.ToString(), p.StartedAt, p.CompletedAt,
                araGorusmeler = p.CheckIns.Where(c => c.UserId == userId).Select(c => new { cevap = c.Answer.ToString(), c.Note, c.CreatedAt }),
                verdigimDegerlendirmeler = p.Evaluations.Where(e => e.FromUserId == userId)
                    .Select(e => new { e.Score1, e.Score2, e.Score3, e.Comment, e.CreatedAt }),
                aldigimDegerlendirmeler = p.Evaluations.Where(e => e.ToUserId == userId)
                    .Select(e => new { e.Score1, e.Score2, e.Score3, e.Comment, e.CreatedAt }),
                referansMektubu = p.ReferenceLetter is { Status: LetterStatus.Approved } letter
                    && (p.Application.StudentId == userId || p.Application.Listing.MentorId == userId)
                    ? letter.Text : null,
            }),
            yapayZekaOzetleri = summaries,
        };
        return JsonSerializer.SerializeToUtf8Bytes(export, Json);
    }

    /// <summary>
    /// Hesabı siler: kişisel veriler silinir, kayıtlar anonimleşir, hesap girişe kapanır. Geri alınamaz.
    /// Onay için kullanıcı adı ve (şifreli hesapta) şifre istenir.
    /// </summary>
    public async Task<AccountMessage> DeleteAsync(Guid userId, string? typedUsername, string? password, CancellationToken ct = default)
    {
        var check = await CheckDeleteAsync(userId, typedUsername, password, ct);
        return check.Ok ? await DeleteConfirmedAsync(userId, ct) : check;
    }

    /// <summary>Silme isteğinin ilk adımı: kullanıcı adı ve (şifreli hesapta) şifre doğru mu. Hiçbir şey silmez.</summary>
    public async Task<AccountMessage> CheckDeleteAsync(Guid userId, string? typedUsername, string? password, CancellationToken ct = default)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId && u.DeletedAt == null, ct);
        if (user is null) return new(false, "Hesap bulunamadı.");
        if (!string.Equals((typedUsername ?? "").Trim(), user.Username, StringComparison.OrdinalIgnoreCase))
            return new(false, "Onay için kullanıcı adını doğru yaz.");
        if (user.PasswordHash is not null && !PasswordHasher.Verify(password ?? "", user.PasswordHash))
            return new(false, "Şifren hatalı.");
        return new(true, "");
    }

    /// <summary>
    /// Silmenin kendisi. Kullanıcı adı ve şifre denetimi ya da e-postadaki onay bağlantısı çağıran tarafta yapılmış olmalı.
    /// </summary>
    public async Task<AccountMessage> DeleteConfirmedAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await db.Users
            .Include(u => u.StudentProfile).Include(u => u.MentorProfile)
            .FirstOrDefaultAsync(u => u.Id == userId && u.DeletedAt == null, ct);
        if (user is null) return new(false, "Hesap bulunamadı.");

        var now = time.GetUtcNow();
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        // Öğrenci tarafı: CV, özetler, eşleşmeler silinir; başvurulardaki gerekçe ve cevaplar boşaltılır.
        await db.StudentCvs.Where(c => c.UserId == userId).ExecuteDeleteAsync(ct);
        await db.ListingSummaries.Where(x => x.StudentId == userId).ExecuteDeleteAsync(ct);
        await db.MatchResults.Where(x => x.StudentId == userId).ExecuteDeleteAsync(ct);
        await db.MatchEvents.Where(x => x.StudentId == userId).ExecuteDeleteAsync(ct);
        await db.EmailVerifications.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct);
        await db.VerificationRequests.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct);

        var studentApps = await db.Applications.Where(a => a.StudentId == userId).ToListAsync(ct);
        foreach (var a in studentApps)
        {
            a.Motivation = "";
            a.AnswersJson = "[]";
            if (a.Status is ApplicationStatus.Pending or ApplicationStatus.Waitlisted)
            {
                a.Status = ApplicationStatus.Withdrawn;
                a.DecidedAt = now;
            }
        }
        var studentAppIds = studentApps.Select(a => a.Id).ToList();
        var letters = await db.ReferenceLetters.Where(r => studentAppIds.Contains(r.Project.ApplicationId)).ToListAsync(ct);
        db.ReferenceLetters.RemoveRange(letters);

        // Akademisyen tarafı: yayındaki ilanlar kapanır, bekleyen başvurular kapatılır.
        var listings = await db.Listings.Where(l => l.MentorId == userId).ToListAsync(ct);
        foreach (var l in listings)
            if (l.Status is ListingStatus.Published or ListingStatus.Full or ListingStatus.Draft) l.Status = ListingStatus.Closed;
        var listingIds = listings.Select(l => l.Id).ToList();
        var waiting = await db.Applications
            .Where(a => listingIds.Contains(a.ListingId) && (a.Status == ApplicationStatus.Pending || a.Status == ApplicationStatus.Waitlisted))
            .ToListAsync(ct);
        foreach (var a in waiting)
        {
            a.Status = ApplicationStatus.Closed;
            a.DecidedAt = now;
        }

        // İki taraf: yazdığı notlar ve yorumlar silinir, puanlar anonim kalır.
        var notes = await db.CheckIns.Where(c => c.UserId == userId).ToListAsync(ct);
        foreach (var c in notes) c.Note = null;
        var evaluations = await db.Evaluations.Where(e => e.FromUserId == userId || e.ToUserId == userId).ToListAsync(ct);
        foreach (var e in evaluations) e.Comment = "";

        if (user.StudentProfile is { } sp)
        {
            sp.FullName = DeletedName;
            sp.University = "";
            sp.DepartmentId = null;
            sp.DepartmentCustom = null;
            sp.Skills = [];
            sp.City = "";
            sp.Goal = "";
            sp.Bio = null;
            sp.ContactEmail = null;
            sp.GithubUrl = null;
            sp.OtherLinks = null;
            sp.OrcidId = null;
            sp.OrcidVerifiedAt = null;
            sp.EducationJson = "[]";
            sp.ExperienceJson = "[]";
            sp.PublishedAt = null;
            sp.UpdatedAt = now;
        }
        if (user.MentorProfile is { } mp)
        {
            mp.FullName = DeletedName;
            mp.Title = "";
            mp.Institution = "";
            mp.Department = "";
            mp.City = "";
            mp.Fields = [];
            mp.Links = null;
            mp.ProfileUrl = null;
            mp.About = null;
            mp.EducationJson = "[]";
            mp.ExperienceJson = "[]";
            mp.OrcidId = null;
            mp.OrcidVerifiedAt = null;
            mp.PublishedAt = null;
            mp.UpdatedAt = now;
        }

        user.Username = "silinmis_" + Guid.NewGuid().ToString("N")[..12];
        user.Email = null;
        user.AccountEmailConfirmedAt = null;
        user.PasswordHash = null;
        user.GoogleSubject = null;
        user.VerifiedEmail = null;
        user.EmailVerifiedAt = null;
        user.DocumentVerifiedAt = null;
        user.DocumentVerifiedKind = null;
        user.LlmConsentAt = null;
        user.NotifyByEmail = false;
        user.SecurityStamp = AccountEmailService.NewStamp();
        user.FailedLogins = 0;
        user.LockedUntil = null;
        user.DeletedAt = now;

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        log.LogInformation("Hesap silindi ve anonimleştirildi. Kullanıcı {UserId}", userId);
        return new(true, "Hesabın silindi. Kişisel bilgilerin kaldırıldı.");
    }
}
