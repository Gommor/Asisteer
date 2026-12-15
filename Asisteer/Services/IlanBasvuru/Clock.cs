namespace Asisteer.Services;

/// <summary>Site Türkiye saatine göre çalışır: son başvuru günü ve "kaç gün kaldı" İstanbul takvimiyle hesaplanır.</summary>
public static class Clock
{
    private static readonly TimeZoneInfo Istanbul = Find();

    private static TimeZoneInfo Find()
    {
        foreach (var id in new[] { "Europe/Istanbul", "Turkey Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        return TimeZoneInfo.CreateCustomTimeZone("TR", TimeSpan.FromHours(3), "Türkiye", "Türkiye");
    }

    public static DateOnly Today(DateTimeOffset now) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, Istanbul).DateTime);

    public static DateOnly Today() => Today(DateTimeOffset.UtcNow);
}

/// <summary>İlan son başvuru kuralları. Veritabanı kullanmaz.</summary>
public static class Deadline
{
    /// <summary>Son gün dahil başvurulabilir; ertesi gün ilan kapanır.</summary>
    public static bool IsPast(DateOnly? applyBy, DateOnly today) => applyBy is DateOnly d && today > d;

    /// <summary>Son güne kalan gün. Son gün 0. Tarih yoksa ya da geçtiyse null.</summary>
    public static int? DaysLeft(DateOnly? applyBy, DateOnly today) =>
        applyBy is DateOnly d && today <= d ? d.DayNumber - today.DayNumber : null;

    /// <summary>Kartta gösterilecek rozet: son 14 gün sayılır, son gün "Bugün son gün".</summary>
    public static string? Badge(DateOnly? applyBy, DateOnly today) => DaysLeft(applyBy, today) switch
    {
        null => null,
        0 => "Bugün son gün",
        1 => "Yarın son gün",
        int n when n <= 14 => $"{n} gün kaldı",
        _ => null,
    };

    /// <summary>Yeni ilan: son 7 gün içinde yayınlandı.</summary>
    public static bool IsNew(DateTimeOffset? publishedAt, DateTimeOffset now) => publishedAt is DateTimeOffset p && now - p < TimeSpan.FromDays(7);
}
