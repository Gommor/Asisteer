namespace Asisteer.Services;

/// <summary>
/// Uyum etiketi (v2): FitEngine'in 0-100 puanından eşiklerle (FitWeights.BandVeryGood/Good/Weak = 75/55/35) gelir.
/// Puan zaten Gerekli gereksinim cezasını ve koşulları içerir; sert koşulu geçmeyen ilan "uyumsuz"dur.
/// Sıra küçükten büyüğe iyiden kötüye: 0 çok uyumlu, 1 uyumlu, 2 kısmen uyumlu, 3 ilan beceri istememiş, 4 düşük uyum.
/// Öneri listesinde yalnızca 0–3 gösterilir; "Uyumsuz" adı kaldırıldı, 35 altı "Düşük uyum" (kullanıcı kararı 17.12).
/// </summary>
public static class FitScale
{
    public const int VeryGood = 0;
    public const int Good = 1;
    public const int Weak = 2;
    public const int NoSkillsRequested = 3;
    public const int None = 4;

    public static string Label(int band) => Math.Clamp(band, 0, 4) switch
    {
        VeryGood => "Çok uyumlu",
        Good => "Uyumlu",
        Weak => "Kısmen uyumlu",
        NoSkillsRequested => "Beceri belirtilmemiş",
        // Öneri listesinde gösterilmez; ilan sayfasında ve akademisyen görünümünde görünür (kullanıcı kararı 17.12).
        _ => "Düşük uyum",
    };

    public static string Css(int band) => "fit-" + Math.Clamp(band, 0, 4);
}
