using Asisteer.Data;
using Asisteer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

/// <summary>Profil rozeti için kurumsal e-posta doğrulama. Giriş akışına dokunmaz.</summary>
public class VerificationController(EmailVerificationService verify, DocumentVerificationService docs, AppDbContext db) : AppController
{
    public sealed class PageVm
    {
        public User User { get; init; } = null!;
        public VerificationRequest? Pending { get; init; }
        public VerificationRequest? LastRejected { get; init; }
        public string? EmailError { get; init; }
        public string? EmailDraft { get; init; }
        public string? DocError { get; init; }
        public VerificationDocKind Kind { get; init; }
        public string? Note { get; init; }
        public string? Link { get; init; }
    }

    /// <summary>Doğrulamanın iki yolu bir sayfada: kurum e-postası ya da belge (mezun, kurum dışı araştırmacı).</summary>
    [Authorize, HttpGet("/hesap/dogrulama")]
    public async Task<IActionResult> Page(CancellationToken ct) => View(await BuildAsync(null, null, ct));

    [Authorize, HttpPost("/hesap/dogrulama/belge"), EnableRateLimiting(RateLimits.Auth), RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> SubmitDocument(VerificationDocKind tur, string? aciklama, string? baglanti, IFormFile? belge, CancellationToken ct)
    {
        var result = await docs.SubmitAsync(CurrentUserId, tur, aciklama, baglanti, belge, ct);
        if (result.Ok)
        {
            Flash(result.Text);
            return Redirect("/hesap/dogrulama");
        }
        Response.StatusCode = StatusCodes.Status400BadRequest;
        return View("Page", await BuildAsync(result.Text, (tur, aciklama, baglanti), ct));
    }

    private async Task<PageVm> BuildAsync(string? docError, (VerificationDocKind Kind, string? Note, string? Link)? draft, CancellationToken ct)
    {
        var me = CurrentUserId;
        var user = await db.Users.AsNoTracking().FirstAsync(u => u.Id == me, ct);
        var requests = await db.VerificationRequests.AsNoTracking().Where(r => r.UserId == me)
            .OrderByDescending(r => r.CreatedAt).Take(5).ToListAsync(ct);
        _ = TempData["DogrulamaAc"];
        var emailDraft = TempData["DogrulamaEposta"] as string;
        if (string.IsNullOrWhiteSpace(emailDraft) && InstitutionalEmail.TryAccept(user.Email, out var suggested, out _))
            emailDraft = suggested;
        return new PageVm
        {
            User = user,
            Pending = requests.FirstOrDefault(r => r.Status == VerificationRequestStatus.Pending),
            LastRejected = requests.FirstOrDefault()?.Status == VerificationRequestStatus.Rejected ? requests[0] : null,
            EmailError = TempData["DogrulamaHata"] as string,
            EmailDraft = emailDraft,
            DocError = docError,
            Kind = draft?.Kind ?? (user.Role == UserRole.Mentor ? VerificationDocKind.Institution : VerificationDocKind.Graduate),
            Note = draft?.Note,
            Link = draft?.Link,
        };
    }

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
