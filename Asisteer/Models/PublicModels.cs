using Asisteer.Data;
using Asisteer.Services;

namespace Asisteer.Models;

public class ListingIndexVm
{
    public string? Q { get; set; }
    public string? City { get; set; }
    public WorkMode? Mode { get; set; }
    public string? Level { get; set; }
    public Compensation? Pay { get; set; }
    public int? Department { get; set; }
    /// <summary>"yeni", "uyum" ya da "son-tarih".</summary>
    public string Sort { get; set; } = "yeni";
    /// <summary>Uyuma göre sıralama yalnızca profili yayında olan öğrenciye açılır.</summary>
    public bool CanSortByFit { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
    public List<Listing> Items { get; set; } = [];

    /// <summary>Öğrencinin kaydettiği ilanlar; kartta dolu yer imi.</summary>
    public HashSet<Guid> SavedIds { get; set; } = [];

    /// <summary>Öğrenci için ilan başına uyum: etiket ve önerilmeme nedeni ("Başvuramazsın: …", "Düşük uyum: …").</summary>
    public Dictionary<Guid, FitReport> Reports { get; set; } = [];
    public bool VerifiedOnly { get; set; }
    public bool CanSaveSearch { get; set; }
}

public class RatingVm
{
    public double Average { get; set; }
    public int Count { get; set; }
}

public class ListingDetailVm
{
    public Listing Listing { get; set; } = null!;
    public MentorProfile? Mentor { get; set; }
    public List<string> DepartmentNames { get; set; } = [];
    public RatingVm? MentorRating { get; set; }

    public bool IsOwner { get; set; }
    public bool IsStudent { get; set; }
    public bool StudentProfileReady { get; set; }
    public Application? Existing { get; set; }
    public bool Eligible { get; set; }
    public string? BlockReason { get; set; }
    public List<string> Reasons { get; set; } = [];

    /// <summary>Ölçüt başına açıklama satırları. Boşsa Reasons gösterilir.</summary>
    public IReadOnlyList<FitLine> FitLines { get; set; } = [];

    /// <summary>Uyum etiketi (<see cref="FitScale"/>). Başvuramıyorsa boş.</summary>
    public int? Fit { get; set; }

    /// <summary>Öğrenci için eşleştirme raporu: "Bu ilan sana neden uyuyor?" bölümü buradan çizilir.</summary>
    public FitReport? Report { get; set; }

    /// <summary>Öğrencinin bu öneriye son geri bildirimi (👍 Liked / 👎 Disliked); yoksa boş.</summary>
    public MatchEventKind? Feedback { get; set; }

    public bool HasCv { get; set; }
    public string? Summary { get; set; }
    /// <summary>Profil, özet yazıldıktan sonra güncellendi.</summary>
    public bool SummaryOutdated { get; set; }

    /// <summary>Öğrenci yapay zekâ ile işlemeye daha önce onay verdi mi? Yoksa özet formunda onay kutusu çıkar.</summary>
    public bool LlmConsent { get; set; }

    public bool IsSaved { get; set; }

    /// <summary>Öğrencinin becerileri: ilan sayfasında "sende var / sende yok" işareti için.</summary>
    public IReadOnlyCollection<string> StudentSkills { get; set; } = [];

    /// <summary>Herkese açık soru-cevaplar ve (öğrenciyse) kendi sorduğu sorular.</summary>
    public List<ListingEnquiry> PublicEnquiries { get; set; } = [];
    public List<ListingEnquiry> MyEnquiries { get; set; } = [];
    public bool CanAsk { get; set; }
    public bool CanReport { get; set; }
    public DateOnly Today { get; set; }
}

public class StudentPublicVm
{
    public StudentProfile Profile { get; set; } = null!;
    public bool IsSelf { get; set; }
    public bool HasCv { get; set; }
    public List<CompletedProjectVm> Projects { get; set; } = [];
}

public class CompletedProjectVm
{
    public Project Project { get; set; } = null!;
    public string MentorName { get; set; } = "";
    public string? MentorComment { get; set; }
    public string? LetterText { get; set; }
}

public class MentorPublicVm
{
    public MentorProfile Profile { get; set; } = null!;
    public bool IsSelf { get; set; }
    public List<Listing> Listings { get; set; } = [];
    public RatingVm? Rating { get; set; }
    public int CompletedProjects { get; set; }

    public IReadOnlyList<Asisteer.Services.OrcidService.Work> Works { get; set; } = [];

    /// <summary>Öğrencisinin izin verdiği tamamlanan projelerin başlıkları.</summary>
    public List<string> ProjectTitles { get; set; } = [];
}

public class ProjectDetailVm
{
    public Project Project { get; set; } = null!;
    public bool IsMentor { get; set; }
    public User Student { get; set; } = null!;
    public StudentProfile? StudentProfile { get; set; }
    public bool HasCv { get; set; }
    public User Mentor { get; set; } = null!;
    public MentorProfile? MentorProfile { get; set; }
    public List<CheckIn> CheckIns { get; set; } = [];
    public Evaluation? MyEvaluation { get; set; }
    public Evaluation? MentorsEvaluationOfStudent { get; set; }
    public ReferenceLetter? Letter { get; set; }
    public List<Milestone> Milestones { get; set; } = [];
}
