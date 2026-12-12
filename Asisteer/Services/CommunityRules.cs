using Asisteer.Data;

namespace Asisteer.Services;

/// <summary>İlana başvurmadan soru sorma kuralları. Veritabanı kullanmaz.</summary>
public static class EnquiryRules
{
    public const int MaxPerListing = 3;
    public const int MinLength = 10;
    public const int MaxQuestion = 600;
    public const int MaxAnswer = 1500;

    public static string? QuestionError(string? text, int alreadyAsked, ListingStatus status)
    {
        if (status == ListingStatus.Closed) return "Kapanan ilana soru sorulamaz.";
        if (alreadyAsked >= MaxPerListing) return $"Bir ilana en fazla {MaxPerListing} soru sorabilirsin.";
        var t = text?.Trim() ?? "";
        if (t.Length < MinLength) return $"Sorunu en az {MinLength} karakterle yaz.";
        if (t.Length > MaxQuestion) return $"Soru en fazla {MaxQuestion} karakter olabilir.";
        return null;
    }

    public static string? AnswerError(string? text)
    {
        var t = text?.Trim() ?? "";
        if (t.Length < 2) return "Cevabı yaz.";
        if (t.Length > MaxAnswer) return $"Cevap en fazla {MaxAnswer} karakter olabilir.";
        return null;
    }
}

public static class SavedSearchRules
{
    public const int MaxPerStudent = 10;
}

/// <summary>Başvuruya bağlı mesajlaşma kuralları.</summary>
public static class MessageRules
{
    public const int MaxLength = 2000;

    /// <summary>Mesaj geri çekilmiş başvuruda yazılamaz; diğer bütün durumlarda iki taraf da yazabilir.</summary>
    public static bool CanWrite(ApplicationStatus status) => status != ApplicationStatus.Withdrawn;

    public static string? TextError(string? text)
    {
        var t = text?.Trim() ?? "";
        if (t.Length == 0) return "Mesajını yaz.";
        if (t.Length > MaxLength) return $"Mesaj en fazla {MaxLength} karakter olabilir.";
        return null;
    }
}

/// <summary>Aday havuzu ve davet kuralları.</summary>
public static class InvitationRules
{
    public const int MaxPerDay = 20;
    public const int MaxNote = 500;
}

/// <summary>Şikâyet kuralları.</summary>
public static class ReportRules
{
    public const int MinReason = 10;
    public const int MaxReason = 1000;
    public const int MaxOpenPerUser = 10;

    public static string? ReasonError(string? text)
    {
        var t = text?.Trim() ?? "";
        if (t.Length < MinReason) return $"Şikâyet nedenini en az {MinReason} karakterle yaz.";
        if (t.Length > MaxReason) return $"Şikâyet en fazla {MaxReason} karakter olabilir.";
        return null;
    }
}
