namespace Asisteer.Services;

/// <summary>İki şehrin birbirine yakınlığı. Sıra yakından uzağa.</summary>
public enum Proximity
{
    /// <summary>Aynı şehir.</summary>
    Same,
    /// <summary>En fazla 150 km: hibrit çalışma için gidip gelinebilir (İstanbul–Kocaeli, Ankara–Kırıkkale).</summary>
    Near,
    /// <summary>Aynı coğrafi bölge ya da en fazla 300 km.</summary>
    Region,
    /// <summary>Daha uzak ya da şehir bilinmiyor.</summary>
    Far,
}

/// <summary>
/// 81 ilin merkez koordinatı ve coğrafi bölgesi; iki il arası kuş uçuşu mesafe. Veritabanı kullanmaz.
/// Koordinatlar il merkezinin yaklaşık konumudur; kademeler (150 km, 300 km) için bu doğruluk yeterlidir.
/// </summary>
public static class CityDistance
{
    public const double NearKm = 150;
    public const double RegionKm = 300;

    /// <summary>Yerinde ilanda her gün gidip gelinebilecek en uzak mesafe (Kocaeli–Sakarya gibi).</summary>
    public const double DailyCommuteKm = 90;

    private static readonly (string City, double Lat, double Lon, string Region)[] Data =
    [
        ("Adana", 37.00, 35.32, "Akdeniz"), ("Adıyaman", 37.76, 38.28, "Güneydoğu"), ("Afyonkarahisar", 38.76, 30.54, "Ege"),
        ("Ağrı", 39.72, 43.05, "Doğu"), ("Aksaray", 38.37, 34.03, "İç Anadolu"), ("Amasya", 40.65, 35.83, "Karadeniz"),
        ("Ankara", 39.93, 32.86, "İç Anadolu"), ("Antalya", 36.90, 30.70, "Akdeniz"), ("Ardahan", 41.11, 42.70, "Doğu"),
        ("Artvin", 41.18, 41.82, "Karadeniz"), ("Aydın", 37.85, 27.85, "Ege"), ("Balıkesir", 39.65, 27.88, "Marmara"),
        ("Bartın", 41.64, 32.34, "Karadeniz"), ("Batman", 37.89, 41.13, "Güneydoğu"), ("Bayburt", 40.26, 40.23, "Karadeniz"),
        ("Bilecik", 40.14, 29.98, "Marmara"), ("Bingöl", 38.88, 40.50, "Doğu"), ("Bitlis", 38.40, 42.11, "Doğu"),
        ("Bolu", 40.74, 31.61, "Karadeniz"), ("Burdur", 37.72, 30.29, "Akdeniz"), ("Bursa", 40.19, 29.06, "Marmara"),
        ("Çanakkale", 40.15, 26.41, "Marmara"), ("Çankırı", 40.60, 33.62, "İç Anadolu"), ("Çorum", 40.55, 34.95, "Karadeniz"),
        ("Denizli", 37.78, 29.09, "Ege"), ("Diyarbakır", 37.91, 40.24, "Güneydoğu"), ("Düzce", 40.84, 31.16, "Karadeniz"),
        ("Edirne", 41.68, 26.56, "Marmara"), ("Elazığ", 38.68, 39.22, "Doğu"), ("Erzincan", 39.75, 39.49, "Doğu"),
        ("Erzurum", 39.90, 41.27, "Doğu"), ("Eskişehir", 39.78, 30.52, "İç Anadolu"), ("Gaziantep", 37.07, 37.38, "Güneydoğu"),
        ("Giresun", 40.91, 38.39, "Karadeniz"), ("Gümüşhane", 40.46, 39.48, "Karadeniz"), ("Hakkari", 37.57, 43.74, "Doğu"),
        ("Hatay", 36.20, 36.16, "Akdeniz"), ("Iğdır", 39.92, 44.05, "Doğu"), ("Isparta", 37.76, 30.55, "Akdeniz"),
        ("İstanbul", 41.01, 28.98, "Marmara"), ("İzmir", 38.42, 27.14, "Ege"), ("Kahramanmaraş", 37.58, 36.94, "Akdeniz"),
        ("Karabük", 41.20, 32.62, "Karadeniz"), ("Karaman", 37.18, 33.22, "İç Anadolu"), ("Kars", 40.60, 43.10, "Doğu"),
        ("Kastamonu", 41.38, 33.78, "Karadeniz"), ("Kayseri", 38.73, 35.49, "İç Anadolu"), ("Kırıkkale", 39.85, 33.51, "İç Anadolu"),
        ("Kırklareli", 41.73, 27.22, "Marmara"), ("Kırşehir", 39.15, 34.16, "İç Anadolu"), ("Kilis", 36.72, 37.12, "Güneydoğu"),
        ("Kocaeli", 40.77, 29.92, "Marmara"), ("Konya", 37.87, 32.49, "İç Anadolu"), ("Kütahya", 39.42, 29.98, "Ege"),
        ("Malatya", 38.35, 38.31, "Doğu"), ("Manisa", 38.61, 27.43, "Ege"), ("Mardin", 37.31, 40.74, "Güneydoğu"),
        ("Mersin", 36.81, 34.64, "Akdeniz"), ("Muğla", 37.22, 28.36, "Ege"), ("Muş", 38.74, 41.49, "Doğu"),
        ("Nevşehir", 38.62, 34.71, "İç Anadolu"), ("Niğde", 37.97, 34.68, "İç Anadolu"), ("Ordu", 40.98, 37.88, "Karadeniz"),
        ("Osmaniye", 37.07, 36.25, "Akdeniz"), ("Rize", 41.02, 40.52, "Karadeniz"), ("Sakarya", 40.78, 30.40, "Marmara"),
        ("Samsun", 41.29, 36.33, "Karadeniz"), ("Siirt", 37.93, 41.94, "Güneydoğu"), ("Sinop", 42.03, 35.15, "Karadeniz"),
        ("Sivas", 39.75, 37.02, "İç Anadolu"), ("Şanlıurfa", 37.16, 38.79, "Güneydoğu"), ("Şırnak", 37.52, 42.46, "Güneydoğu"),
        ("Tekirdağ", 40.98, 27.51, "Marmara"), ("Tokat", 40.31, 36.55, "Karadeniz"), ("Trabzon", 41.00, 39.72, "Karadeniz"),
        ("Tunceli", 39.11, 39.55, "Doğu"), ("Uşak", 38.68, 29.41, "Ege"), ("Van", 38.50, 43.38, "Doğu"),
        ("Yalova", 40.66, 29.27, "Marmara"), ("Yozgat", 39.82, 34.81, "İç Anadolu"), ("Zonguldak", 41.45, 31.79, "Karadeniz"),
    ];

    private static readonly Dictionary<string, (double Lat, double Lon, string Region)> ByName =
        Data.ToDictionary(d => TextUtil.NormalizeCity(d.City), d => (d.Lat, d.Lon, d.Region));

    public static bool IsKnown(string? city) => ByName.ContainsKey(TextUtil.NormalizeCity(city));

    /// <summary>Kuş uçuşu mesafe (km). Şehirlerden biri bilinmiyorsa null.</summary>
    public static double? Km(string? a, string? b)
    {
        if (!ByName.TryGetValue(TextUtil.NormalizeCity(a), out var x) || !ByName.TryGetValue(TextUtil.NormalizeCity(b), out var y))
            return null;
        const double r = 6371;
        double Rad(double d) => d * Math.PI / 180;
        var dLat = Rad(y.Lat - x.Lat);
        var dLon = Rad(y.Lon - x.Lon);
        var h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + Math.Cos(Rad(x.Lat)) * Math.Cos(Rad(y.Lat)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * r * Math.Asin(Math.Min(1, Math.Sqrt(h)));
    }

    public static Proximity Of(string? studentCity, string? listingCity)
    {
        var a = TextUtil.NormalizeCity(studentCity);
        var b = TextUtil.NormalizeCity(listingCity);
        if (a.Length > 0 && a == b) return Proximity.Same;
        if (Km(a, b) is not double km) return Proximity.Far;
        if (km <= NearKm) return Proximity.Near;
        if (km <= RegionKm || ByName[a].Region == ByName[b].Region) return Proximity.Region;
        return Proximity.Far;
    }
}
