namespace Asisteer.Services;

/// <summary>İlanın istediği becerilerden kaçının öğrencide karşılığı olduğu.</summary>
public readonly record struct SkillCoverage(int Matched, int Requested)
{
    public double Ratio => Requested == 0 ? 0 : (double)Matched / Requested;
}

/// <summary>
/// Uyum etiketi istenen becerilerin ne kadarının öğrencide olduğuna göre belirlenir. Sıra küçükten büyüğe iyiden kötüye:
/// 0 çok uyumlu (en az üçte iki), 1 uyumlu (en az yarısı), 2 az uyumlu (en az biri), 3 ilan beceri istememiş,
/// 4 uyumsuz (hiçbiri). Uyumsuz ilanlar öğrencinin önerilerinde ayrı, katlanmış bölümde durur.
/// Sayfalarda gösterilen etiket MatchService.FitBand ile hesaplanır: saat ya da konum ciddi yetersizse bir kademe düşer.
/// </summary>
public static class FitScale
{
    public const int VeryGood = 0;
    public const int Good = 1;
    public const int Weak = 2;
    public const int NoSkillsRequested = 3;
    public const int None = 4;

    public static SkillCoverage Coverage(IReadOnlyCollection<string> studentSkills, IReadOnlyCollection<string> listingSkills)
    {
        var matched = listingSkills.Count(ls => studentSkills.Any(ss => MatchService.SkillsMatch(ss, ls)));
        return new SkillCoverage(matched, listingSkills.Count);
    }

    public static int FromSkills(IReadOnlyCollection<string> studentSkills, IReadOnlyCollection<string> listingSkills) =>
        FromCoverage(Coverage(studentSkills, listingSkills));

    public static int FromCoverage(SkillCoverage c)
    {
        if (c.Requested == 0) return NoSkillsRequested;
        if (c.Matched == 0) return None;
        if (c.Matched * 3 >= c.Requested * 2) return VeryGood;
        if (c.Matched * 2 >= c.Requested) return Good;
        return Weak;
    }

    /// <summary>Bir kademe aşağı: Çok uyumlu → Uyumlu, Uyumlu → Az uyumlu. Diğerleri değişmez.</summary>
    public static int Lower(int band) => band switch
    {
        VeryGood => Good,
        Good => Weak,
        _ => band,
    };

    public static string Label(int band) => Math.Clamp(band, 0, 4) switch
    {
        VeryGood => "Çok uyumlu",
        Good => "Uyumlu",
        Weak => "Az uyumlu",
        NoSkillsRequested => "Beceri belirtilmemiş",
        _ => "Uyumsuz",
    };

    public static string Css(int band) => "fit-" + Math.Clamp(band, 0, 4);
}
