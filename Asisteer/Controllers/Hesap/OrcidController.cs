using System.Security.Claims;
using Asisteer.Data;
using Asisteer.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

/// <summary>
/// Akademisyen ve öğrenci profiline doğrulanmış ORCID iD bağlama (Bildirimler ve hesap sayfası).
/// ORCID elle yazılmaz; yalnızca ORCID girişinden gelir. Bir ORCID iD yalnızca bir profile bağlanabilir.
/// </summary>
[Authorize(Roles = nameof(UserRole.Mentor) + "," + nameof(UserRole.Student))]
public class OrcidController(AppDbContext db, AuthSettings settings) : AppController
{
    private const string Back = "/bildirimler#orcid";

    [HttpPost("/hesap/orcid/baglan")]
    public IActionResult Connect()
    {
        if (!settings.OrcidEnabled)
        {
            FlashError("ORCID bağlantısı henüz ayarlı değil.");
            return Redirect(Back);
        }
        return Challenge(new AuthenticationProperties { RedirectUri = "/hesap/orcid/tamam" }, OrcidService.Scheme);
    }

    [HttpGet("/hesap/orcid/tamam")]
    public async Task<IActionResult> Complete()
    {
        var external = await HttpContext.AuthenticateAsync(AuthSettings.ExternalScheme);
        await HttpContext.SignOutAsync(AuthSettings.ExternalScheme);
        var orcid = external.Principal?.FindFirstValue(OrcidService.Claim);
        if (!external.Succeeded || !OrcidService.IsValidId(orcid))
        {
            FlashError("ORCID bağlantısı tamamlanamadı. Yeniden dene.");
            return Redirect(Back);
        }
        var me = CurrentUserId;
        if (await db.MentorProfiles.AnyAsync(m => m.OrcidId == orcid && m.UserId != me)
            || await db.StudentProfiles.AnyAsync(s => s.OrcidId == orcid && s.UserId != me))
        {
            FlashError("Bu ORCID iD başka bir profile bağlı.");
            return Redirect(Back);
        }

        var now = DateTimeOffset.UtcNow;
        var updated = IsMentor
            ? await db.MentorProfiles.Where(m => m.UserId == me).ExecuteUpdateAsync(s => s
                .SetProperty(m => m.OrcidId, orcid)
                .SetProperty(m => m.OrcidVerifiedAt, now))
            : await db.StudentProfiles.Where(p => p.UserId == me).ExecuteUpdateAsync(s => s
                .SetProperty(p => p.OrcidId, orcid)
                .SetProperty(p => p.OrcidVerifiedAt, now));
        if (updated == 0)
        {
            FlashError("ORCID bağlamak için önce profilini oluştur.");
            return Redirect(Back);
        }
        Flash(IsMentor
            ? "ORCID iD profiline bağlandı; profilinde doğrulanmış olarak ve yayın listesiyle görünür."
            : "ORCID iD profiline bağlandı; profilinde doğrulanmış olarak görünür.");
        return Redirect(Back);
    }

    [HttpPost("/hesap/orcid/kaldir")]
    public async Task<IActionResult> Remove()
    {
        var me = CurrentUserId;
        if (IsMentor)
            await db.MentorProfiles.Where(m => m.UserId == me).ExecuteUpdateAsync(s => s
                .SetProperty(m => m.OrcidId, (string?)null)
                .SetProperty(m => m.OrcidVerifiedAt, (DateTimeOffset?)null));
        else
            await db.StudentProfiles.Where(p => p.UserId == me).ExecuteUpdateAsync(s => s
                .SetProperty(p => p.OrcidId, (string?)null)
                .SetProperty(p => p.OrcidVerifiedAt, (DateTimeOffset?)null));
        Flash("ORCID bağlantısı kaldırıldı.");
        return Redirect(Back);
    }
}
