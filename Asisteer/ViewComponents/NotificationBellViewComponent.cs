using System.Security.Claims;
using Asisteer.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.ViewComponents;

/// <summary>Üst menüdeki zil: okunmamış bildirim sayısı ve son beş bildirim.</summary>
public class NotificationBellViewComponent(AppDbContext db, Asisteer.Services.VerificationState verify) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (!Guid.TryParse(UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier), out var me)) return Content("");
        var unread = await db.Notifications.AsNoTracking().CountAsync(n => n.UserId == me && n.ReadAt == null, HttpContext.RequestAborted);
        var latest = await db.Notifications.AsNoTracking().Where(n => n.UserId == me)
            .OrderByDescending(n => n.CreatedAt).Take(5).ToListAsync(HttpContext.RequestAborted);
        var needsVerify = !await verify.IsVerifiedAsync();
        ViewData["NeedsVerify"] = needsVerify;
        ViewData["VerifyLink"] = Asisteer.Services.VerificationState.VerifyLink(UserClaimsPrincipal);
        ViewData["Unread"] = unread + (needsVerify ? 1 : 0);
        return View(latest);
    }
}
