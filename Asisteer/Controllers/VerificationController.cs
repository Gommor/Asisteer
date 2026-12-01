using Asisteer.Data;
using Asisteer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Asisteer.Controllers;

/// <summary>Profil rozeti için kurumsal e-posta doğrulama. Giriş akışına dokunmaz.</summary>
public class VerificationController(EmailVerificationService verify) : AppController
{
    [Authorize, HttpPost("/profil/eposta-dogrula")]
    public async Task<IActionResult> RequestEmail(string? eposta, string? donus, CancellationToken ct)
    {
        var result = await verify.RequestAsync(CurrentUserId, eposta, Origin, ct);
        if (result.Ok)
        {
            Flash(result.Text);
        }
        else
        {
            TempData["DogrulamaHata"] = result.Text;
            TempData["DogrulamaAc"] = "1";
            if (!string.IsNullOrWhiteSpace(eposta)) TempData["DogrulamaEposta"] = eposta.Trim();
        }
        return LocalRedirect(SafeReturn(donus));
    }

    [HttpGet("/dogrula/eposta")]
    public async Task<IActionResult> Open(string? t, CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        return View("Confirm", await verify.InspectAsync(t, ct));
    }

    [HttpPost("/dogrula/eposta")]
    public async Task<IActionResult> Confirm(string? t, CancellationToken ct)
    {
        var result = await verify.ConfirmAsync(t, ct);
        if (!result.Ok)
            return View("Confirm", new EmailConfirmVm { Error = result.Text });

        if (result.UserId == CurrentUserId && CurrentUserId != Guid.Empty)
        {
            Flash(result.Text);
            return Redirect(result.Role == UserRole.Mentor ? "/akademisyen/profil" : "/ogrenci/profil");
        }

        return View("Done");
    }

    private string SafeReturn(string? donus)
    {
        if (!string.IsNullOrWhiteSpace(donus)
            && Url.IsLocalUrl(donus)
            && donus.StartsWith('/')
            && !donus.StartsWith("//", StringComparison.Ordinal)
            && !donus.Contains('\\'))
            return donus;
        if (IsMentor) return "/akademisyen/profil";
        if (IsStudent) return "/ogrenci/profil";
        return "/";
    }
}
