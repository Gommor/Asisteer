namespace Asisteer.Services;

/// <summary>İlanın istediği becerilerden kaçının öğrencide karşılığı olduğu.</summary>
public readonly record struct SkillCoverage(int Matched, int Requested)
{
    public double Ratio => Requested == 0 ? 0 : (double)Matched / Requested;
}

/// <summary>Uyum kategorisi istenen becerilerin ne kadarının öğrencide olduğuna göre belirlenir. 0 çok uyumlu, 2 az uyumlu.</summary>
public static class FitScale
{
    public static SkillCoverage Coverage(IReadOnlyCollection<string> studentSkills, IReadOnlyCollection<string> listingSkills)
    {
        var matched = listingSkills.Count(ls => studentSkills.Any(ss => MatchService.SkillsMatch(ss, ls)));
        return new SkillCoverage(matched, listingSkills.Count);
    }

    /// <summary>İlan beceri yazmamışsa veya hiçbiri tutmuyorsa az uyumlu. En az üçte ikisi tutuyorsa çok uyumlu. Arası uyumlu.</summary>
    public static int FromSkills(IReadOnlyCollection<string> studentSkills, IReadOnlyCollection<string> listingSkills)
    {
        var coverage = Coverage(studentSkills, listingSkills);
        if (coverage.Requested == 0 || coverage.Matched == 0) return 2;
        if (coverage.Matched * 3 >= coverage.Requested * 2) return 0;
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
