using Asisteer.Data;
using Asisteer.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

[Authorize]
public class ProjectsController(AppDbContext db, Asisteer.Services.NotificationService notes) : AppController
{
    private IQueryable<Project> MyProjects() =>
        db.Projects.Where(p => p.Application.StudentId == CurrentUserId || p.Application.Listing.MentorId == CurrentUserId);

    [HttpGet("/projeler")]
    public async Task<IActionResult> Index()
    {
        var list = await MyProjects().AsNoTracking()
            .Include(p => p.Application).ThenInclude(a => a.Listing)
            .Include(p => p.Application).ThenInclude(a => a.Student).ThenInclude(u => u.StudentProfile)
            .Include(p => p.Application).ThenInclude(a => a.Listing).ThenInclude(l => l.Mentor).ThenInclude(u => u.MentorProfile)
            .OrderBy(p => p.Status).ThenByDescending(p => p.StartedAt).ToListAsync();
        return View(list);
    }

    [HttpGet("/projeler/{id:guid}")]
    public async Task<IActionResult> Details(Guid id)
    {
        var p = await MyProjects().AsNoTracking()
            .Include(x => x.Application).ThenInclude(a => a.Listing)
            .Include(x => x.Application).ThenInclude(a => a.Student).ThenInclude(u => u.StudentProfile)
            .Include(x => x.Application).ThenInclude(a => a.Listing).ThenInclude(l => l.Mentor).ThenInclude(u => u.MentorProfile)
            .Include(x => x.CheckIns).Include(x => x.Evaluations).Include(x => x.ReferenceLetter)
            .Include(x => x.Milestones)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();

        var uid = CurrentUserId;
        var isMentor = p.Application.Listing.MentorId == uid;
        if (p.Application.Student.StudentProfile is { } studentProfile)
            studentProfile.User = p.Application.Student;
        return View(new ProjectDetailVm
        {
            Project = p,
            IsMentor = isMentor,
            Student = p.Application.Student,
            StudentProfile = p.Application.Student.StudentProfile,
            Mentor = p.Application.Listing.Mentor,
            MentorProfile = p.Application.Listing.Mentor.MentorProfile,
            CheckIns = p.CheckIns.OrderByDescending(c => c.CreatedAt).ToList(),
            MyEvaluation = p.Evaluations.FirstOrDefault(e => e.FromUserId == uid),
            MentorsEvaluationOfStudent = p.Evaluations.FirstOrDefault(e => e.FromSide == UserRole.Mentor),
            Letter = isMentor || p.ReferenceLetter?.Status == LetterStatus.Approved ? p.ReferenceLetter : null,
            HasCv = isMentor && await db.StudentCvs.AsNoTracking().AnyAsync(c => c.UserId == p.Application.StudentId),
            Milestones = p.Milestones.OrderBy(m => m.DoneAt is not null).ThenBy(m => m.DueOn ?? DateOnly.MaxValue).ThenBy(m => m.CreatedAt).ToList(),
        });
    }

    public const int MaxMilestones = 30;

    /// <summary>Hedef ve teslim listesine madde ekler. İki taraf da ekleyebilir.</summary>
    [HttpPost("/projeler/{id:guid}/hedef")]
    public async Task<IActionResult> AddMilestone(Guid id, string? baslik, DateOnly? tarih)
    {
        var p = await MyProjects().Include(x => x.Milestones).FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();
        var title = baslik?.Trim() ?? "";
        if (p.Status != ProjectStatus.Active) FlashError("Tamamlanan projeye hedef eklenemez.");
        else if (title.Length is < 3 or > 200) FlashError("Hedefi 3-200 karakterle yaz.");
        else if (p.Milestones.Count >= MaxMilestones) FlashError($"Bir projede en fazla {MaxMilestones} hedef olabilir.");
        else
        {
            db.Milestones.Add(new Milestone { ProjectId = id, Title = title, DueOn = tarih });
            await db.SaveChangesAsync();
            Flash("Hedef eklendi.");
        }
        return Redirect($"/projeler/{id}#hedefler");
    }

    /// <summary>Hedefi tamamlandı ya da tamamlanmadı yapar; tamamlanınca karşı tarafa bildirim gider.</summary>
    [HttpPost("/projeler/{id:guid}/hedef/{mid:guid}/durum")]
    public async Task<IActionResult> ToggleMilestone(Guid id, Guid mid)
    {
        var p = await MyProjects().Include(x => x.Application).ThenInclude(a => a.Listing).FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();
        var m = await db.Milestones.FirstOrDefaultAsync(x => x.Id == mid && x.ProjectId == id);
        if (m is null) return NotFound();
        m.DoneAt = m.DoneAt is null ? DateTimeOffset.UtcNow : null;
        if (m.DoneAt is not null)
        {
            var other = p.Application.StudentId == CurrentUserId ? p.Application.Listing.MentorId : p.Application.StudentId;
            await notes.AddAsync(other, NotificationKind.Milestone, $"“{p.Application.Listing.Title}” projesinde “{m.Title}” hedefi tamamlandı.", $"/projeler/{id}#hedefler");
        }
        await db.SaveChangesAsync();
        return Redirect($"/projeler/{id}#hedefler");
    }

    [HttpPost("/projeler/{id:guid}/hedef/{mid:guid}/sil")]
    public async Task<IActionResult> DeleteMilestone(Guid id, Guid mid)
    {
        var p = await MyProjects().FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();
        await db.Milestones.Where(x => x.Id == mid && x.ProjectId == id).ExecuteDeleteAsync();
        return Redirect($"/projeler/{id}#hedefler");
    }

    [HttpPost("/projeler/{id:guid}/check-in")]
    public async Task<IActionResult> CheckIn(Guid id, CheckInAnswer cevap, string? not)
    {
        var p = await MyProjects().Include(x => x.Application).ThenInclude(a => a.Listing)
            .Include(x => x.CheckIns).FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();
        if (p.Status != ProjectStatus.Active) return Back(id, error: "Proje tamamlandı.");

        not = string.IsNullOrWhiteSpace(not) ? null : not.Trim();
        if (cevap == CheckInAnswer.Problem && (not is null || not.Length < 5))
            return Back(id, error: "“Sorun var” seçtiysen bir satırla ne olduğunu yaz.");
        if (not is { Length: > 300 }) return Back(id, error: "Not en fazla 300 karakter olabilir.");

        var side = p.Application.Listing.MentorId == CurrentUserId ? UserRole.Mentor : UserRole.Student;
        var ci = new CheckIn { ProjectId = id, UserId = CurrentUserId, Side = side, Answer = cevap, Note = not };
        db.CheckIns.Add(ci);
        await db.SaveChangesAsync();

        // İki tarafın son cevabı "bitti" ise proje tamamlanır.
        var all = p.CheckIns.Append(ci).ToList();
        var lastBySide = all.GroupBy(c => c.Side).ToDictionary(g => g.Key, g => g.OrderByDescending(c => c.CreatedAt).First().Answer);
        if (lastBySide.Count == 2 && lastBySide.Values.All(a => a == CheckInAnswer.Done))
        {
            p.Status = ProjectStatus.Completed;
            p.CompletedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();
            return Back(id, ok: "İki taraf da “bitti” dedi. Proje tamamlandı; şimdi karşılıklı değerlendirme yapabilirsiniz.");
        }
        return Back(id, ok: "Check-in kaydedildi.");
    }

    [HttpPost("/projeler/{id:guid}/tamamla")]
    public async Task<IActionResult> Complete(Guid id)
    {
        var p = await db.Projects.Include(x => x.Application).ThenInclude(a => a.Listing)
            .FirstOrDefaultAsync(x => x.Id == id && x.Application.Listing.MentorId == CurrentUserId);
        if (p is null) return NotFound();
        if (p.Status == ProjectStatus.Active)
        {
            p.Status = ProjectStatus.Completed;
            p.CompletedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();
        }
        return Back(id, ok: "Proje tamamlandı. Değerlendirmeyi ve referans mektubunu hazırlayabilirsin.");
    }

    [HttpPost("/projeler/{id:guid}/degerlendirme")]
    public async Task<IActionResult> Evaluate(Guid id, int p1, int p2, int p3, string? yorum)
    {
        var p = await MyProjects().Include(x => x.Application).ThenInclude(a => a.Listing)
            .Include(x => x.Evaluations).FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();
        if (p.Status != ProjectStatus.Completed) return Back(id, error: "Değerlendirme proje tamamlanınca yapılır.");

        var uid = CurrentUserId;
        if (p.Evaluations.Any(e => e.FromUserId == uid)) return Back(id, error: "Bu projeyi zaten değerlendirdin.");
        if (p1 is < 1 or > 5 || p2 is < 1 or > 5 || p3 is < 1 or > 5) return Back(id, error: "Her başlık için 1-5 arasında puan ver.");

        var isMentor = p.Application.Listing.MentorId == uid;
        yorum = yorum?.Trim() ?? "";
        if (isMentor && yorum.Length is < 10 or > 300) return Back(id, error: "Öğrenci için 10-300 karakterlik bir cümle yaz.");
        if (!isMentor) yorum = "";

        db.Evaluations.Add(new Evaluation
        {
            ProjectId = id,
            FromUserId = uid,
            ToUserId = isMentor ? p.Application.StudentId : p.Application.Listing.MentorId,
            FromSide = isMentor ? UserRole.Mentor : UserRole.Student,
            Score1 = p1, Score2 = p2, Score3 = p3,
            Comment = yorum,
        });
        await db.SaveChangesAsync();
        return Back(id, ok: "Değerlendirmen kaydedildi.");
    }

    [HttpPost("/projeler/{id:guid}/mektup")]
    public async Task<IActionResult> Letter(Guid id, string? metin, bool onayla)
    {
        var p = await db.Projects.Include(x => x.Application).ThenInclude(a => a.Listing)
            .Include(x => x.ReferenceLetter)
            .FirstOrDefaultAsync(x => x.Id == id && x.Application.Listing.MentorId == CurrentUserId);
        if (p is null) return NotFound();
        if (p.Status != ProjectStatus.Completed) return Back(id, error: "Mektup proje tamamlanınca yazılır.");

        metin = metin?.Trim() ?? "";
        if (metin.Length > 4000) return Back(id, error: "Mektup en fazla 4000 karakter olabilir.");
        if (onayla && metin.Length < 100) return Back(id, error: "Onaylamak için mektup en az 100 karakter olmalı.");

        var l = p.ReferenceLetter;
        if (l is null)
        {
            l = new ReferenceLetter { ProjectId = id };
            db.ReferenceLetters.Add(l);
        }
        l.Text = metin;
        l.Status = onayla ? LetterStatus.Approved : LetterStatus.Draft;
        l.ApprovedAt = onayla ? DateTimeOffset.UtcNow : null;
        l.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        return Back(id, ok: onayla ? "Mektup onaylandı; öğrencinin profilinde görünür." : "Taslak kaydedildi. Onaylanana kadar öğrenci görmez.");
    }

    private IActionResult Back(Guid id, string? ok = null, string? error = null)
    {
        if (ok is not null) Flash(ok);
        if (error is not null) FlashError(error);
        return RedirectToAction(nameof(Details), new { id });
    }
}
