using Asisteer.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Asisteer.Data;

namespace Asisteer.Controllers;

/// <summary>Profil sayfasındaki hesap bölümü: hesap e-postası, bildirim tercihi, verileri indirme ve hesabı silme.</summary>
[Authorize]
public class SettingsController(AccountEmailService accountEmail, AccountDataService data, AppDbContext db) : AppController
{
    /// <summary>Doğrulanmamış adresi yazar ya da değiştirir.</summary>
    [HttpPost("/hesap/eposta")]
    public async Task<IActionResult> SetEmail(string? eposta, CancellationToken ct)
    {
        var result = await accountEmail.SetUnconfirmedAsync(CurrentUserId, eposta, ct);
        Report(result, eposta, change: false);
        return BackToProfile();
    }

    [HttpPost("/hesap/eposta/dogrula"), EnableRateLimiting(RateLimits.Auth)]
    public async Task<IActionResult> RequestConfirm(CancellationToken ct)
    {
        var result = await accountEmail.RequestConfirmAsync(CurrentUserId, Origin, ct);
        Report(result, null, change: false);
        return BackToProfile();
    }

    /// <summary>Doğrulanmış adresi değiştirme: mevcut şifre istenir, bağlantı yeni adrese gider.</summary>
    [HttpPost("/hesap/eposta/degistir"), EnableRateLimiting(RateLimits.Auth)]
    public async Task<IActionResult> ChangeEmail(string? eposta, string? sifre, CancellationToken ct)
    {
        var result = await accountEmail.RequestChangeAsync(CurrentUserId, eposta, sifre, Origin, ct);
        Report(result, eposta, change: true);
        return BackToProfile();
    }

    [AllowAnonymous, HttpGet("/hesap/eposta/onay")]
    public async Task<IActionResult> OpenConfirm(string? t, CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        ViewData["Action"] = "/hesap/eposta/onay";
        ViewData["Heading"] = "Hesap e-postanı doğrula";
        return View("~/Views/Verification/Confirm.cshtml", await accountEmail.InspectConfirmAsync(t, ct));
    }

    [AllowAnonymous, HttpPost("/hesap/eposta/onay")]
    public async Task<IActionResult> Confirm(string? t, CancellationToken ct)
    {
        var result = await accountEmail.ConfirmAsync(t, ct);
        if (!result.Ok)
        {
            ViewData["Action"] = "/hesap/eposta/onay";
            ViewData["Heading"] = "Hesap e-postanı doğrula";
            return View("~/Views/Verification/Confirm.cshtml", new EmailConfirmVm { Error = result.Text });
        }
        if (result.UserId == CurrentUserId && CurrentUserId != Guid.Empty)
        {
            Flash(result.Text);
            return BackToProfile();
        }
        ViewData["DoneText"] = result.Text + " Giriş yaptığında profilinde onay işareti görünür.";
        return View("~/Views/Verification/Done.cshtml");
    }

    [HttpPost("/hesap/bildirim")]
    public async Task<IActionResult> Notifications(bool bildirim, CancellationToken ct)
    {
        var uid = CurrentUserId;
        await db.Users.Where(u => u.Id == uid).ExecuteUpdateAsync(s => s.SetProperty(u => u.NotifyByEmail, bildirim), ct);
        Flash(bildirim ? "Başvurularınla ilgili gelişmeler e-postayla bildirilecek." : "Başvuru bildirimleri kapatıldı. Hesap güvenliği e-postaları gelmeye devam eder.");
        return BackToProfile();
    }

    [HttpGet("/hesap/verilerim")]
    public async Task<IActionResult> Export(CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        var bytes = await data.ExportAsync(CurrentUserId, ct);
        return File(bytes, "application/json", $"asisteer-verilerim-{DateTime.UtcNow:yyyy-MM-dd}.json");
    }

    [HttpPost("/hesap/sil"), EnableRateLimiting(RateLimits.Auth)]
    public async Task<IActionResult> Delete(string? onayAdi, string? sifre, CancellationToken ct)
    {
        var result = await data.DeleteAsync(CurrentUserId, onayAdi, sifre, ct);
        if (!result.Ok)
        {
            TempData["SilHata"] = result.Text;
            return BackToProfile();
        }
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        Flash(result.Text);
        return Redirect("/");
    }

    private void Report(AccountMessage result, string? draft, bool change)
    {
        if (result.Ok)
        {
            Flash(result.Text);
            return;
        }
        TempData["HesapHata"] = result.Text;
        if (!string.IsNullOrWhiteSpace(draft)) TempData["HesapTaslak"] = draft.Trim();
        if (change) TempData["HesapDegistir"] = "1";
    }

    private IActionResult BackToProfile() =>
        Redirect((IsMentor ? "/akademisyen/profil/duzenle" : "/ogrenci/profil/duzenle") + "#hesap");
}
