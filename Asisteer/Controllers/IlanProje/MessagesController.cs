using Asisteer.Data;
using Asisteer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

/// <summary>
/// Başvuruya bağlı yazışma. Yalnızca başvuran öğrenci ve ilanın akademisyeni okur ve yazar; başka kimse için
/// sayfa yokmuş gibi davranılır. Geri çekilmiş başvuruda yeni mesaj yazılmaz.
/// </summary>
[Authorize]
public class MessagesController(AppDbContext db, NotificationService notes) : AppController
{
    public sealed class ThreadVm
    {
        public Application Application { get; set; } = null!;
        public string OtherName { get; set; } = "";
        public bool IAmMentor { get; set; }
        public bool CanWrite { get; set; }
        public List<Message> Messages { get; set; } = [];
        public Guid Me { get; set; }
    }

    [HttpGet("/basvurular/{id:guid}/mesajlar")]
    public async Task<IActionResult> Thread(Guid id)
    {
        var app = await LoadAsync(id);
        if (app is null) return NotFound();
        var me = CurrentUserId;

        var unread = await db.Messages.Where(m => m.ApplicationId == id && m.SenderId != me && m.ReadAt == null).ToListAsync();
        foreach (var m in unread) m.ReadAt = DateTimeOffset.UtcNow;
        if (unread.Count > 0) await db.SaveChangesAsync();

        var iAmMentor = app.Listing.MentorId == me;
        return View(new ThreadVm
        {
            Application = app,
            IAmMentor = iAmMentor,
            OtherName = iAmMentor
                ? BlindReview.Name(app.Listing.BlindReview, app, app.Student.StudentProfile?.FullName, app.Student.Username)
                : FullMentorName(app.Listing.Mentor.MentorProfile) ?? app.Listing.Mentor.Username,
            CanWrite = MessageRules.CanWrite(app.Status),
            Messages = await db.Messages.AsNoTracking().Where(m => m.ApplicationId == id).OrderBy(m => m.CreatedAt).ToListAsync(),
            Me = me,
        });
    }

    [HttpPost("/basvurular/{id:guid}/mesajlar")]
    public async Task<IActionResult> Send(Guid id, string? metin)
    {
        var app = await LoadAsync(id);
        if (app is null) return NotFound();
        if (!MessageRules.CanWrite(app.Status))
        {
            FlashError("Geri çekilmiş başvuruda mesaj yazılamaz.");
            return Redirect($"/basvurular/{id}/mesajlar");
        }
        if (MessageRules.TextError(metin) is string error)
        {
            FlashError(error);
            return Redirect($"/basvurular/{id}/mesajlar");
        }

        var me = CurrentUserId;
        db.Messages.Add(new Message { ApplicationId = id, SenderId = me, Text = metin!.Trim() });
        var toMentor = app.StudentId == me;
        var recipient = toMentor ? app.Listing.MentorId : app.StudentId;
        var from = toMentor ? BlindReview.Name(app.Listing.BlindReview, app, app.Student.StudentProfile?.FullName, "Aday") : FullMentorName(app.Listing.Mentor.MentorProfile) ?? "Akademisyen";
        await notes.AddAsync(recipient, NotificationKind.Message,
            $"{from}, “{app.Listing.Title}” başvurusu hakkında mesaj yazdı.", $"/basvurular/{id}/mesajlar",
            "Yeni mesaj: " + app.Listing.Title);
        await db.SaveChangesAsync();
        return Redirect($"/basvurular/{id}/mesajlar#son");
    }

    private Task<Application?> LoadAsync(Guid id)
    {
        var me = CurrentUserId;
        return db.Applications
            .Include(a => a.Listing).ThenInclude(l => l.Mentor).ThenInclude(u => u.MentorProfile)
            .Include(a => a.Student).ThenInclude(u => u.StudentProfile)
            .FirstOrDefaultAsync(a => a.Id == id && (a.StudentId == me || a.Listing.MentorId == me));
    }

    private static string? FullMentorName(MentorProfile? m) =>
        m is null || string.IsNullOrWhiteSpace(m.FullName) ? null : $"{m.Title} {m.FullName}".Trim();
}
