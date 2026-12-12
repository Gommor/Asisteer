namespace Asisteer.Data;

/// <summary>Arayüzde gösterilen Türkçe etiketler.</summary>
public static class Labels
{
    public static string Label(this UserRole v) => v == UserRole.Mentor ? "Akademisyen" : "Öğrenci";

    public static string Label(this Stage v) => v switch
    {
        Stage.Associate => "Ön lisans",
        Stage.Undergraduate => "Lisans",
        Stage.Masters => "Yüksek lisans",
        _ => "Doktora",
    };

    public static string Label(this StudyStatus v) => v == StudyStatus.Student ? "öğrencisi" : "mezunu";

    public static string LevelLabel(Stage stage, StudyStatus status) => $"{stage.Label()} {status.Label()}";

    public static string LevelLabel(string key)
    {
        var parts = key.Split(':');
        return LevelLabel(Enum.Parse<Stage>(parts[0]), Enum.Parse<StudyStatus>(parts[1]));
    }

    public static string LevelKey(Stage stage, StudyStatus status) => $"{stage}:{status}";

    public static IEnumerable<string> AllLevelKeys =>
        Enum.GetValues<Stage>().SelectMany(s => Enum.GetValues<StudyStatus>().Select(st => LevelKey(s, st)));

    public static string Label(this WorkMode v) => v switch
    {
        WorkMode.Remote => "Uzaktan",
        WorkMode.Hybrid => "Hibrit",
        _ => "Yerinde",
    };

    public static string Label(this ListingStatus v) => v switch
    {
        ListingStatus.Draft => "Taslak",
        ListingStatus.Published => "Yayında",
        ListingStatus.Full => "Kapasite doldu",
        _ => "Kapandı",
    };

    public static string Label(this OutputType v) => v switch
    {
        OutputType.Publication => "Yayın",
        OutputType.Thesis => "Tez",
        OutputType.Field => "Saha çalışması",
        OutputType.Data => "Veri",
        _ => "Diğer",
    };

    public static string Label(this Compensation v) => v == Compensation.Paid ? "Ücretli" : "Gönüllü";

    public static string Label(this InstitutionType v) => v switch
    {
        InstitutionType.University => "Üniversite",
        InstitutionType.ResearchInstitute => "Araştırma merkezi / enstitü",
        InstitutionType.PublicAgency => "Kamu kurumu",
        InstitutionType.NonProfit => "STK / vakıf",
        _ => "Özel sektör Ar-Ge",
    };

    public static string Label(this QuestionType v) => v switch
    {
        QuestionType.Paragraph => "Paragraf",
        QuestionType.ShortText => "Kısa cevap",
        QuestionType.YesNo => "Evet / hayır",
        QuestionType.Dropdown => "Açılır liste",
        QuestionType.MultipleChoice => "Çoktan seçmeli",
        QuestionType.Date => "Tarih",
        _ => "Sayı",
    };

    public static string Label(this ApplicationStatus v) => v switch
    {
        ApplicationStatus.Pending => "Değerlendiriliyor",
        ApplicationStatus.Waitlisted => "Bekleme listesinde",
        ApplicationStatus.Accepted => "Kabul edildi",
        ApplicationStatus.Rejected => "Reddedildi",
        ApplicationStatus.Withdrawn => "Geri çekildi",
        _ => "İlan kapandı",
    };

    public static string BadgeClass(this ApplicationStatus v) => v switch
    {
        ApplicationStatus.Accepted => "b-ok",
        ApplicationStatus.Rejected or ApplicationStatus.Closed => "b-bad",
        ApplicationStatus.Waitlisted => "b-warn",
        ApplicationStatus.Withdrawn => "b-mute",
        _ => "b-info",
    };

    public static string BadgeClass(this ListingStatus v) => v switch
    {
        ListingStatus.Published => "b-ok",
        ListingStatus.Full => "b-warn",
        ListingStatus.Closed => "b-bad",
        _ => "b-mute",
    };

    public static string Label(this ProjectStatus v) => v == ProjectStatus.Active ? "Devam ediyor" : "Tamamlandı";

    public static string Label(this CheckInAnswer v) => v switch
    {
        CheckInAnswer.Ongoing => "Devam ediyor",
        CheckInAnswer.Problem => "Sorun var",
        _ => "Bitti",
    };

    public static string Label(this LetterStatus v) => v == LetterStatus.Approved ? "Onaylandı" : "Taslak";

    public static string Label(this WorkModes v)
    {
        var parts = new List<string>();
        if (v.HasFlag(WorkModes.Remote)) parts.Add("Uzaktan");
        if (v.HasFlag(WorkModes.Hybrid)) parts.Add("Hibrit");
        if (v.HasFlag(WorkModes.OnSite)) parts.Add("Yerinde");
        return parts.Count == 0 ? "-" : string.Join(", ", parts);
    }

    public static WorkModes ToFlag(this WorkMode v) => v switch
    {
        WorkMode.Remote => WorkModes.Remote,
        WorkMode.Hybrid => WorkModes.Hybrid,
        _ => WorkModes.OnSite,
    };

    /// <summary>Türkiye sabit UTC+3 kullanır.</summary>
    public static string Date(this DateTimeOffset v) => v.ToOffset(TimeSpan.FromHours(3)).ToString("dd.MM.yyyy");

    public static string DateTime(this DateTimeOffset v) => v.ToOffset(TimeSpan.FromHours(3)).ToString("dd.MM.yyyy HH:mm");

    public static string[] StudentEvalLabels => ["Güvenilirlik", "İş kalitesi", "Öğrenme hızı"];

    public static string[] MentorEvalLabels => ["İletişim", "Yönlendirme", "Zamanına saygı"];

    public static string Label(this VerificationDocKind v) => v switch
    {
        VerificationDocKind.Graduate => "Mezun belgesi",
        VerificationDocKind.Institution => "Kurum görev belgesi",
        _ => "Öğrenci ya da personel belgesi",
    };

    public static string Label(this VerificationRequestStatus v) => v switch
    {
        VerificationRequestStatus.Pending => "İnceleniyor",
        VerificationRequestStatus.Approved => "Onaylandı",
        _ => "Reddedildi",
    };
}
