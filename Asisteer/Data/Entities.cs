using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;

namespace Asisteer.Data;

public static class JsonOpts
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
}

public class User
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Giriş adı. Küçük harf, rakam ve alt çizgi. Tekil.</summary>
    public string Username { get; set; } = "";

    /// <summary>
    /// Hesap e-postası: şifre sıfırlama ve bildirimler buraya gider. Google hesabında Google'ın verdiği adres,
    /// şifreli hesapta kayıtta yazılan adres. Eski şifreli hesaplarda boş olabilir.
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// Hesap e-postasının sahibinin kanıtlandığı an: Google'dan gelen adres, doğrulama bağlantısı ya da şifre sıfırlama.
    /// Boşsa adres yalnızca yazılmıştır; Google girişi bu hesaba e-postadan bağlanmaz.
    /// </summary>
    public DateTimeOffset? AccountEmailConfirmedAt { get; set; }

    /// <summary>Başvuru gelişmeleri e-postayla bildirilsin mi. Hesap güvenliği e-postaları bundan bağımsız her zaman gider.</summary>
    public bool NotifyByEmail { get; set; } = true;

    /// <summary>Şifre değişince yenilenir; eski oturum çerezleri geçersiz olur.</summary>
    public string SecurityStamp { get; set; } = "";

    /// <summary>Art arda hatalı şifre denemesi. Doğru girişte sıfırlanır.</summary>
    public int FailedLogins { get; set; }

    /// <summary>Çok sayıda hatalı denemeden sonra şifreyle girişin kapalı olduğu son an.</summary>
    public DateTimeOffset? LockedUntil { get; set; }

    /// <summary>Kullanıcı hesabını sildiyse an. Kişisel veriler silinmiş, hesap girişe kapalıdır.</summary>
    public DateTimeOffset? DeletedAt { get; set; }

    /// <summary>Kayıtlı aramalara uyan yeni ilanlar haftalık e-postayla gelsin mi. Varsayılan kapalı.</summary>
    public bool WeeklyDigest { get; set; }

    /// <summary>Eşleştirmenin "Çok uyumlu" bulduğu yeni ilanlar haftalık e-postayla gelsin mi (arama kaydetmeden). Varsayılan kapalı.</summary>
    public bool FitDigest { get; set; }

    /// <summary>Uygun ilan özetinin son gönderildiği an; bundan sonra yayınlanan ilanlar "yeni" sayılır.</summary>
    public DateTimeOffset? FitDigestSentAt { get; set; }

    /// <summary>Yönetim paneline erişir: askıya alma, ilan kaldırma, şikâyet kuyruğu. Yalnızca veritabanından verilir.</summary>
    public bool IsAdmin { get; set; }

    public string? PasswordHash { get; set; }

    /// <summary>Google hesap kimliği. Şifreli hesapta boş.</summary>
    public string? GoogleSubject { get; set; }

    public UserRole Role { get; set; }
    public DateTimeOffset KvkkConsentAt { get; set; }

    /// <summary>
    /// Öğrencinin verilerinin yapay zekâ (Google Gemini) ile işlenmesine açık rızası. Boşsa öğrenci için
    /// CV okuma, ilan özeti, uyum yazısı ve öneri sıralaması modele gitmez. Geri alınca boşaltılır.
    /// </summary>
    public DateTimeOffset? LlmConsentAt { get; set; }

    /// <summary>
    /// Profil rozeti için onaylanmış kurumsal adres. Giriş e-postasından ayrıdır; giriş yöntemi değişmez.
    /// Boşsa rozet başkalarına görünmez. Adresin kendisi profilde yazılmaz.
    /// </summary>
    public string? VerifiedEmail { get; set; }

    public DateTimeOffset? EmailVerifiedAt { get; set; }

    /// <summary>
    /// Kurum e-postası olmayanlar (mezun, üniversite dışındaki araştırmacı) için yöneticinin belgeye bakarak verdiği
    /// onay. Rozet bunda da mavi görünür; türü <see cref="DocumentVerifiedKind"/> ile yazılır.
    /// </summary>
    public DateTimeOffset? DocumentVerifiedAt { get; set; }
    public VerificationDocKind? DocumentVerifiedKind { get; set; }

    /// <summary>Kurum e-postasıyla ya da belgeyle doğrulanmış mı. Sorgularda aynı koşul elle yazılır.</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public bool IsVerified => (EmailVerifiedAt != null && VerifiedEmail != null) || DocumentVerifiedAt != null;

    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? SuspendedAt { get; set; }

    public StudentProfile? StudentProfile { get; set; }
    public MentorProfile? MentorProfile { get; set; }

    /// <summary>E-postalar küçük harfle ve boşluksuz saklanır; tekillik buna göre.</summary>
    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    /// <summary>Bildirim adresi. Öğrencide profildeki iletişim e-postası önde gelir.</summary>
    public string? ReachableEmail(StudentProfile? profile = null)
    {
        if (!string.IsNullOrWhiteSpace(profile?.ContactEmail)) return profile.ContactEmail.Trim();
        return string.IsNullOrWhiteSpace(Email) ? null : Email.Trim();
    }
}

/// <summary>
/// Tek kullanımlık e-posta bağlantısı: kurumsal rozet, hesap e-postası doğrulama veya şifre sıfırlama.
/// Ham jeton saklanmaz, yalnızca özeti durur.
/// </summary>
public class EmailVerification
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public EmailPurpose Purpose { get; set; } = EmailPurpose.Institutional;
    public string Email { get; set; } = "";
    public string TokenHash { get; set; } = "";
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }
}

/// <summary>Öğrencinin profile eklediği CV. Yalnızca PDF. Profil sorgularına katılmaz.</summary>
public class StudentCv
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public string FileName { get; set; } = "";
    public byte[] Content { get; set; } = [];
    public DateTimeOffset UploadedAt { get; set; }
}

public class Department
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class StudentProfile
{
    public Guid UserId { get; init; }
    public User User { get; set; } = null!;

    public string FullName { get; set; } = "";
    public Stage Stage { get; set; }
    public StudyStatus Status { get; set; }
    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    /// <summary>Listede olmayan bölüm. DepartmentId doluysa yok sayılır.</summary>
    public string? DepartmentCustom { get; set; }

    [NotMapped]
    public string DepartmentLabel => Department?.Name ?? DepartmentCustom ?? "";

    public string University { get; set; } = "";
    public List<string> Skills { get; set; } = [];
    public int HoursPerWeek { get; set; }
    public WorkModes AcceptedModes { get; set; }
    public string City { get; set; } = "";
    public bool CanRelocate { get; set; }

    /// <summary>Niyet: neden bir projede yer almak istiyor, ne üzerine çalışmak istiyor.</summary>
    public string Goal { get; set; } = "";
    public string? Bio { get; set; }

    public string? ContactEmail { get; set; }
    public string? GithubUrl { get; set; }

    /// <summary>Satır başına bir https adresi.</summary>
    public string? OtherLinks { get; set; }

    /// <summary>ORCID ile bağlanınca ORCID'in verdiği kimlik (0000-0000-0000-0000). Elle yazılmaz.</summary>
    public string? OrcidId { get; set; }
    public DateTimeOffset? OrcidVerifiedAt { get; set; }

    [NotMapped]
    public IReadOnlyList<string> OtherLinkList =>
        string.IsNullOrWhiteSpace(OtherLinks)
            ? []
            : OtherLinks.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Eğitim kayıtları (birden çok üniversite olabilir), JSON.</summary>
    public string EducationJson { get; set; } = "[]";

    /// <summary>Deneyim kayıtları: çalıştığı yerler ve zaman aralıkları, JSON.</summary>
    public string ExperienceJson { get; set; } = "[]";

    [NotMapped]
    public List<EducationEntry> Education
    {
        get => JsonSerializer.Deserialize<List<EducationEntry>>(EducationJson, JsonOpts.Options) ?? [];
        set => EducationJson = JsonSerializer.Serialize(value, JsonOpts.Options);
    }

    [NotMapped]
    public List<ExperienceEntry> Experience
    {
        get => JsonSerializer.Deserialize<List<ExperienceEntry>>(ExperienceJson, JsonOpts.Options) ?? [];
        set => ExperienceJson = JsonSerializer.Serialize(value, JsonOpts.Options);
    }

    /// <summary>Projeler, sertifikalar ve yabancı diller, JSON. Eşleştirmede kanıt olarak kullanılır.</summary>
    public string ProjectsJson { get; set; } = "[]";
    public string CertificationsJson { get; set; } = "[]";
    public string LanguagesJson { get; set; } = "[]";

    [NotMapped]
    public List<ProjectEntry> Projects
    {
        get => JsonSerializer.Deserialize<List<ProjectEntry>>(ProjectsJson, JsonOpts.Options) ?? [];
        set => ProjectsJson = JsonSerializer.Serialize(value, JsonOpts.Options);
    }

    [NotMapped]
    public List<CertificationEntry> Certifications
    {
        get => JsonSerializer.Deserialize<List<CertificationEntry>>(CertificationsJson, JsonOpts.Options) ?? [];
        set => CertificationsJson = JsonSerializer.Serialize(value, JsonOpts.Options);
    }

    [NotMapped]
    public List<LanguageEntry> Languages
    {
        get => JsonSerializer.Deserialize<List<LanguageEntry>>(LanguagesJson, JsonOpts.Options) ?? [];
        set => LanguagesJson = JsonSerializer.Serialize(value, JsonOpts.Options);
    }

    public DateTimeOffset? PublishedAt { get; set; }
    public int WizardStep { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>"Projelere açığım": açıksa akademisyenler aday havuzunda görür ve davet gönderebilir.</summary>
    public bool OpenToProjects { get; set; }

    /// <summary>Tamamlanan projeler ve hocanın değerlendirme ortalaması herkese açık profilde görünsün mü.</summary>
    public bool ShowCompletedProjects { get; set; }

    public string LevelKey => $"{Stage}:{Status}";
}

public class MentorProfile
{
    public Guid UserId { get; init; }
    public User User { get; set; } = null!;

    public string FullName { get; set; } = "";
    public string Title { get; set; } = "";
    public string Institution { get; set; } = "";
    public string Department { get; set; } = "";
    public InstitutionType InstitutionType { get; set; }
    public string City { get; set; } = "";
    public List<string> Fields { get; set; } = [];
    /// <summary>Eski tek bağlantı alanı (ORCID ya da kurum sayfası). Yeni kayıtlar <see cref="Links"/> kullanır.</summary>
    public string? ProfileUrl { get; set; }

    /// <summary>Satır başına bir https adresi: kişisel site, kurum sayfası, Google Scholar, ORCID.</summary>
    public string? Links { get; set; }

    /// <summary>Gösterilecek bağlantılar. Eski kayıtlarda yalnızca tek bağlantı alanı doluysa o kullanılır.</summary>
    [NotMapped]
    public IReadOnlyList<string> LinkList =>
        !string.IsNullOrWhiteSpace(Links)
            ? Links.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : string.IsNullOrWhiteSpace(ProfileUrl) ? [] : [ProfileUrl.Trim()];

    public string? About { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public int WizardStep { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>ORCID ile bağlanınca ORCID'in verdiği kimlik (0000-0000-0000-0000). Elle yazılmaz.</summary>
    public string? OrcidId { get; set; }
    public DateTimeOffset? OrcidVerifiedAt { get; set; }

    /// <summary>Eğitim kayıtları (birden çok üniversite olabilir), JSON.</summary>
    public string EducationJson { get; set; } = "[]";

    /// <summary>Deneyim kayıtları: çalıştığı yerler ve zaman aralıkları, JSON.</summary>
    public string ExperienceJson { get; set; } = "[]";

    [NotMapped]
    public List<EducationEntry> Education
    {
        get => JsonSerializer.Deserialize<List<EducationEntry>>(EducationJson, JsonOpts.Options) ?? [];
        set => EducationJson = JsonSerializer.Serialize(value, JsonOpts.Options);
    }

    [NotMapped]
    public List<ExperienceEntry> Experience
    {
        get => JsonSerializer.Deserialize<List<ExperienceEntry>>(ExperienceJson, JsonOpts.Options) ?? [];
        set => ExperienceJson = JsonSerializer.Serialize(value, JsonOpts.Options);
    }
}

public class ListingQuestion
{
    public const int MaxQuestions = 10;
    public const int MaxTextLength = 300;
    public const int MaxOptions = 20;
    public const int MaxOptionLength = 100;

    public Guid Id { get; set; } = Guid.NewGuid();
    public string Text { get; set; } = "";
    public QuestionType Type { get; set; }
    public bool Required { get; set; }
    public List<string> Options { get; set; } = [];

    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasOptions => Type is QuestionType.Dropdown or QuestionType.MultipleChoice;
}

public class Listing
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid MentorId { get; init; }
    public User Mentor { get; set; } = null!;
    public string Slug { get; set; } = "";

    public string Title { get; set; } = "";
    public string Description { get; set; } = "";

    /// <summary>Aday kriterleri: "Stage:Status" anahtarları (ör. "Undergraduate:Student").</summary>
    public List<string> CandidateLevels { get; set; } = [];

    /// <summary>Bölüm kriteri. Boşsa tüm bölümlere açık.</summary>
    public List<int> DepartmentIds { get; set; } = [];

    public List<string> Skills { get; set; } = [];
    public int DurationWeeks { get; set; }
    public int HoursPerWeek { get; set; }
    public OutputType OutputType { get; set; }
    public WorkMode WorkMode { get; set; }
    public string City { get; set; } = "";
    public int Capacity { get; set; }
    public int AcceptedCount { get; set; }
    public Compensation Compensation { get; set; }
    public string? CompensationNote { get; set; }
    public InstitutionType InstitutionType { get; set; }
    public ListingStatus Status { get; set; } = ListingStatus.Draft;

    /// <summary>Son başvuru günü (dahil). Geçince ilan kendiliğinden kapanır. Boşsa kapasite dolana kadar açık.</summary>
    public DateOnly? ApplyBy { get; set; }

    /// <summary>Projenin tahmini başlangıç günü.</summary>
    public DateOnly? StartsAround { get; set; }

    /// <summary>İlan sayfasının görüntülenme sayısı (sahibinin kendi bakışları sayılmaz).</summary>
    public int ViewCount { get; set; }

    /// <summary>Taslak sihirbazında kaldığı adım (1-6).</summary>
    /// <summary>Öğrenciler başvurmadan önce ilana soru sorabilir mi. Akademisyen sihirbazda kapatabilir; varsayılan açık.</summary>
    public bool AllowEnquiries { get; set; } = true;

    /// <summary>İsimsiz ilk inceleme: başvuranların adı ve kurumu akademisyen açana kadar gizli (bkz. BlindReview).</summary>
    public bool BlindReview { get; set; }

    public int WizardStep { get; set; } = 1;

    /// <summary>
    /// Gereksinimler: beceri + Gerekli/Tercih edilen (+ isteğe bağlı asgari süre), JSON. Boşsa eski ilan:
    /// <see cref="Skills"/> listesindeki her beceri Gerekli sayılır.
    /// </summary>
    public string RequirementsJson { get; set; } = "[]";

    [NotMapped]
    public List<Services.ListingRequirement> Requirements
    {
        get
        {
            var list = JsonSerializer.Deserialize<List<Services.ListingRequirement>>(RequirementsJson, JsonOpts.Options) ?? [];
            return list.Count > 0 ? list : Skills.Select(s => new Services.ListingRequirement { Skill = s }).ToList();
        }
        set
        {
            RequirementsJson = JsonSerializer.Serialize(value, JsonOpts.Options);
            Skills = value.Select(r => r.Skill).ToList();
        }
    }

    /// <summary>
    /// Konumlar: bir ya da birden çok şehir ve isteğe bağlı ilçe, JSON. Uzaktan ilanda boş. Boşsa eski ilan:
    /// <see cref="City"/> tek konum sayılır.
    /// </summary>
    public string LocationsJson { get; set; } = "[]";

    [NotMapped]
    public List<Services.ListingLocation> Locations
    {
        get
        {
            var list = JsonSerializer.Deserialize<List<Services.ListingLocation>>(LocationsJson, JsonOpts.Options) ?? [];
            return list.Count > 0 || string.IsNullOrWhiteSpace(City) ? list : [new Services.ListingLocation { City = City }];
        }
        set
        {
            LocationsJson = JsonSerializer.Serialize(value, JsonOpts.Options);
            City = value.FirstOrDefault()?.City ?? "";
        }
    }

    /// <summary>"İstanbul (Sarıyer), Kocaeli". Uzaktan ilanda boş.</summary>
    [NotMapped]
    public string LocationLabel => string.Join(", ", Locations.Select(x => x.ToString()));

    public string QuestionsJson { get; set; } = "[]";

    [NotMapped]
    public List<ListingQuestion> Questions
    {
        get => JsonSerializer.Deserialize<List<ListingQuestion>>(QuestionsJson, JsonOpts.Options) ?? [];
        set => QuestionsJson = JsonSerializer.Serialize(value, JsonOpts.Options);
    }

    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? PublishedAt { get; set; }

    /// <summary>Eşzamanlı kabul işlemlerinde kapasitenin aşılmaması için PostgreSQL xmin sürümü.</summary>
    [System.ComponentModel.DataAnnotations.Timestamp]
    public uint Version { get; set; }

    public List<Application> Applications { get; set; } = [];

    public bool IsOpenForApplications => Status is ListingStatus.Published or ListingStatus.Full;
}

/// <summary>Başvuru anında sorunun metniyle saklanan cevap; akademisyen soruyu sonradan değiştirse de başvuru okunur kalır.</summary>
public class AnswerSnapshot
{
    public Guid QuestionId { get; set; }
    public string Text { get; set; } = "";
    public QuestionType Type { get; set; }
    public string Answer { get; set; } = "";
}

public class Application
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ListingId { get; init; }
    public Listing Listing { get; set; } = null!;
    public Guid StudentId { get; init; }
    public User Student { get; set; } = null!;

    public string Motivation { get; set; } = "";
    public string AnswersJson { get; set; } = "[]";

    [NotMapped]
    public List<AnswerSnapshot> Answers
    {
        get => JsonSerializer.Deserialize<List<AnswerSnapshot>>(AnswersJson, JsonOpts.Options) ?? [];
        set => AnswersJson = JsonSerializer.Serialize(value, JsonOpts.Options);
    }

    public ApplicationStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? DecidedAt { get; set; }

    /// <summary>Retle birlikte akademisyenin isteğe bağlı gerekçesi (hazır seçeneklerden biri); öğrenciye gösterilir.</summary>
    public string? RejectReason { get; set; }

    /// <summary>İsimsiz incelemede akademisyenin adayın kimliğini açtığı an; ilan isimsiz değilse kullanılmaz.</summary>
    public DateTimeOffset? RevealedAt { get; set; }

    /// <summary>Kabul edilen öğrenci proje başlamadan katılmayacağını bildirdiyse an (durum Withdrawn olur, yer boşalır).</summary>
    public DateTimeOffset? DeclinedAt { get; set; }

    public Project? Project { get; set; }
}

/// <summary>
/// Hesaplanıp saklanan eşleşme (yalnızca başvurulabilir çiftler). Sayfa açılışında hesaplanmaz. Rapor, puanı üreten
/// hesabın kendisidir (<see cref="Services.FitReport"/>); motor sürümü değişince yeniden hesaplanır.
/// </summary>
public class MatchResult
{
    public Guid StudentId { get; init; }
    public Guid ListingId { get; init; }
    public Listing Listing { get; set; } = null!;
    public double Score { get; set; }
    /// <summary><see cref="Services.FitScale"/> kademesi.</summary>
    public int Band { get; set; } = Services.FitScale.None;
    public List<string> Reasons { get; set; } = [];
    public string ReportJson { get; set; } = "{}";
    public string EngineVersion { get; set; } = "";
    public DateTimeOffset ComputedAt { get; set; } = DateTimeOffset.UtcNow;

    [NotMapped]
    public Services.FitReport? Report
    {
        get
        {
            if (string.IsNullOrEmpty(ReportJson) || ReportJson == "{}") return null;
            try { return JsonSerializer.Deserialize<Services.FitReport>(ReportJson, JsonOpts.Options); }
            catch (JsonException) { return null; }
        }
        set => ReportJson = value is null ? "{}" : JsonSerializer.Serialize(value, JsonOpts.Options);
    }
}

/// <summary>Eşleştirmenin kullanım olayı. Kişisel veri yok: kimlikler, olay, sıra, motor sürümü ve an.</summary>
/// <remarks>5–7: öğrencinin öneriye açık geri bildirimi (uygun / uygun değil / geri aldı); en son olay geçerlidir.</remarks>
public enum MatchEventKind { Shown = 0, Opened = 1, Saved = 2, Applied = 3, Accepted = 4, Liked = 5, Disliked = 6, FeedbackCleared = 7 }

/// <summary>
/// Yinelemeli iyileştirme için olay kaydı: öneri listesinde gösterilme (sırasıyla), açma, kaydetme, başvurma, kabul.
/// Hesap silinince öğrencinin olayları da silinir.
/// </summary>
public class MatchEvent
{
    public long Id { get; set; }
    public Guid StudentId { get; set; }
    public Guid ListingId { get; set; }
    public MatchEventKind Kind { get; set; }
    /// <summary>Öneri listesindeki sıra (1'den başlar); bilinmiyorsa boş.</summary>
    public int? Rank { get; set; }
    /// <summary>Olay anında öğrencinin bu ilana uyum etiketi (FitScale); saklanan eşleşme yoksa boş. Huni etikete göre hesaplanır.</summary>
    public int? Band { get; set; }
    public string EngineVersion { get; set; } = "";
    public DateTimeOffset At { get; set; } = DateTimeOffset.UtcNow;
}

public class Project
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ApplicationId { get; init; }
    public Application Application { get; set; } = null!;
    public ProjectStatus Status { get; set; } = ProjectStatus.Active;
    public DateTimeOffset StartedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAt { get; set; }

    public List<CheckIn> CheckIns { get; set; } = [];
    public List<Evaluation> Evaluations { get; set; } = [];
    public ReferenceLetter? ReferenceLetter { get; set; }
    public List<Milestone> Milestones { get; set; } = [];
}

public class CheckIn
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ProjectId { get; init; }
    public Project Project { get; set; } = null!;
    public Guid UserId { get; init; }
    public UserRole Side { get; set; }
    public CheckInAnswer Answer { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}

/// <summary>Karşılıklı değerlendirme. Üç başlık, her biri 1-5.
/// Öğrenci → akademisyen: iletişim, yönlendirme, zamanına saygı. Akademisyen → öğrenci: güvenilirlik, iş kalitesi, öğrenme hızı.</summary>
public class Evaluation
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ProjectId { get; init; }
    public Project Project { get; set; } = null!;
    public Guid FromUserId { get; init; }
    public Guid ToUserId { get; init; }
    public UserRole FromSide { get; set; }
    public int Score1 { get; set; }
    public int Score2 { get; set; }
    public int Score3 { get; set; }
    public string Comment { get; set; } = "";
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    public double Average => (Score1 + Score2 + Score3) / 3.0;
}

/// <summary>Bir öğrenci ve ilan için üretilmiş özet. PDF burada tutulmaz. Text öğrenciye, MentorText akademisyene yazılır.</summary>
public class ListingSummary
{
    public Guid StudentId { get; set; }
    public Guid ListingId { get; set; }
    public string Text { get; set; } = "";
    public string MentorText { get; set; } = "";
    /// <summary>Öğrenciye yazılan özetin (<see cref="Text"/>) tarihi.</summary>
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    /// <summary>Akademisyene yazılan metnin tarihi. Ayrı tutulur: biri yenilenince öteki de yeni sanılmasın.</summary>
    public DateTimeOffset? MentorTextAt { get; set; }

    /// <summary>Özet yazıldıktan sonra profil güncellendi mi (metin silinmez, sayfada uyarı çıkar).</summary>
    public bool IsTextOutdated(DateTimeOffset profileUpdatedAt) => Text.Length > 0 && CreatedAt < profileUpdatedAt;
    public bool IsMentorTextOutdated(DateTimeOffset profileUpdatedAt) => MentorText.Length > 0 && (MentorTextAt ?? CreatedAt) < profileUpdatedAt;
}

/// <summary>Referans mektubunu akademisyen yazar ve onaylar. Onaylanmayan mektup öğrenciye görünmez.</summary>

public class ReferenceLetter
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ProjectId { get; init; }
    public Project Project { get; set; } = null!;
    public string Text { get; set; } = "";
    public LetterStatus Status { get; set; } = LetterStatus.Draft;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ApprovedAt { get; set; }
}

/// <summary>ASP.NET Core Data Protection anahtarları. Oturum çerezleri ve CV şifrelemesi bu anahtarlarla yapılır.</summary>
public class DataProtectionKeyRow
{
    public int Id { get; set; }
    public string FriendlyName { get; set; } = "";
    public string Xml { get; set; } = "";
}

/// <summary>Öğrencinin kaydettiği ilan.</summary>
public class SavedListing
{
    public Guid StudentId { get; set; }
    public Guid ListingId { get; set; }
    public Listing Listing { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>Kayıtlı arama: ilan listesindeki filtreler. Haftalık özette yeni uyan ilanlar gönderilir.</summary>
public class SavedSearch
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid StudentId { get; set; }
    public string? Query { get; set; }
    public string? City { get; set; }
    public WorkMode? Mode { get; set; }
    public string? Level { get; set; }
    public Compensation? Pay { get; set; }
    /// <summary>Katalog bölüm kimliği; seçilirse yalnızca bu bölüme açık (ya da bölüm sınırı olmayan) ilanlar.</summary>
    public int? DepartmentId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Son özetin gönderildiği an; bundan sonra yayınlanan ilanlar "yeni" sayılır.</summary>
    public DateTimeOffset LastSentAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>Site içi bildirim. Zil menüsü ve bildirim sayfası buradan okur.</summary>
public class Notification
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid UserId { get; set; }
    public NotificationKind Kind { get; set; }
    public string Text { get; set; } = "";

    /// <summary>Sitede yerel bir yol (ör. /ogrenci/basvurular).</summary>
    public string Link { get; set; } = "/";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReadAt { get; set; }
}

/// <summary>Başvuruya bağlı yazışma. Yalnızca başvuran öğrenci ve ilanın akademisyeni görür.</summary>
public class Message
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ApplicationId { get; set; }
    public Application Application { get; set; } = null!;
    public Guid SenderId { get; set; }
    public string Text { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReadAt { get; set; }
}

/// <summary>Başvurmadan önce ilana sorulan soru. Hoca cevaplayıp herkese açarsa ilan sayfasında S.S.S. olarak görünür.</summary>
public class ListingEnquiry
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ListingId { get; set; }
    public Listing Listing { get; set; } = null!;
    public Guid AskerId { get; set; }
    public string Question { get; set; } = "";
    public string? Answer { get; set; }
    public bool IsPublic { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? AnsweredAt { get; set; }
}

/// <summary>Akademisyenin aday havuzundaki öğrenciye gönderdiği ilan daveti.</summary>
public class Invitation
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid MentorId { get; set; }
    public Guid StudentId { get; set; }
    public Guid ListingId { get; set; }
    public Listing Listing { get; set; } = null!;
    public string? Note { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>Projede hedef ve teslim listesi.</summary>
public class Milestone
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public string Title { get; set; } = "";
    public DateOnly? DueOn { get; set; }
    public DateTimeOffset? DoneAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>İlan ya da kullanıcı şikâyeti. Yönetim panelinde kuyruğa düşer.</summary>
public class Report
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ReporterId { get; set; }
    public ReportTarget Target { get; set; }
    public Guid TargetId { get; set; }
    public string Reason { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ResolvedAt { get; set; }
    public string? Resolution { get; set; }
}

/// <summary>Gönderilecek e-posta kuyruğu. İstek beklemez; arka plan işi gönderir ve hata alırsa yeniden dener.</summary>
public class OutboxEmail
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public string To { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Html { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? SentAt { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset NextAttemptAt { get; set; } = DateTimeOffset.UtcNow;
    public string? LastError { get; set; }
}

/// <summary>Yapay zekâ çağrısı kaydı: istek sınırı uygulama yeniden başlasa da korunur.</summary>
public class LlmCall
{
    public long Id { get; set; }
    public Guid UserId { get; set; }
    public DateTimeOffset At { get; set; }
}

/// <summary>
/// Belgeyle doğrulama isteği. Belge şifreli saklanır ve yönetici karar verince silinir; geriye yalnızca
/// türü, notu ve kararı kalır.
/// </summary>
public class VerificationRequest
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public VerificationDocKind Kind { get; set; }
    public string Note { get; set; } = "";
    public string? Link { get; set; }
    public string? FileName { get; set; }
    public string? FileType { get; set; }
    public byte[]? File { get; set; }
    public VerificationRequestStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReviewedAt { get; set; }
    public string? ReviewNote { get; set; }
}
