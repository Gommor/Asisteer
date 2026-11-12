namespace Asisteer.Services;

/// <summary>Uyum kategorisi istenen becerilerin ne kadarının öğrencide olduğuna göre belirlenir. 0 çok uyumlu, 2 az uyumlu.</summary>
public static class FitScale
{
    /// <summary>İlan beceri yazmamışsa veya hiçbiri tutmuyorsa az uyumlu. En az üçte ikisi tutuyorsa çok uyumlu. Arası uyumlu.</summary>
    public static int FromSkills(IReadOnlyCollection<string> studentSkills, IReadOnlyCollection<string> listingSkills)
    {
        if (listingSkills.Count == 0) return 2;
        var matched = listingSkills.Count(ls => studentSkills.Any(ss => MatchService.SkillsMatch(ss, ls)));
        if (matched == 0) return 2;
        if (matched * 3 >= listingSkills.Count * 2) return 0;
        return 1;
    }

    public static string Label(int band) => Math.Clamp(band, 0, 4) switch
    {
        0 => "Çok uyumlu",
        1 => "Uyumlu",
        2 => "Az uyumlu",
        3 => "Uyumsuz",
        _ => "Çok uyumsuz",
    };

    public static string Css(int band) => "fit-" + Math.Clamp(band, 0, 4);
}
