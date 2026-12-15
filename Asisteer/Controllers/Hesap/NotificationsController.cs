using Asisteer.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

[Authorize]
public class NotificationsController(AppDbContext db, Services.VerificationState verify) : AppController
{
    [HttpGet("/bildirimler")]
    public async Task<IActionResult> Index()
    {
        var me = CurrentUserId;
        var items = await db.Notifications.AsNoTracking().Where(n => n.UserId == me)
            .OrderByDescending(n => n.CreatedAt).Take(100).ToListAsync();
        ViewData["NeedsVerify"] = !await verify.IsVerifiedAsync();
        ViewData["VerifyLink"] = Services.VerificationState.VerifyLink(User);
        return View(items);
    }

    /// <summary>Bildirimi okundu yapar ve bağlantısına götürür.</summary>
    [HttpPost("/bildirimler/{id:guid}/ac")]
    public async Task<IActionResult> Open(Guid id)
    {
        var me = CurrentUserId;
        var n = await db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == me);
        if (n is null) return Redirect("/bildirimler");
        n.ReadAt ??= DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        return LocalRedirect(Services.NotificationService.SafeLink(n.Link));
    }

    [HttpPost("/bildirimler/hepsi-okundu")]
    public async Task<IActionResult> ReadAll()
    {
        var me = CurrentUserId;
        await db.Notifications.Where(n => n.UserId == me && n.ReadAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.ReadAt, DateTimeOffset.UtcNow));
        return Redirect("/bildirimler");
    }
}
