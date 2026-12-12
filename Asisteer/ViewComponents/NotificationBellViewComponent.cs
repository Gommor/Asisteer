using System.Security.Claims;
using Asisteer.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.ViewComponents;

/// <summary>Üst menüdeki zil: okunmamış bildirim sayısı ve son beş bildirim.</summary>
public class NotificationBellViewComponent(AppDbContext db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (!Guid.TryParse(UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier), out var me)) return Content("");
        var unread = await db.Notifications.AsNoTracking().CountAsync(n => n.UserId == me && n.ReadAt == null, HttpContext.RequestAborted);
        var latest = await db.Notifications.AsNoTracking().Where(n => n.UserId == me)
            .OrderByDescending(n => n.CreatedAt).Take(5).ToListAsync(HttpContext.RequestAborted);
        ViewData["Unread"] = unread;
        return View(latest);
    }
}
