using Asisteer.Data;

namespace Asisteer.Services;

/// <summary>İlan gereksiniminin önemi. Kaynak: LinkedIn, Indeed, ESCO ve O*NET'teki iki düzeyli ayrım (belge Bölüm 6.1).</summary>
public enum Importance { Required = 0, Preferred = 1 }

/// <summary>İlanın bir gereksinimi: beceri, önemi ve isteğe bağlı asgari deneyim süresi (ay).</summary>
public sealed class ListingRequirement
{
    public const int MaxRequirements = 15;

    public string Skill { get; set; } = "";
    public Importance Importance { get; set; } = Importance.Required;
    /// <summary>En az kaç ay deneyim. Sitede girilmez; yalnızca 2.4.2 karşılaştırmasında (F3) kullanılır.</summary>
    public int? MinMonths { get; set; }
}

/// <summary>İlanın konumu: şehir ve isteğe bağlı ilçe. İlçe yalnızca gösterilir; mesafe şehir merkezinden hesaplanır.</summary>
public sealed class ListingLocation
{
    public const int MaxLocations = 5;

    public string City { get; set; } = "";
    public string? District { get; set; }

    public override string ToString() => string.IsNullOrWhiteSpace(District) ? City : $"{City} ({District})";
}

/// <summary>Eşleştirme motorunun aday girdisi. Sitede profilden, değerlendirmede test kümesinden kurulur.</summary>
public sealed record CandidateInput
{
    public Stage Stage { get; init; }
    public StudyStatus Status { get; init; }
    public int? DepartmentId { get; init; }
    public string Department { get; init; } = "";
    public string City { get; init; } = "";
    public bool CanRelocate { get; init; }
    public int HoursPerWeek { get; init; }
    public WorkModes AcceptedModes { get; init; }
    public IReadOnlyList<string> Skills { get; init; } = [];
    public IReadOnlyList<LanguageEntry> Languages { get; init; } = [];
    public string Goal { get; init; } = "";
    public string? Bio { get; init; }
    public IReadOnlyList<EducationEntry> Education { get; init; } = [];
    public IReadOnlyList<ExperienceEntry> Experience { get; init; } = [];
    public IReadOnlyList<ProjectEntry> Projects { get; init; } = [];
    public IReadOnlyList<CertificationEntry> Certifications { get; init; } = [];

    public string LevelKey => $"{Stage}:{Status}";

    public static CandidateInput From(StudentProfile s) => new()
    {
        Stage = s.Stage,
        Status = s.Status,
        DepartmentId = s.DepartmentId,
        Department = s.DepartmentLabel,
        City = s.City,
        CanRelocate = s.CanRelocate,
        HoursPerWeek = s.HoursPerWeek,
        AcceptedModes = s.AcceptedModes,
        Skills = s.Skills,
        Languages = s.Languages,
        Goal = s.Goal,
        Bio = s.Bio,
        Education = s.Education,
        Experience = s.Experience,
        Projects = s.Projects,
        Certifications = s.Certifications,
    };
}

/// <summary>Eşleştirme motorunun ilan girdisi.</summary>
public sealed record ListingInput
{
    public string Title { get; init; } = "";
    public string Description { get; init; } = "";
    public IReadOnlyList<string> CandidateLevels { get; init; } = [];
    /// <summary>Bölüm kimlikleri (sitede). Boşsa ve <see cref="DepartmentNames"/> de boşsa tüm bölümlere açık.</summary>
    public IReadOnlyList<int> DepartmentIds { get; init; } = [];
    /// <summary>Bölüm adları (değerlendirme kümesinde kimlik yerine ad kullanılır).</summary>
    public IReadOnlyList<string> DepartmentNames { get; init; } = [];
    public IReadOnlyList<ListingRequirement> Requirements { get; init; } = [];
    public int HoursPerWeek { get; init; }
    public int DurationWeeks { get; init; }
    public WorkMode WorkMode { get; init; }
    public IReadOnlyList<ListingLocation> Locations { get; init; } = [];
    public DateOnly? ApplyBy { get; init; }

    public static ListingInput From(Listing l) => new()
    {
        Title = l.Title,
        Description = l.Description,
        CandidateLevels = l.CandidateLevels,
        DepartmentIds = l.DepartmentIds,
        DepartmentNames = Catalog.Departments.Where(d => l.DepartmentIds.Contains(d.Id)).Select(d => d.Name).ToList(),
        Requirements = l.Requirements,
        HoursPerWeek = l.HoursPerWeek,
        DurationWeeks = l.DurationWeeks,
        WorkMode = l.WorkMode,
        Locations = l.Locations,
        ApplyBy = l.ApplyBy,
    };
}
