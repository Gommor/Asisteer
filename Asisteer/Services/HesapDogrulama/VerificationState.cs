using System.Security.Claims;
using Asisteer.Data;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Services;

/// <summary>
/// Oturumdaki kullanıcı kurum e-postasıyla ya da belgeyle doğrulanmış mı (mavi rozet). Bir istekte bir kez sorgulanır;
/// üst menü, zil ve bildirim sayfası aynı sonucu kullanır.
/// </summary>
public sealed class VerificationState(AppDbContext db, IHttpContextAccessor http)
{
    private bool? _verified;

    public const string VerifyText = "Okul ya da kurum e-postanla (mezunsan belgeyle) doğrulayınca profilinde mavi rozet görünür ve “yalnızca doğrulanmış” filtrelerinde çıkarsın.";

    public async Task<bool> IsVerifiedAsync()
    {
        if (_verified is bool v) return v;
        var user = http.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true || !Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
            return (_verified = true).Value;
        _verified = await db.Users.AsNoTracking()
            .AnyAsync(u => u.Id == id && ((u.EmailVerifiedAt != null && u.VerifiedEmail != null) || u.DocumentVerifiedAt != null));
        return _verified.Value;
    }

    /// <summary>Doğrulama sayfası: kurum e-postası ya da belge.</summary>
    public static string VerifyLink(ClaimsPrincipal user) => "/hesap/dogrulama";
}
