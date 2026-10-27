using System.Security.Claims;
using Asisteer.Data;
using Microsoft.AspNetCore.Mvc;

namespace Asisteer.Controllers;

/// <summary>Ortak yardımcılar: oturumdaki kullanıcı ve kullanıcıya gösterilen mesajlar.</summary>
public abstract class AppController : Controller
{
    protected Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

    protected bool IsStudent => User.IsInRole(nameof(UserRole.Student));
    protected bool IsMentor => User.IsInRole(nameof(UserRole.Mentor));

    protected void Flash(string message) => TempData["Ok"] = message;
    protected void FlashError(string message) => TempData["Hata"] = message;

    protected string Origin => $"{Request.Scheme}://{Request.Host}";
}
