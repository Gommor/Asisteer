using System.Text.RegularExpressions;

namespace Asisteer.Services;

/// <summary>
/// Uyum açıklamaları öğrenciye hitapla üretilir ("Sertifikan var", "becerilerin hepsi sende"). Akademisyen aynı
/// raporu adayın hakkında okur; bu dönüşüm metni üçüncü şahsa çevirir. Kalıplar FitEngine'deki cümlelerle eşleşir;
/// oraya yeni cümle eklenirse buraya da eklenmeli.
/// </summary>
public static partial class FitWording
{
    private static readonly (Regex Pattern, string Replacement)[] Rules =
    [
        (new(@"^(.+) çalışmayı kabul etmiyorsun\."), "Aday $1 çalışmayı kabul etmiyor."),
        (new(@"taşınmaya açık değilsin"), "aday taşınmaya açık değil"),
        (new(@"\bsen (\d+) saat ayırabiliyorsun"), "aday $1 saat ayırabiliyor"),
        (new(@"Haftalık ayırabileceğin süre"), "Haftalık ayırabileceği süre"),
        (new(@"^Başvuramazsın: "), "Başvuramaz: "),
        (new(@"İlan bölümüne açık değil"), "İlan adayın bölümüne açık değil"),
        (new(@"\bsenin\b"), "adayın"),
        (new(@"^Sende "), "Adayda "),
        (new(@"^Becerilerinde var"), "Adayın becerilerinde var"),
        (new(@"\bsende\b"), "adayda"),
        (new(@"Profilindeki ilgi alanları"), "Adayın ilgi alanları"),
        (new(@"\bprofilinde\b"), "adayın profilinde"),
        (new(@"\bprojenden\b"), "projesinden"),
        (new(@"\bsertifikandan\b"), "sertifikasından"),
        (new(@"\bbecerinden\b"), "becerisinden"),
        (new(@"\bProfilinde\b"), "Adayın profilinde"),
        (new(@"projende kullanmışsın"), "projesinde kullanmış"),
        (new(@"\bprojende\b"), "projesinde"),
        (new(@"\bprojen\b"), "projesi"),
        (new(@"\bSertifikan\b"), "Sertifikası"),
        (new(@"\bsertifikanla\b"), "sertifikasıyla"),
        (new(@"\bsertifikan\b"), "sertifikası"),
        (new(@"\bİlgi alanın\b"), "İlgi alanı"),
        (new(@"\beğitim alanınla\b"), "eğitim alanıyla"),
        (new(@"\bbölümünle\b"), "bölümüyle"),
        (new(@"kullandıysan becerilerine ekle"), "kullandıysa becerilerine ekleyebilir"),
        (new(@"\b([Dd])eneyimin\b"), "$1eneyimi"),
        (new(@"\bBölümün\b"), "Bölümü"),
        (new(@"\bEğitimin\b"), "Eğitimi"),
        (new(@"\btanıtımın\b"), "tanıtımı"),
        (new(@"taşınman gerekir"), "taşınması gerekir"),
        (new(@"gidip gelmen gerekir"), "gidip gelmesi gerekir"),
        (new(@"\bşehrinle\b"), "şehriyle"),
        (new(@"\bprofilinle\b"), "profiliyle"),
        (new(@"\bprojenle\b"), "projesiyle"),
        (new(@"\bdeneyiminle\b"), "deneyimiyle"),
        (new(@"\bhedefinle\b"), "hedefiyle"),
        (new(@"\btezinle\b"), "teziyle"),
        (new(@"\btanıtımınla\b"), "tanıtımıyla"),
        (new(@"Bunları eklersen ilanlar konuna göre de sıralanır"), "Bunları eklerse ilanlar konusuna göre de sıralanır"),
        (new(@"\btezin\b"), "tezi"),
        (new(@"\bhedefin\b"), "hedefi"),
        (new(@"\beğitim alanın\b"), "eğitim alanı"),
        (new(@"\bbölümün\b"), "bölümü"),
    ];

    /// <summary>Öğrenciye yazılmış açıklamayı akademisyen için üçüncü şahsa çevirir.</summary>
    public static string ThirdPerson(string? text)
    {
        if (string.IsNullOrEmpty(text)) return text ?? "";
        foreach (var (pattern, replacement) in Rules) text = pattern.Replace(text, replacement);
        return text;
    }
}
