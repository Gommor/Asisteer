using System.Security.Claims;
using Asisteer.Data;
using Asisteer.Models;
using Asisteer.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.ViewComponents;

/// <summary>
/// Profil başlığındaki rozet. Mavi rozet herkese görünür. Gri rozet ve doğrulama penceresi yalnızca
/// profilin sahibine çizilir; başkasının sayfasında onaylanmamış rozet hiç yoktur.
/// </summary>
public class VerifiedBadgeViewComponent(AppDbContext db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(Guid userId)
    {
        if (userId == Guid.Empty) return Content("");

        var user = await db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.Role, u.Email, u.VerifiedEmail, u.EmailVerifiedAt, u.DocumentVerifiedAt, u.DocumentVerifiedKind })
            .FirstOrDefaultAsync(HttpContext.RequestAborted);
        if (user is null) return Content("");

        var viewerRaw = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        var isSelf = Guid.TryParse(viewerRaw, out var viewer) && viewer == userId;
        var byEmail = user.EmailVerifiedAt is not null && !string.IsNullOrWhiteSpace(user.VerifiedEmail);
        var verified = byEmail || user.DocumentVerifiedAt is not null;
        var mark = EmailVerificationRules.Mark(verified, isSelf);
        if (mark == VerificationMark.Hidden) return Content("");

        string? error = null;
        string? draft = null;
        var open = false;
        if (isSelf)
        {
            error = TempData["DogrulamaHata"] as string;
            draft = TempData["DogrulamaEposta"] as string;
            open = TempData["DogrulamaAc"] as string == "1";
            if (string.IsNullOrWhiteSpace(draft) && InstitutionalEmail.TryAccept(user.Email, out var suggested, out _)
                && !string.Equals(suggested, user.VerifiedEmail, StringComparison.Ordinal))
                draft = suggested;
        }

        var path = HttpContext.Request.Path.Value;
        if (string.IsNullOrEmpty(path) || !path.StartsWith('/') || path.StartsWith("//", StringComparison.Ordinal))
            path = "/";

        return View(new VerificationBadgeVm
        {
            Mark = mark,
            IsSelf = isSelf,
            Tip = mark == VerificationMark.Blue ? DocumentVerificationRules.BadgeTip(user.Role, byEmail, user.DocumentVerifiedKind) : EmailVerificationRules.GrayTip,
            DocumentKind = !byEmail && user.DocumentVerifiedAt is not null ? user.DocumentVerifiedKind : null,
            VerifiedEmail = isSelf ? user.VerifiedEmail : null,
            DraftEmail = draft,
            Error = error,
            Open = open,
            ReturnPath = path,
        });
    }
}
