using System.Security.Claims;
using Asisteer.Data;
using Asisteer.Models;
using Asisteer.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

public class AccountController(AuthService auth, AppDbContext db, IWebHostEnvironment env) : AppController
{
    [HttpGet("/giris")]
    public async Task<IActionResult> Login(string? rol, string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true) return await RedirectAfterLoginAsync(CurrentUserId, returnUrl);
        var role = string.Equals(rol, "akademisyen", StringComparison.OrdinalIgnoreCase) ? UserRole.Mentor : UserRole.Student;
        return View(new LoginVm { Role = role, ReturnUrl = returnUrl });
    }

    [HttpPost("/giris")]
    public async Task<IActionResult> Login(LoginVm vm)
    {
        if (!vm.KvkkAccepted)
            ModelState.AddModelError(nameof(vm.KvkkAccepted), "Devam etmek için aydınlatma metnini okuyup onaylaman gerekir.");
        if (!ModelState.IsValid) return View(vm);

        var result = await auth.RequestLoginAsync(vm.Email, vm.Role, Origin, SafeLocal(vm.ReturnUrl));
        if (!result.Ok)
        {
            ModelState.AddModelError(nameof(vm.Email), result.Error!);
            return View(vm);
        }

        return View("LinkSent", new LinkSentVm
        {
            Email = vm.Email.Trim(),
            EmailSent = result.EmailSent,
            DevLink = env.IsDevelopment() && !result.EmailSent ? result.Link : null,
        });
    }

    // E-posta tarayıcıları bağlantıyı önceden açabildiği için GET yalnızca onay sayfası gösterir; anahtarı POST tüketir.
    [HttpGet("/giris/dogrula")]
    public IActionResult Verify(string? token, string? returnUrl) =>
        View(new VerifyVm { Token = token ?? "", ReturnUrl = SafeLocal(returnUrl) });

    [HttpPost("/giris/dogrula")]
    public async Task<IActionResult> VerifyPost(VerifyVm vm)
    {
        var user = await auth.ConsumeAsync(vm.Token);
        if (user is null)
        {
            FlashError("Bu giriş bağlantısı geçersiz ya da süresi dolmuş. Yeni bir bağlantı iste.");
            return RedirectToAction(nameof(Login));
        }

        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
        ], CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true });
        return await RedirectAfterLoginAsync(user.Id, vm.ReturnUrl);
    }

    [Authorize, HttpPost("/cikis")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Redirect("/");
    }

    private string? SafeLocal(string? url) => !string.IsNullOrEmpty(url) && Url.IsLocalUrl(url) ? url : null;

    private async Task<IActionResult> RedirectAfterLoginAsync(Guid userId, string? returnUrl)
    {
        var user = await db.Users.AsNoTracking()
            .Include(u => u.StudentProfile).Include(u => u.MentorProfile)
            .FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null) return Redirect("/");

        var onboarded = user.Role == UserRole.Student ? user.StudentProfile?.PublishedAt != null : user.MentorProfile != null;
        if (!onboarded) return Redirect(user.Role == UserRole.Student ? "/ogrenci/profil" : "/akademisyen/profil");

        var safe = SafeLocal(returnUrl);
        if (safe is not null) return LocalRedirect(safe);
        return Redirect(user.Role == UserRole.Student ? "/ogrenci" : "/akademisyen");
    }
}
