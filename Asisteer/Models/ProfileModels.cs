using System.ComponentModel.DataAnnotations;
using Asisteer.Data;
using Asisteer.Services;

namespace Asisteer.Models;

public class StudentProfileVm : ICareerForm
{
    [Required(ErrorMessage = "Adını yaz."), StringLength(100, MinimumLength = 3, ErrorMessage = "Ad 3-100 karakter olmalı.")]
    public string FullName { get; set; } = "";

    public Stage Stage { get; set; } = Stage.Undergraduate;
    public StudyStatus Status { get; set; } = StudyStatus.Student;

    public int? DepartmentId { get; set; }

    [StringLength(120, ErrorMessage = "Bölüm adı en fazla 120 karakter olabilir.")]
    public string? DepartmentCustom { get; set; }

    [Required(ErrorMessage = "Üniversiteni seç ya da Diğer ile yaz."), StringLength(160)]
    public string University { get; set; } = "";

    public string? SkillsText { get; set; }

    [Range(1, 40, ErrorMessage = "Haftalık saat 1-40 arasında olmalı.")]
    public int HoursPerWeek { get; set; } = 8;

    public bool Remote { get; set; } = true;
    public bool Hybrid { get; set; }
    public bool OnSite { get; set; }

    [Required(ErrorMessage = "Şehrini seç.")]
    public string City { get; set; } = "";

    public bool CanRelocate { get; set; }

    [Required(ErrorMessage = "Ne üzerine çalışmak istediğini ve kısaca kendini yaz."), StringLength(2000, MinimumLength = 20, ErrorMessage = "Bunu 20-2000 karakterle anlat.")]
    public string Goal { get; set; } = "";

    [StringLength(254)]
    public string? ContactEmail { get; set; }

    [StringLength(300)]
    public string? GithubUrl { get; set; }

    [StringLength(1000)]
    public string? OtherLinks { get; set; }

    public bool IsNew { get; set; }

    /// <summary>Eğitim satırları (birden çok okul olabilir). Boş satırlar kaydedilmez.</summary>
    public List<EducationRowVm> Educations { get; set; } = [];

    /// <summary>Deneyim satırları: staj, iş ve görevler, zaman aralıklarıyla. Boş satırlar kaydedilmez.</summary>
    public List<ExperienceRowVm> Experiences { get; set; } = [];
}

public class MentorProfileVm : ICareerForm
{
    [Required(ErrorMessage = "Adını yaz."), StringLength(100, MinimumLength = 3, ErrorMessage = "Ad 3-100 karakter olmalı.")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Unvanını listeden seç ya da Diğer ile yaz."), StringLength(80)]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Kurumunu listeden seç ya da Diğer ile yaz."), StringLength(160)]
    public string Institution { get; set; } = "";

    [Required(ErrorMessage = "Bölümünü listeden seç ya da Diğer ile yaz."), StringLength(120)]
    public string Department { get; set; } = "";

    [Required(ErrorMessage = "Kurum tipini seç.")]
    public InstitutionType? InstitutionType { get; set; }

    [Required(ErrorMessage = "Şehrini seç.")]
    public string City { get; set; } = "";

    [Required(ErrorMessage = "En az bir çalışma alanı yaz.")]
    public string? FieldsText { get; set; }

    /// <summary>Satır başına bir adres: kişisel site, kurum sayfası, Google Scholar, ORCID. En fazla 5.</summary>
    [StringLength(1000)]
    public string? Links { get; set; }

    [StringLength(1500)]
    public string? About { get; set; }

    public bool IsNew { get; set; }

    /// <summary>Profil kaydından sonra ilan sayfası açılır.</summary>
    public bool ContinueToListing { get; set; }

    /// <summary>Eğitim satırları (birden çok üniversite olabilir). Boş satırlar kaydedilmez.</summary>
    public List<EducationRowVm> Educations { get; set; } = [];

    /// <summary>Deneyim satırları: çalıştığı yerler ve zaman aralıkları. Boş satırlar kaydedilmez.</summary>
    public List<ExperienceRowVm> Experiences { get; set; } = [];
}

/// <summary>Eğitim ve deneyim düzenleyicisini (_CareerEditor) kullanan formlar.</summary>
public interface ICareerForm
{
    List<EducationRowVm> Educations { get; }
    List<ExperienceRowVm> Experiences { get; }
}

public class EducationRowVm
{
    public EducationLevel? Level { get; set; }
    public string? Field { get; set; }
    public string? Institution { get; set; }
    public int? StartYear { get; set; }
    public int? EndYear { get; set; }
    public bool Ongoing { get; set; }
    public string? Thesis { get; set; }

    public bool IsBlank => string.IsNullOrWhiteSpace(Field) && string.IsNullOrWhiteSpace(Institution)
        && StartYear is null && EndYear is null && string.IsNullOrWhiteSpace(Thesis);

    public static EducationRowVm From(EducationEntry e) => new()
    {
        Level = e.Level, Field = e.Field, Institution = e.Institution, StartYear = e.StartYear, EndYear = e.EndYear,
        Ongoing = e.Ongoing, Thesis = e.Thesis,
    };
}

public class ExperienceRowVm
{
    public string? Title { get; set; }
    public string? Organization { get; set; }
    public string? Unit { get; set; }
    public ExperienceKind? Kind { get; set; }
    public int? StartYear { get; set; }
    public int? StartMonth { get; set; }
    public int? EndYear { get; set; }
    public int? EndMonth { get; set; }
    public bool Current { get; set; }
    public string? Summary { get; set; }

    public bool IsBlank => string.IsNullOrWhiteSpace(Title) && string.IsNullOrWhiteSpace(Organization) && string.IsNullOrWhiteSpace(Unit)
        && StartYear is null && EndYear is null && string.IsNullOrWhiteSpace(Summary);

    public static ExperienceRowVm From(ExperienceEntry x) => new()
    {
        Title = x.Title, Organization = x.Organization, Unit = x.Unit, Kind = x.Kind, StartYear = x.StartYear, StartMonth = x.StartMonth,
        EndYear = x.EndYear, EndMonth = x.EndMonth, Current = x.Current, Summary = x.Summary,
    };
}

public class MatchCardVm
{
    public Listing Listing { get; set; } = null!;
    public List<string> Reasons { get; set; } = [];

    /// <summary>Ölçüt başına açıklama satırları. Boşsa Reasons gösterilir.</summary>
    public IReadOnlyList<FitLine> FitLines { get; set; } = [];

    /// <summary>0 çok uyumlu, 4 çok uyumsuz. Sıradaki yerine göre.</summary>
    public int Fit { get; set; }
}

public class StudentApplicationsVm
{
    public List<Application> Applications { get; set; } = [];
    public Dictionary<Guid, int> Unread { get; set; } = [];
    public Dictionary<Guid, DateTimeOffset> LastMessage { get; set; } = [];
}

public class StudentDashboardVm
{
    public StudentProfile Profile { get; set; } = null!;
    public List<MatchCardVm> Matches { get; set; } = [];
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }

    /// <summary>İstenen becerilerden hiçbiri öğrencide olmayan ilanlar: öneri sayılmaz, altta katlanmış gösterilir.</summary>
    public List<MatchCardVm> Unmatched { get; set; } = [];

    /// <summary>Öğrenci beceri girmemişse uyum hesaplanamaz; sayfada beceri ekleme uyarısı çıkar.</summary>
    public bool HasSkills { get; set; } = true;
    public List<Application> Applications { get; set; } = [];
    public List<Project> Projects { get; set; } = [];
    public ProfileStrength.Result Strength { get; set; } = null!;
    public List<Invitation> Invitations { get; set; } = [];
    public Dictionary<Guid, string> InvitationMentors { get; set; } = [];
}

public class MentorDashboardVm
{
    public MentorProfile Profile { get; set; } = null!;
    public List<Listing> Drafts { get; set; } = [];
    public List<Listing> Listings { get; set; } = [];
    public Dictionary<Guid, int> PendingByListing { get; set; } = [];
    public List<Project> Projects { get; set; } = [];
}
