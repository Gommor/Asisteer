using System.Globalization;

namespace Asisteer.Data;

/// <summary>Eğitim kaydının düzeyi.</summary>
public enum EducationLevel { Associate = 0, Bachelor = 1, Master = 2, PhD = 3, Other = 4 }

/// <summary>Deneyimin türü: akademik görev, sektör deneyimi ya da diğer.</summary>
public enum ExperienceKind { Academic = 0, Industry = 1, Other = 2 }

/// <summary>Akademisyen profilindeki bir eğitim kaydı (lisans, yüksek lisans, doktora…). Profilde JSON olarak saklanır.</summary>
public sealed class EducationEntry
{
    public const int MaxEntries = 10;
    public const int MaxText = 160;
    public const int MaxThesis = 300;

    public EducationLevel Level { get; set; }
    /// <summary>Bölüm ya da program ("Bilgisayar Mühendisliği").</summary>
    public string Field { get; set; } = "";
    public string Institution { get; set; } = "";
    public int? StartYear { get; set; }
    public int? EndYear { get; set; }
    /// <summary>Sürüyor: bitiş yılı yok.</summary>
    public bool Ongoing { get; set; }
    public string? Thesis { get; set; }
}

/// <summary>Akademisyen profilindeki bir deneyim kaydı: çalıştığı yer, görevi ve zaman aralığı. Profilde JSON olarak saklanır.</summary>
public sealed class ExperienceEntry
{
    public const int MaxEntries = 15;
    public const int MaxText = 160;
    public const int MaxSummary = 400;

    public string Title { get; set; } = "";
    public string Organization { get; set; } = "";
    /// <summary>Fakülte, bölüm ya da birim (isteğe bağlı).</summary>
    public string? Unit { get; set; }
    public ExperienceKind Kind { get; set; }
    public int? StartYear { get; set; }
    public int? StartMonth { get; set; }
    public int? EndYear { get; set; }
    public int? EndMonth { get; set; }
    /// <summary>Halen bu görevde.</summary>
    public bool Current { get; set; }
    public string? Summary { get; set; }
}

public static class CareerLabels
{
    private static readonly string[] Months = ["Oca", "Şub", "Mar", "Nis", "May", "Haz", "Tem", "Ağu", "Eyl", "Eki", "Kas", "Ara"];

    public static string Label(this EducationLevel v) => v switch
    {
        EducationLevel.Associate => "Ön lisans",
        EducationLevel.Bachelor => "Lisans",
        EducationLevel.Master => "Yüksek lisans",
        EducationLevel.PhD => "Doktora",
        _ => "Diğer",
    };

    public static string Label(this ExperienceKind v) => v switch
    {
        ExperienceKind.Academic => "Akademik",
        ExperienceKind.Industry => "Sektör",
        _ => "Diğer",
    };

    public static string MonthName(int month) => month is >= 1 and <= 12 ? Months[month - 1] : "";

    private static string Point(int? year, int? month) =>
        year is not int y ? "" : month is int m and >= 1 and <= 12 ? $"{Months[m - 1]} {y}" : y.ToString(CultureInfo.InvariantCulture);

    /// <summary>"2017 – 2024", "Ağu 2022 – Şub 2023", "2025 – Halen".</summary>
    public static string Period(this EducationEntry e)
    {
        var start = Point(e.StartYear, null);
        var end = e.Ongoing ? "Devam ediyor" : Point(e.EndYear, null);
        return start.Length > 0 && end.Length > 0 ? $"{start} – {end}" : start.Length > 0 ? start : end;
    }

    public static string Period(this ExperienceEntry e)
    {
        var start = Point(e.StartYear, e.StartMonth);
        var end = e.Current ? "Halen" : Point(e.EndYear, e.EndMonth);
        return start.Length > 0 && end.Length > 0 ? $"{start} – {end}" : start.Length > 0 ? start : end;
    }

    /// <summary>Yeniden eskiye: sürenler önce, sonra bitiş, sonra başlangıç yılı.</summary>
    public static IEnumerable<ExperienceEntry> Ordered(this IEnumerable<ExperienceEntry> items) => items
        .OrderByDescending(e => e.Current)
        .ThenByDescending(e => (e.EndYear ?? e.StartYear ?? 0) * 100 + (e.EndMonth ?? e.StartMonth ?? 0))
        .ThenByDescending(e => (e.StartYear ?? 0) * 100 + (e.StartMonth ?? 0));

    public static IEnumerable<EducationEntry> Ordered(this IEnumerable<EducationEntry> items) => items
        .OrderByDescending(e => e.Ongoing)
        .ThenByDescending(e => e.EndYear ?? e.StartYear ?? 0)
        .ThenByDescending(e => e.Level);
}

/// <summary>
/// Öğrencinin seviyesi ve durumu eğitim kayıtlarının yıllarından çıkar: şu an süren bir üniversite eğitimi varsa
/// öğrenci, yoksa en yüksek bitmiş düzeyden mezun. "Diğer" kayıtlar (değişim programı, kurs) hesaba katılmaz.
/// </summary>
public static class StudyLevel
{
    /// <summary>Bitiş yılı bu yıl olan eğitim, bu aydan önce bitmiş sayılmaz (mezuniyet çoğunlukla Haziran'dadır).</summary>
    public const int GraduationMonth = 7;

    public static (Stage Stage, StudyStatus Status)? FromEducation(IEnumerable<EducationEntry> items, DateTimeOffset now)
    {
        var university = items.Where(e => e.Level != EducationLevel.Other).ToList();
        if (university.Count == 0) return null;

        var current = university.Where(e => IsCurrent(e, now)).ToList();
        if (current.Count > 0) return (ToStage(current.Max(e => e.Level)), StudyStatus.Student);

        var finished = university.Where(e => e.EndYear is not null).ToList();
        if (finished.Count == 0) return null;
        return (ToStage(finished.Max(e => e.Level)), StudyStatus.Graduate);
    }

    public static bool IsCurrent(EducationEntry e, DateTimeOffset now) =>
        e.Ongoing
        || e.EndYear > now.Year
        || (e.EndYear == now.Year && now.Month < GraduationMonth);

    private static Stage ToStage(EducationLevel level) => level switch
    {
        EducationLevel.Associate => Stage.Associate,
        EducationLevel.Master => Stage.Masters,
        EducationLevel.PhD => Stage.PhD,
        _ => Stage.Undergraduate,
    };
}

/// <summary>Öğrencinin projesi (ders, kişisel, yarışma). Profilde JSON olarak saklanır; eşleştirmede kanıt olarak kullanılır.</summary>
public sealed class ProjectEntry
{
    public const int MaxEntries = 10;
    public const int MaxTitle = 160;
    public const int MaxSummary = 400;
    public const int MaxSkills = 10;

    public string Title { get; set; } = "";
    public string? Summary { get; set; }
    /// <summary>Projede kullanılan beceriler (katalogdan ya da serbest).</summary>
    public List<string> Skills { get; set; } = [];
    public string? Url { get; set; }
    public int? Year { get; set; }
}

/// <summary>Sertifika ya da kurs belgesi. İsteğe bağlı olarak bir beceriye bağlanır.</summary>
public sealed class CertificationEntry
{
    public const int MaxEntries = 10;
    public const int MaxText = 160;

    public string Name { get; set; } = "";
    public string? Issuer { get; set; }
    public int? Year { get; set; }
    /// <summary>Belgenin kanıtladığı beceri (ör. "İyi klinik uygulamalar"). Boş olabilir.</summary>
    public string? Skill { get; set; }
}

/// <summary>Yabancı dil ve düzeyi: A1–C2 ya da "Anadil".</summary>
public sealed class LanguageEntry
{
    public const int MaxEntries = 8;
    public static readonly string[] Levels = ["A1", "A2", "B1", "B2", "C1", "C2", "Anadil"];

    public string Name { get; set; } = "";
    public string Level { get; set; } = "";
}
