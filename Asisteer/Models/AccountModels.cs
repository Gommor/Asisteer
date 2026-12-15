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

    [Required(ErrorMessage = "E-posta adresini gir."), StringLength(254), EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi gir.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Şifreni gir."), StringLength(72, MinimumLength = 8, ErrorMessage = "Şifre 8-72 karakter olmalı.")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Şifreni yeniden yaz."), Compare(nameof(Password), ErrorMessage = "Şifreler aynı değil.")]
    public string PasswordAgain { get; set; } = "";

    public UserRole Role { get; set; } = UserRole.Student;
    public bool KvkkAccepted { get; set; }
    public string? ReturnUrl { get; set; }
    public bool GoogleEnabled { get; set; }
}

public class ForgotPasswordVm
{
    [Required(ErrorMessage = "E-posta adresini gir."), StringLength(254), EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi gir.")]
    public string Email { get; set; } = "";

    /// <summary>İstek gönderildi; sayfa her durumda aynı cümleyi gösterir.</summary>
    public bool Sent { get; set; }
}

public class ResetPasswordVm
{
    public string? Token { get; set; }

    [Required(ErrorMessage = "Yeni şifreni gir."), StringLength(72, MinimumLength = 8, ErrorMessage = "Şifre 8-72 karakter olmalı.")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Şifreni yeniden yaz."), Compare(nameof(Password), ErrorMessage = "Şifreler aynı değil.")]
    public string PasswordAgain { get; set; } = "";

    /// <summary>Bağlantı geçersizse gösterilen ileti; doluysa form çizilmez.</summary>
    public string? Error { get; set; }

    public string? Username { get; set; }
}

/// <summary>Profil sayfasındaki hesap bölümü: hesap e-postası, bildirim tercihi, veriler.</summary>
public class AccountPanelVm
{
    public string? Email { get; set; }
    public bool Confirmed { get; set; }
    public bool IsGoogle { get; set; }
    public bool HasPassword { get; set; }
    public bool NotifyByEmail { get; set; }

    /// <summary>Formdan dönen hata ya da taslak adres; sayfa yeniden açılınca gösterilir.</summary>
    public string? Error { get; set; }
    public string? Draft { get; set; }

    /// <summary>Doğrulanmış adresi değiştirme formu açık mı.</summary>
    public bool ChangeOpen { get; set; }

    /// <summary>Bağlı ORCID iD (yoksa boş), rol ve sitede ORCID girişinin açık olup olmadığı.</summary>
    public string? OrcidId { get; set; }
    public bool IsMentor { get; set; }
    public bool OrcidEnabled { get; set; }

    public string ReturnPath { get; set; } = "/";
}
