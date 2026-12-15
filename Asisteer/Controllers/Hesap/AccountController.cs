using System.Security.Claims;
using Asisteer.Data;
using Asisteer.Models;
using Asisteer.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

public class AccountController(AuthService auth, AccountEmailService accountEmail, AppDbContext db, AuthSettings settings) : AppController
{
    [HttpGet("/giris")]
    public async Task<IActionResult> Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true) return await RedirectAfterLoginAsync(CurrentUserId, returnUrl);
        return View(LoginVm(returnUrl));
    }

    [HttpPost("/giris"), EnableRateLimiting(RateLimits.Auth)]
    public async Task<IActionResult> Login(PasswordLoginVm vm)
    {
        vm.GoogleEnabled = settings.GoogleEnabled;
        vm.ReturnUrl = SafeLocal(vm.ReturnUrl);
        if (!ModelState.IsValid) return View(vm);

        var result = await auth.LoginPasswordAsync(vm.Username, vm.Password);
        if (!result.Ok)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            vm.Password = "";
            return View(vm);
        }

        await SignInAsync(result.User!);
        return await RedirectAfterLoginAsync(result.User!.Id, vm.ReturnUrl);
    }

    [HttpGet("/kayit")]
    public async Task<IActionResult> Register(string? rol, string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true) return await RedirectAfterLoginAsync(CurrentUserId, returnUrl);
        return View(new RegisterVm
        {
            Role = string.Equals(rol, "akademisyen", StringComparison.OrdinalIgnoreCase) ? UserRole.Mentor : UserRole.Student,
            ReturnUrl = SafeLocal(returnUrl),
            GoogleEnabled = settings.GoogleEnabled,
        });
    }

    [HttpPost("/kayit"), EnableRateLimiting(RateLimits.Auth)]
    public async Task<IActionResult> Register(RegisterVm vm)
    {
        Prepare(vm);
        if (!vm.KvkkAccepted)
            ModelState.AddModelError(nameof(vm.KvkkAccepted), "Devam etmek için aydınlatma metnini okuyup onaylaman gerekir.");
        if (!ModelState.IsValid)
        {
            vm.Password = "";
            vm.PasswordAgain = "";
            return View(vm);
        }

        var result = await auth.RegisterPasswordAsync(vm.Username, vm.Email, vm.Password, vm.Role);
        if (!result.Ok)
        {
            ModelState.AddModelError(result.Error!.Contains("e-posta", StringComparison.OrdinalIgnoreCase) ? nameof(vm.Email) : nameof(vm.Username), result.Error!);
            vm.Password = "";
            vm.PasswordAgain = "";
            return View(vm);
        }

        await SignInAsync(result.User!);
        return await RedirectAfterLoginAsync(result.User!.Id, vm.ReturnUrl);
    }

    [HttpPost("/giris/google")]
    public IActionResult GoogleLogin(string? returnUrl) =>
        StartGoogle(signup: false, UserRole.Student, returnUrl);

    [HttpPost("/kayit/google")]
    public IActionResult GoogleRegister(RegisterVm vm)
    {
        ModelState.Clear();
        Prepare(vm);
        if (!vm.KvkkAccepted)
        {
            ModelState.AddModelError(nameof(vm.KvkkAccepted), "Devam etmek için aydınlatma metnini okuyup onaylaman gerekir.");
            vm.Password = "";
            vm.PasswordAgain = "";
            return View("Register", vm);
        }
        return StartGoogle(signup: true, vm.Role, vm.ReturnUrl);
    }

    [HttpGet("/giris/google/tamam")]
    public async Task<IActionResult> GoogleComplete()
    {
        var external = await HttpContext.AuthenticateAsync(AuthSettings.ExternalScheme);
        var principal = external.Principal;
        if (!external.Succeeded || principal is null)
        {
            FlashError("Google girişi tamamlanamadı. Yeniden dene.");
            return RedirectToAction(nameof(Login));
        }

        var items = external.Properties?.Items;
        var signup = Item(items, "signup") == "1";
        var role = Enum.TryParse<UserRole>(Item(items, "role"), out var parsed) ? parsed : UserRole.Student;
        var returnUrl = SafeLocal(Item(items, "returnUrl"));
        var kvkk = Item(items, "kvkk") == "1";
        var subject = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var email = principal.FindFirstValue(ClaimTypes.Email);

        await HttpContext.SignOutAsync(AuthSettings.ExternalScheme);

        if (signup && !kvkk)
        {
            FlashError("Devam etmek için aydınlatma metnini okuyup onaylaman gerekir.");
            return RedirectToAction(nameof(Register));
        }

        var result = await auth.CompleteGoogleAsync(subject, email, EmailVerified(principal), signup, role);
        if (!result.Ok)
        {
            FlashError(result.Error!);
            return Redirect(result.NeedsSignup ? "/kayit" : "/giris");
        }

        await SignInAsync(result.User!);
        return await RedirectAfterLoginAsync(result.User!.Id, returnUrl);
    }

    [HttpGet("/sifremi-unuttum")]
    public IActionResult Forgot()
    {
        if (User.Identity?.IsAuthenticated == true) return Redirect("/");
        return View(new ForgotPasswordVm());
    }

    /// <summary>Kayıt olsun olmasın aynı cevap; e-posta varsa bağlantı gider.</summary>
    [HttpPost("/sifremi-unuttum"), EnableRateLimiting(RateLimits.Auth)]
    public async Task<IActionResult> Forgot(ForgotPasswordVm vm, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(vm);
        await accountEmail.ForgotAsync(vm.Email, Origin, ct);
        return View(new ForgotPasswordVm { Email = vm.Email, Sent = true });
    }

    [HttpGet("/sifre-sifirla")]
    public async Task<IActionResult> Reset(string? t, CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        var (error, username) = await accountEmail.InspectResetAsync(t, ct);
        return View(new ResetPasswordVm { Token = error is null ? t : null, Error = error, Username = username });
    }

    [HttpPost("/sifre-sifirla"), EnableRateLimiting(RateLimits.Auth)]
    public async Task<IActionResult> Reset(ResetPasswordVm vm, CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        if (!ModelState.IsValid)
        {
            var (inspectError, username) = await accountEmail.InspectResetAsync(vm.Token, ct);
            return View(new ResetPasswordVm { Token = inspectError is null ? vm.Token : null, Error = inspectError, Username = username });
        }

        var result = await accountEmail.ResetPasswordAsync(vm.Token, vm.Password, ct);
        if (!result.Ok)
        {
            var (inspectError, username) = await accountEmail.InspectResetAsync(vm.Token, ct);
            var again = new ResetPasswordVm { Token = inspectError is null ? vm.Token : null, Error = inspectError, Username = username };
            if (inspectError is null) ModelState.AddModelError(nameof(vm.Password), result.Text);
            return View(again);
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        Flash(result.Text);
        return Redirect("/giris");
    }

    [Authorize, HttpPost("/cikis")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Redirect("/");
    }

    private IActionResult StartGoogle(bool signup, UserRole role, string? returnUrl)
    {
        if (!settings.GoogleEnabled)
        {
            FlashError("Google girişi henüz ayarlı değil. Kullanıcı adı ve şifreyle devam et.");
            return Redirect(signup ? "/kayit" : "/giris");
        }

        var props = new AuthenticationProperties { RedirectUri = "/giris/google/tamam" };
        props.Items["signup"] = signup ? "1" : "0";
        props.Items["role"] = role.ToString();
        props.Items["kvkk"] = "1";
        props.Items["returnUrl"] = SafeLocal(returnUrl) ?? "";
        return Challenge(props, GoogleDefaults.AuthenticationScheme);
    }

    private PasswordLoginVm LoginVm(string? returnUrl) => new()
    {
        ReturnUrl = SafeLocal(returnUrl),
        GoogleEnabled = settings.GoogleEnabled,
    };

    private void Prepare(RegisterVm vm)
    {
        vm.GoogleEnabled = settings.GoogleEnabled;
        vm.ReturnUrl = SafeLocal(vm.ReturnUrl);
    }

    private static string? Item(IDictionary<string, string?>? items, string key) =>
        items is not null && items.TryGetValue(key, out var value) ? value : null;

    private static bool EmailVerified(ClaimsPrincipal principal)
    {
        var value = principal.FindFirst("email_verified")?.Value ?? principal.FindFirst("verified_email")?.Value;
        return value is null || value.Equals("true", StringComparison.OrdinalIgnoreCase);
    }

    private string? SafeLocal(string? url) => !string.IsNullOrEmpty(url) && Url.IsLocalUrl(url) ? url : null;

    private async Task SignInAsync(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, user.Role.ToString()),
            new(AuthSettings.StampClaim, user.SecurityStamp),
        };
        if (user.IsAdmin) claims.Add(new Claim(ClaimTypes.Role, ModerationController.AdminRole));
        if (!string.IsNullOrWhiteSpace(user.Email))
            claims.Add(new Claim(ClaimTypes.Email, user.Email));

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
            new AuthenticationProperties { IsPersistent = true });
    }

    private async Task<IActionResult> RedirectAfterLoginAsync(Guid userId, string? returnUrl)
    {
        var user = await db.Users.AsNoTracking()
            .Include(u => u.StudentProfile).Include(u => u.MentorProfile)
            .FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null) return Redirect("/");

        var onboarded = user.Role == UserRole.Student ? user.StudentProfile?.PublishedAt != null : user.MentorProfile?.PublishedAt != null;
        if (!onboarded) return Redirect(user.Role == UserRole.Student ? "/ogrenci/baslangic" : "/akademisyen/baslangic");

        var safe = SafeLocal(returnUrl);
        if (safe is not null) return LocalRedirect(safe);
        return Redirect(user.Role == UserRole.Student ? "/ogrenci" : "/akademisyen");
    }
}
