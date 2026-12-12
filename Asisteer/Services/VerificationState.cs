using System.Security.Claims;
using Asisteer.Data;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Services;

/// <summary>
/// Oturumdaki kullanıcı kurumsal e-postasıyla doğrulanmış mı (mavi rozet). Bir istekte bir kez sorgulanır;
/// üst menü, zil ve bildirim sayfası aynı sonucu kullanır.
/// </summary>
public sealed class VerificationState(AppDbContext db, IHttpContextAccessor http)
{
    private bool? _verified;

    public const string VerifyText = "Okul ya da kurum e-postanla doğrulayınca profilinde mavi rozet görünür ve “yalnızca doğrulanmış” filtrelerinde çıkarsın.";

    public async Task<bool> IsVerifiedAsync()
    {
        if (_verified is bool v) return v;
        var user = http.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true || !Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
            return (_verified = true).Value;
        _verified = await db.Users.AsNoTracking()
            .AnyAsync(u => u.Id == id && u.EmailVerifiedAt != null && u.VerifiedEmail != null);
        return _verified.Value;
    }

    /// <summary>Doğrulama sayfasının yolu: profil sayfası, doğrulama kutusu açık.</summary>
    public static string VerifyLink(ClaimsPrincipal user)
    {
        var id = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return (user.IsInRole(nameof(UserRole.Mentor)) ? $"/akademisyenler/{id}" : $"/ogrenciler/{id}") + "?dogrula=1";
    }
}
