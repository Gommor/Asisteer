using Asisteer.Data;
using Asisteer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

/// <summary>
/// Aday havuzu (yalnızca "Projelere açığım" diyen öğrenciler; ad ve iletişim gösterilmez), ilana davet ve
/// akademisyen dizini.
/// </summary>
public class NetworkController(AppDbContext db, NotificationService notes, MatchService matches) : AppController
{
    public const int PoolPageSize = 12;
    public const int GoalPreview = 280;

    public sealed class PoolCard
    {
        public Guid StudentId { get; init; }
        public string Level { get; init; } = "";
        public string Department { get; init; } = "";
        public string University { get; init; } = "";
        public string City { get; init; } = "";
        public int HoursPerWeek { get; init; }
        public List<string> Skills { get; init; } = [];
        public string Goal { get; init; } = "";
        public bool Invited { get; init; }
        public bool Verified { get; init; }
        /// <summary>İlan seçildiyse: uyum etiketi, puan ve kısa gerekçe (üçüncü şahıs, kişisel bilgi gizli).</summary>
        public int? Band { get; init; }
        public double? Score { get; init; }
        public List<string> FitLines { get; init; } = [];
    }

    public sealed class PoolVm
    {
        public string? Skill { get; set; }
        public string? Level { get; set; }
        public string? City { get; set; }
        public bool VerifiedOnly { get; set; }
        /// <summary>Seçilen ilan: adaylar bu ilana uyuma göre sıralanır (iki yönlü eşleştirme).</summary>
        public Guid? ListingId { get; set; }
        public List<PoolCard> Cards { get; set; } = [];
        public List<Listing> MyListings { get; set; } = [];
        public int Page { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
    }

    [Authorize(Roles = nameof(UserRole.Mentor)), HttpGet("/akademisyen/aday-havuzu")]
    public async Task<IActionResult> Pool(string? beceri, string? seviye, string? sehir, Guid? ilan, bool dogrulanmis = false, int sayfa = 1)
    {
        var me = CurrentUserId;
        var myListings = await db.Listings.AsNoTracking()
            .Where(l => l.MentorId == me && (l.Status == ListingStatus.Published || l.Status == ListingStatus.Full))
            .OrderByDescending(l => l.PublishedAt).ToListAsync();
        // Yalnızca kendi yayındaki ilanı seçilebilir; saklanan eşleşmeler yalnızca başvurabilecek adaylar içindir.
        if (ilan is Guid lid && !myListings.Any(l => l.Id == lid)) ilan = null;
        var fit = ilan is Guid sel
            ? await db.MatchResults.AsNoTracking().Where(m => m.ListingId == sel && m.EngineVersion == matches.CurrentVersion).ToDictionaryAsync(m => m.StudentId)
            : null;
        var q = db.StudentProfiles.AsNoTracking()
            .Where(p => p.OpenToProjects && p.PublishedAt != null && p.User.DeletedAt == null && p.User.SuspendedAt == null);
        if (dogrulanmis) q = q.Where(p => ((p.User.EmailVerifiedAt != null && p.User.VerifiedEmail != null) || p.User.DocumentVerifiedAt != null));
        if (!string.IsNullOrWhiteSpace(beceri))
        {
            var pattern = ListingSearch.LikePattern(beceri.Trim());
            q = q.Where(p => EF.Functions.ILike(string.Join(" ", p.Skills), pattern) || EF.Functions.ILike(p.Goal, pattern));
        }
        if (!string.IsNullOrWhiteSpace(sehir)) q = q.Where(p => p.City == sehir);
        if (fit is not null)
        {
            var fitIds = fit.Keys.ToList();
            q = q.Where(p => fitIds.Contains(p.UserId));
        }
        var rows = await q.Include(p => p.Department).Include(p => p.User).OrderByDescending(p => p.UpdatedAt).ToListAsync();
        if (!string.IsNullOrWhiteSpace(seviye) && Labels.AllLevelKeys.Contains(seviye)) rows = rows.Where(p => p.LevelKey == seviye).ToList();
        if (fit is not null) rows = rows.OrderByDescending(p => fit[p.UserId].Score).ToList();

        var pages = Math.Max(1, (int)Math.Ceiling(rows.Count / (double)PoolPageSize));
        sayfa = Math.Clamp(sayfa, 1, pages);
        var pageRows = rows.Skip((sayfa - 1) * PoolPageSize).Take(PoolPageSize).ToList();
        var ids = pageRows.Select(r => r.UserId).ToList();
        var invited = (await db.Invitations.AsNoTracking().Where(i => i.MentorId == me && ids.Contains(i.StudentId))
            .Select(i => i.StudentId).ToListAsync()).ToHashSet();

        return View(new PoolVm
        {
            Skill = beceri, Level = seviye, City = sehir, VerifiedOnly = dogrulanmis, Page = sayfa, TotalPages = pages, ListingId = ilan,
            MyListings = myListings,
            Cards = pageRows.Select(p => new PoolCard
            {
                Band = fit?[p.UserId].Band,
                Score = fit?[p.UserId].Score,
                FitLines = fit?[p.UserId].Report is { } rep ? PoolFitLines(rep, p) : [],
                StudentId = p.UserId,
                Level = Labels.LevelLabel(p.Stage, p.Status),
                Department = p.DepartmentLabel,
                University = p.University,
                City = p.City,
                HoursPerWeek = p.HoursPerWeek,
                Skills = p.Skills,
                Goal = PoolGoal(p),
                Invited = invited.Contains(p.UserId),
                Verified = ((p.User.EmailVerifiedAt != null && p.User.VerifiedEmail != null) || p.User.DocumentVerifiedAt != null),
            }).ToList(),
        });
    }

    /// <summary>Havuz kartındaki gerekçe: en çok iki güçlü yan ve karşılanmayan Gerekli gereksinim; kişisel bilgiler gizli.</summary>
    public static List<string> PoolFitLines(FitReport rep, StudentProfile p)
    {
        var known = KnownPersonalData.ForStudent(p);
        string Clean(string s) => PiiMasker.Mask(FitWording.ThirdPerson(s), known).Text.Trim();
        var lines = rep.Strengths.Take(2).Select(Clean).ToList();
        var missing = rep.Requirements.Where(r => r.Importance == Importance.Required && r.Mark == FitKind.No).Select(r => r.Skill).ToList();
        if (missing.Count > 0) lines.Add("Eksik gerekli: " + string.Join(", ", missing));
        return lines;
    }

    /// <summary>Havuzda gösterilen hedef: kişisel bilgiler (ad, e-posta, telefon, bağlantılar) gizlenir, kısaltılır.</summary>
    public static string PoolGoal(StudentProfile p)
    {
        var masked = PiiMasker.Mask(p.Goal, KnownPersonalData.ForStudent(p)).Text.Trim();
        return masked.Length > GoalPreview ? masked[..GoalPreview].TrimEnd() + "…" : masked;
    }

    [Authorize(Roles = nameof(UserRole.Mentor)), HttpPost("/akademisyen/aday-havuzu/davet")]
    public async Task<IActionResult> Invite(Guid ogrenci, Guid ilan, string? not, string? donus)
    {
        var me = CurrentUserId;
        var back = donus is not null && donus.StartsWith("/akademisyen/aday-havuzu", StringComparison.Ordinal) ? donus : "/akademisyen/aday-havuzu";
        var listing = await db.Listings.AsNoTracking().FirstOrDefaultAsync(l => l.Id == ilan && l.MentorId == me
            && (l.Status == ListingStatus.Published || l.Status == ListingStatus.Full));
        var student = await db.StudentProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == ogrenci && p.OpenToProjects && p.PublishedAt != null);
        if (listing is null || student is null)
        {
            FlashError("Davet gönderilemedi: ilan açık değil ya da aday artık havuzda değil.");
            return LocalRedirect(back);
        }
        var since = DateTimeOffset.UtcNow.AddDays(-1);
        if (await db.Invitations.CountAsync(i => i.MentorId == me && i.CreatedAt >= since) >= InvitationRules.MaxPerDay)
        {
            FlashError($"Günde en fazla {InvitationRules.MaxPerDay} davet gönderebilirsin.");
            return LocalRedirect(back);
        }
        if (await db.Invitations.AnyAsync(i => i.StudentId == ogrenci && i.ListingId == ilan))
        {
            FlashError("Bu adayı bu ilana zaten davet ettin.");
            return LocalRedirect(back);
        }
        var note = string.IsNullOrWhiteSpace(not) ? null : not.Trim();
        if (note is { Length: > InvitationRules.MaxNote }) note = note[..InvitationRules.MaxNote];
        db.Invitations.Add(new Invitation { MentorId = me, StudentId = ogrenci, ListingId = ilan, Note = note });
        var mentor = await db.MentorProfiles.AsNoTracking().Where(m => m.UserId == me).Select(m => m.Title + " " + m.FullName).FirstOrDefaultAsync();
        await notes.AddAsync(ogrenci, NotificationKind.Invitation,
            $"{mentor?.Trim() ?? "Bir akademisyen"} seni “{listing.Title}” ilanına başvurmaya davet etti.", $"/ilan/{listing.Slug}",
            "Bir ilana davet edildin: " + listing.Title);
        await db.SaveChangesAsync();
        Flash("Davet gönderildi. Aday bildirim alır; başvurursa ilan yönetim sayfanda görünür.");
        return LocalRedirect(back);
    }

    public sealed class DirectoryVm
    {
        public string? Q { get; set; }
        public bool VerifiedOnly { get; set; }
        public List<MentorProfile> Mentors { get; set; } = [];
        public Dictionary<Guid, int> OpenListings { get; set; } = [];
    }

    /// <summary>Akademisyen dizini: ilan olmasa da ilgi alanı uyan hocayı bulmak için.</summary>
    [HttpGet("/akademisyenler")]
    public async Task<IActionResult> Directory(string? q, bool dogrulanmis = false)
    {
        var mentors = db.MentorProfiles.AsNoTracking()
            .Where(m => m.PublishedAt != null && m.User.DeletedAt == null && m.User.SuspendedAt == null);
        if (dogrulanmis) mentors = mentors.Where(m => ((m.User.EmailVerifiedAt != null && m.User.VerifiedEmail != null) || m.User.DocumentVerifiedAt != null));
        foreach (var term in ListingSearch.Terms(q))
        {
            var pattern = ListingSearch.LikePattern(term);
            mentors = mentors.Where(m => EF.Functions.ILike(m.FullName, pattern) || EF.Functions.ILike(m.Institution, pattern)
                || EF.Functions.ILike(m.Department, pattern) || EF.Functions.ILike(string.Join(" ", m.Fields), pattern)
                || (m.About != null && EF.Functions.ILike(m.About, pattern)));
        }
        var list = await mentors.Include(m => m.User).OrderBy(m => m.FullName).Take(200).ToListAsync();
        var ids = list.Select(m => m.UserId).ToList();
        var open = await db.Listings.AsNoTracking()
            .Where(l => ids.Contains(l.MentorId) && (l.Status == ListingStatus.Published || l.Status == ListingStatus.Full))
            .GroupBy(l => l.MentorId).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
        return View(new DirectoryVm { Q = q, VerifiedOnly = dogrulanmis, Mentors = list, OpenListings = open });
    }
}
