using System.ComponentModel.DataAnnotations;
using Asisteer.Data;

namespace Asisteer.Models;

public class LoginVm
{
    [Required(ErrorMessage = "E-posta adresini gir."), EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi gir."), MaxLength(254)]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    public UserRole Role { get; set; } = UserRole.Student;

    public bool KvkkAccepted { get; set; }

    public string? ReturnUrl { get; set; }
}

public class LinkSentVm
{
    public string Email { get; set; } = "";
    public bool EmailSent { get; set; }

    /// <summary>Yalnızca geliştirme ortamında ve SMTP ayarlı değilken gösterilir.</summary>
    public string? DevLink { get; set; }
}

public class VerifyVm
{
    public string Token { get; set; } = "";
    public string? ReturnUrl { get; set; }
}
