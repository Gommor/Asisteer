using System.ComponentModel.DataAnnotations;
using Asisteer.Data;

namespace Asisteer.Models;

public class PasswordLoginVm
{
    [Required(ErrorMessage = "Kullanıcı adını gir."), StringLength(24, MinimumLength = 3, ErrorMessage = "Kullanıcı adı 3-24 karakter olmalı.")]
    public string Username { get; set; } = "";

    [Required(ErrorMessage = "Şifreni gir."), StringLength(72, MinimumLength = 8, ErrorMessage = "Şifre 8-72 karakter olmalı.")]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
    public bool GoogleEnabled { get; set; }
}

public class RegisterVm
{
    [Required(ErrorMessage = "Kullanıcı adını gir."), StringLength(24, MinimumLength = 3, ErrorMessage = "Kullanıcı adı 3-24 karakter olmalı.")]
    public string Username { get; set; } = "";

    [Required(ErrorMessage = "Şifreni gir."), StringLength(72, MinimumLength = 8, ErrorMessage = "Şifre 8-72 karakter olmalı.")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Şifreni yeniden yaz."), Compare(nameof(Password), ErrorMessage = "Şifreler aynı değil.")]
    public string PasswordAgain { get; set; } = "";

    public UserRole Role { get; set; } = UserRole.Student;
    public bool KvkkAccepted { get; set; }
    public string? ReturnUrl { get; set; }
    public bool GoogleEnabled { get; set; }
}
