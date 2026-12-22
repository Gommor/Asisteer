using Asisteer.Services;
using Asisteer.Data;

namespace Asisteer.Models;

public class QuestionInput
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string? Text { get; set; }
    public QuestionType Type { get; set; }
    public bool Required { get; set; }

    /// <summary>Açılır liste ve çoktan seçmelide her satır bir seçenek.</summary>
    public string? OptionsText { get; set; }
}

/// <summary>Sihirbazdaki bir konum satırı: şehir ve isteğe bağlı ilçe.</summary>
public class LocationInput
{
    public string? City { get; set; }
    public string? District { get; set; }
}

public class WizardVm
{
    /// <summary>Sihirbazda gösterilen konum satırı sayısı (en fazla bu kadar şehir).</summary>
    public const int LocationSlots = 3;

    public const int StepCount = 6;

    public Guid ListingId { get; set; }
    public ListingStatus Status { get; set; }
    public int AcceptedCount { get; set; }
    public bool IsLive => Status is ListingStatus.Published or ListingStatus.Full;

    // Adım 1: temel bilgiler
    public string? Title { get; set; }
    public string? Description { get; set; }
    /// <summary>Gerekli beceriler (virgülle).</summary>
    public string? SkillsText { get; set; }
    /// <summary>Tercih edilen beceriler (virgülle): şart değil, varsa artı.</summary>
    public string? PreferredSkillsText { get; set; }
    public OutputType OutputType { get; set; }

    // Adım 2: çalışma ve konum
    public WorkMode WorkMode { get; set; }
    /// <summary>Bir ya da birden çok şehir, her biri isteğe bağlı ilçeyle.</summary>
    public List<LocationInput> Locations { get; set; } = [];
    public int DurationWeeks { get; set; }
    public int HoursPerWeek { get; set; }
    public int Capacity { get; set; }
    public DateOnly? ApplyBy { get; set; }
    public DateOnly? StartsAround { get; set; }

    // Adım 3: aday kriterleri
    public List<string> Levels { get; set; } = [];
    public List<int> DepartmentIds { get; set; } = [];

    // Adım 4: ücret ve kurum
    public Compensation Compensation { get; set; }
    public string? CompensationNote { get; set; }
    public InstitutionType InstitutionType { get; set; }

    // Adım 5: başvuru soruları
    public List<QuestionInput> Questions { get; set; } = [];

    /// <summary>Başvuru öncesi soru kabul edilsin mi (5. adım).</summary>
    public bool AllowEnquiries { get; set; } = true;

    /// <summary>İsimsiz ilk inceleme (5. adım).</summary>
    public bool BlindReview { get; set; }

    // Adım 6: önizleme
    public List<string> Problems { get; set; } = [];
    /// <summary>Taslak ilan, ama akademisyen henüz doğrulanmamış: yayınlama düğmesi kapalı.</summary>
    public bool NeedsVerification { get; set; }
    public Listing? Preview { get; set; }
    public MentorProfile? Mentor { get; set; }

    public static WizardVm From(Listing l) => new()
    {
        ListingId = l.Id,
        Status = l.Status,
        AcceptedCount = l.AcceptedCount,
        Title = l.Title,
        Description = l.Description,
        SkillsText = string.Join(", ", l.Requirements.Where(r => r.Importance == Importance.Required).Select(r => r.Skill)),
        PreferredSkillsText = string.Join(", ", l.Requirements.Where(r => r.Importance == Importance.Preferred).Select(r => r.Skill)),
        OutputType = l.OutputType,
        WorkMode = l.WorkMode,
        Locations = l.Locations.Select(x => new LocationInput { City = x.City, District = x.District })
            .Concat(Enumerable.Range(0, LocationSlots).Select(_ => new LocationInput()))
            .Take(LocationSlots).ToList(),
        DurationWeeks = l.DurationWeeks,
        HoursPerWeek = l.HoursPerWeek,
        Capacity = l.Capacity,
        ApplyBy = l.ApplyBy,
        StartsAround = l.StartsAround,
        Levels = [.. l.CandidateLevels],
        DepartmentIds = [.. l.DepartmentIds],
        Compensation = l.Compensation,
        CompensationNote = l.CompensationNote,
        InstitutionType = l.InstitutionType,
        AllowEnquiries = l.AllowEnquiries,
        BlindReview = l.BlindReview,
        Questions = l.Questions.Select(q => new QuestionInput
        {
            Id = q.Id,
            Text = q.Text,
            Type = q.Type,
            Required = q.Required,
            OptionsText = string.Join('\n', q.Options),
        }).ToList(),
    };
}

public class CompareVm
{
    public Listing Listing { get; set; } = null!;
    public List<Application> Applications { get; set; } = [];

    /// <summary>Başvuru kimliğine göre adayın ilana uyumu.</summary>
    public Dictionary<Guid, ApplicantFit> Fits { get; set; } = [];

    /// <summary>"uyum" ya da "tarih".</summary>
    public string Order { get; set; } = ApplicantOrder.ByFit;
}

public class ManageListingVm
{
    public Listing Listing { get; set; } = null!;
    public List<Application> Applications { get; set; } = [];
    public List<string> DepartmentNames { get; set; } = [];

    /// <summary>Geri çekmeyen başvuranlar arasında "Çok uyumlu" (puanı ≥ 75) olanların sayısı.</summary>
    public int StrongFits { get; set; }

    /// <summary>Düşük ilgide gösterilen ipucu. Yoksa null.</summary>
    public string? Tip { get; set; }

    public List<ListingEnquiry> Enquiries { get; set; } = [];
    public Dictionary<Guid, int> UnreadMessages { get; set; } = [];

    /// <summary>Başvuru kimliğine göre adayın ilana uyumu.</summary>
    public Dictionary<Guid, ApplicantFit> Fits { get; set; } = [];

    /// <summary>"uyum" ya da "tarih".</summary>
    public string Order { get; set; } = ApplicantOrder.ByFit;
}

public class ApplicationReviewVm
{
    public Application Application { get; set; } = null!;
    public StudentProfile? Student { get; set; }
    public List<string> Reasons { get; set; } = [];
    public string? Mismatch { get; set; }
    /// <summary>Eşleştirme raporu: puan, dağılım ve gereksinim satırları (✓ ~ ✗ ve kanıt).</summary>
    public FitReport? Report { get; set; }
    public bool HasCv { get; set; }
    public string? Summary { get; set; }
    /// <summary>Profil, özet yazıldıktan sonra güncellendi.</summary>
    public bool SummaryOutdated { get; set; }
    /// <summary>İsimsiz inceleme sürüyor: ad, kurum, iletişim, CV ve tam profil bağlantısı gizli.</summary>
    public bool Blind { get; set; }

    /// <summary>Aday yapay zekâ ile işlemeye onay vermediyse uyum yazısı üretilemez.</summary>
    public bool StudentLlmConsent { get; set; }
}
