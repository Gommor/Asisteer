using System.Security.Claims;
using Asisteer.Data;
using Asisteer.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

/// <summary>Akademisyen profiline doğrulanmış ORCID iD bağlama. ORCID elle yazılmaz; yalnızca ORCID girişinden gelir.</summary>
[Authorize(Roles = nameof(UserRole.Mentor))]
public class OrcidController(AppDbContext db, AuthSettings settings) : AppController
{
    [HttpPost("/akademisyen/orcid/baglan")]
    public IActionResult Connect()
    {
        if (!settings.OrcidEnabled)
        {
            FlashError("ORCID bağlantısı henüz ayarlı değil.");
            return Redirect("/akademisyen/profil/duzenle");
        }
        return Challenge(new AuthenticationProperties { RedirectUri = "/akademisyen/orcid/tamam" }, OrcidService.Scheme);
    }

    [HttpGet("/akademisyen/orcid/tamam")]
    public async Task<IActionResult> Complete()
    {
        var external = await HttpContext.AuthenticateAsync(AuthSettings.ExternalScheme);
        await HttpContext.SignOutAsync(AuthSettings.ExternalScheme);
        var orcid = external.Principal?.FindFirstValue(OrcidService.Claim);
        if (!external.Succeeded || !OrcidService.IsValidId(orcid))
        {
            FlashError("ORCID bağlantısı tamamlanamadı. Yeniden dene.");
            return Redirect("/akademisyen/profil/duzenle");
        }
        var me = CurrentUserId;
        if (await db.MentorProfiles.AnyAsync(m => m.OrcidId == orcid && m.UserId != me))
        {
            FlashError("Bu ORCID iD başka bir akademisyen profiline bağlı.");
            return Redirect("/akademisyen/profil/duzenle");
        }
        await db.MentorProfiles.Where(m => m.UserId == me).ExecuteUpdateAsync(s => s
            .SetProperty(m => m.OrcidId, orcid)
            .SetProperty(m => m.OrcidVerifiedAt, DateTimeOffset.UtcNow));
        Flash("ORCID iD profiline bağlandı; profilinde doğrulanmış olarak ve yayın listesiyle görünür.");
        return Redirect("/akademisyen/profil/duzenle");
    }

    [HttpPost("/akademisyen/orcid/kaldir")]
    public async Task<IActionResult> Remove()
    {
        var me = CurrentUserId;
        await db.MentorProfiles.Where(m => m.UserId == me).ExecuteUpdateAsync(s => s
            .SetProperty(m => m.OrcidId, (string?)null)
            .SetProperty(m => m.OrcidVerifiedAt, (DateTimeOffset?)null));
        Flash("ORCID bağlantısı kaldırıldı.");
        return Redirect("/akademisyen/profil/duzenle");
    }
}
