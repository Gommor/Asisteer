using Asisteer.Data;

namespace Asisteer.Services;

/// <summary>
/// İsimsiz ilk inceleme: ilanda açıksa akademisyen adayın adını, üniversitesini, iletişim bilgilerini, CV'sini ve tam
/// profilini, "Adayı göster" diyene ya da başvuruyu kabul edene kadar görmez. Değerlendirme beceri, uyum ve cevaplarla
/// başlar; ad ve kurum önyargısını azaltır. Reddedilen başvuru isimsiz kalır.
/// </summary>
public static class BlindReview
{
    public static bool Hidden(bool listingBlind, Application a) =>
        listingBlind && a.RevealedAt is null && a.Status != ApplicationStatus.Accepted;

    /// <summary>Başvuru kimliğinden türeyen kısa takma ad: "Aday 7F3A". Aynı başvuru hep aynı adı alır.</summary>
    public static string Alias(Application a) => "Aday " + a.Id.ToString("N")[^4..].ToUpperInvariant();

    public static string Name(bool listingBlind, Application a, string? fullName, string fallback) =>
        Hidden(listingBlind, a) ? Alias(a) : string.IsNullOrWhiteSpace(fullName) ? fallback : fullName;
}
