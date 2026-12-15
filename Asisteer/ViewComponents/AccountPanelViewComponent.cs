using System.Security.Claims;
using Asisteer.Data;
using Asisteer.Models;
using Asisteer.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.ViewComponents;

/// <summary>Profil düzenleme sayfasının altındaki hesap bölümü. Yalnızca oturumdaki kullanıcının kendi hesabı için çizilir.</summary>
public class AccountPanelViewComponent(AppDbContext db, AuthSettings auth) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (!Guid.TryParse(UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Content("");

        var user = await db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new
            {
                u.Email, u.AccountEmailConfirmedAt, u.GoogleSubject, u.PasswordHash, u.NotifyByEmail, u.Username, u.Role,
                Orcid = u.Role == UserRole.Mentor
                    ? (u.MentorProfile == null ? null : u.MentorProfile.OrcidId)
                    : (u.StudentProfile == null ? null : u.StudentProfile.OrcidId),
            })
            .FirstOrDefaultAsync(HttpContext.RequestAborted);
        if (user is null) return Content("");

        ViewData["SilHata"] = TempData["SilHata"] as string;
        ViewData["Username"] = user.Username;
        return View(new AccountPanelVm
        {
            Email = user.Email,
            Confirmed = user.AccountEmailConfirmedAt is not null,
            IsGoogle = user.GoogleSubject is not null,
            HasPassword = user.PasswordHash is not null,
            NotifyByEmail = user.NotifyByEmail,
            Error = TempData["HesapHata"] as string,
            Draft = TempData["HesapTaslak"] as string,
            ChangeOpen = TempData["HesapDegistir"] as string == "1",
            OrcidId = user.Orcid,
            IsMentor = user.Role == UserRole.Mentor,
            OrcidEnabled = auth.OrcidEnabled,
        });
    }
}
