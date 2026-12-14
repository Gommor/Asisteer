namespace Asisteer.Data;

public enum UserRole { Student, Mentor }

/// <summary>Eğitim seviyesi. Sıra anlamlıdır (ön lisanstan doktoraya).</summary>
public enum Stage { Associate = 0, Undergraduate = 1, Masters = 2, PhD = 3 }

public enum StudyStatus { Student, Graduate }

/// <summary>İlanın çalışma şekli.</summary>
public enum WorkMode { Remote, Hybrid, OnSite }

/// <summary>Öğrencinin kabul ettiği çalışma şekilleri (birden fazla seçilebilir).</summary>
[Flags]
public enum WorkModes { None = 0, Remote = 1, Hybrid = 2, OnSite = 4 }

public enum ListingStatus { Draft, Published, Full, Closed }

public enum OutputType { Publication, Thesis, Field, Data, Other }

/// <summary>Gönüllü: ücret yok (referans, sertifika, deneyim). Ücretli: burs, proje bütçesi ya da maaş.</summary>
public enum Compensation { Volunteer, Paid }

public enum InstitutionType { University, ResearchInstitute, PublicAgency, NonProfit, Private }

public enum QuestionType { Paragraph, ShortText, YesNo, Dropdown, MultipleChoice, Date, Number }

public enum ApplicationStatus { Pending, Waitlisted, Accepted, Rejected, Withdrawn, Closed }

public enum ProjectStatus { Active, Completed }

public enum CheckInAnswer { Ongoing, Problem, Done }

public enum LetterStatus { Draft, Approved }

/// <summary>Tek kullanımlık e-posta bağlantısının amacı. Kurumsal rozet, hesap e-postasını doğrulama ya da şifre sıfırlama.</summary>
public enum EmailPurpose { Institutional = 0, AccountEmail = 1, PasswordReset = 2, AccountDeletion = 3 }

/// <summary>Site içi bildirimin türü. Zil menüsünde simge ve e-posta özetinde gruplama için.</summary>
public enum NotificationKind
{
    ApplicationReceived = 0,
    ApplicationDecided = 1,
    Message = 2,
    EnquiryReceived = 3,
    EnquiryAnswered = 4,
    Invitation = 5,
    DeadlineSoon = 6,
    NewListings = 7,
    Milestone = 8,
    Moderation = 9,
    Verification = 10,
}

/// <summary>Şikâyet edilen şey.</summary>
public enum ReportTarget { Listing = 0, User = 1 }

/// <summary>Belgeyle doğrulamada kişinin durumu.</summary>
public enum VerificationDocKind
{
    /// <summary>Mezun: e-Devlet mezun belgesi.</summary>
    Graduate = 0,
    /// <summary>Üniversite dışında çalışan araştırmacı: kurum görev belgesi ya da kurum sayfasındaki profili.</summary>
    Institution = 1,
    /// <summary>Öğrenci ya da akademisyen, ama kurum e-postası yok ya da kapanmış: öğrenci/personel belgesi.</summary>
    Enrolment = 2,
}

public enum VerificationRequestStatus { Pending = 0, Approved = 1, Rejected = 2 }
