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

    /// <summary>Projeler, sertifikalar ve diller: yalnızca öğrenci; eşleştirmede kanıt olarak kullanılır.</summary>
    public List<ProjectRowVm> Projects { get; set; } = [];
    public List<CertificationRowVm> Certifications { get; set; } = [];
    public List<LanguageRowVm> Languages { get; set; } = [];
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

public class ProjectRowVm
{
    public string? Title { get; set; }
    public string? Summary { get; set; }
    /// <summary>Virgülle ayrılmış beceriler.</summary>
    public string? SkillsText { get; set; }
    public string? Url { get; set; }
    public int? Year { get; set; }

    public bool IsBlank => string.IsNullOrWhiteSpace(Title) && string.IsNullOrWhiteSpace(Summary) && string.IsNullOrWhiteSpace(SkillsText)
        && string.IsNullOrWhiteSpace(Url) && Year is null;

    public static ProjectRowVm From(ProjectEntry p) => new()
    {
        Title = p.Title, Summary = p.Summary, SkillsText = string.Join(", ", p.Skills), Url = p.Url, Year = p.Year,
    };
}

public class CertificationRowVm
{
    public string? Name { get; set; }
    public string? Issuer { get; set; }
    public int? Year { get; set; }
    public string? Skill { get; set; }

    public bool IsBlank => string.IsNullOrWhiteSpace(Name) && string.IsNullOrWhiteSpace(Issuer) && Year is null && string.IsNullOrWhiteSpace(Skill);

    public static CertificationRowVm From(CertificationEntry c) => new() { Name = c.Name, Issuer = c.Issuer, Year = c.Year, Skill = c.Skill };
}

public class LanguageRowVm
{
    public string? Name { get; set; }
    public string? Level { get; set; }

    public bool IsBlank => string.IsNullOrWhiteSpace(Name) && string.IsNullOrWhiteSpace(Level);

    public static LanguageRowVm From(LanguageEntry l) => new() { Name = l.Name, Level = l.Level };
}

public class MatchCardVm
{
    public Listing Listing { get; set; } = null!;

    /// <summary>Eşleştirme raporu: etiket, özet ve gerekçeler.</summary>
    public FitReport Report { get; set; } = null!;

    /// <summary>Uyum etiketi (<see cref="FitScale"/>).</summary>
    public int Fit { get; set; }
}

public class StudentApplicationsVm
{
    public List<Application> Applications { get; set; } = [];
    public Dictionary<Guid, int> Unread { get; set; } = [];
    public Dictionary<Guid, DateTimeOffset> LastMessage { get; set; } = [];
    /// <summary>Kabul edilmiş ve projesi başlamamış başvurular: "Katılmıyorum" gösterilir.</summary>
    public HashSet<Guid> Declinable { get; set; } = [];
}

public class StudentDashboardVm
{
    /// <summary>Profil yayınından sonraki eşleşme hesabı arka planda sürüyor.</summary>
    public bool Computing { get; set; }
    public StudentProfile Profile { get; set; } = null!;
    public List<MatchCardVm> Matches { get; set; } = [];
    /// <summary>"Profilini güçlendir": başvurulabilir ilanlarda en sık eksik ya da kısmen kalan beceriler.</summary>
    public IReadOnlyList<SkillGap> Gaps { get; set; } = [];
    /// <summary>Öğrencinin önerilere verdiği güncel geri bildirim (Liked / Disliked).</summary>
    public Dictionary<Guid, MatchEventKind> Feedback { get; set; } = [];
    /// <summary>"Bana uygun değil" denip öneriden çıkarılan ilan sayısı.</summary>
    public int HiddenCount { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }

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
