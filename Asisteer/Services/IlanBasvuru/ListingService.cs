using Asisteer.Data;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Services;

public class ListingService(AppDbContext db)
{
    public async Task<string> UniqueSlugAsync(string title)
    {
        var baseSlug = TextUtil.Slugify(title);
        var slug = baseSlug;
        for (var i = 2; await db.Listings.AnyAsync(l => l.Slug == slug); i++)
            slug = $"{baseSlug}-{i}";
        return slug;
    }

    /// <summary>Yayın için eksikleri döner. Boşsa ilan yayınlanabilir.</summary>
    public static List<string> PublishProblems(Listing l)
    {
        var p = new List<string>();
        if (l.Title.Trim().Length < 5) p.Add("Başlık en az 5 karakter olmalı.");
        if (l.Description.Trim().Length < 50) p.Add("Açıklama en az 50 karakter olmalı.");
        if (!l.Requirements.Any(r => r.Importance == Importance.Required)) p.Add("En az bir gerekli beceri ekle.");
        if (l.DurationWeeks is < 1 or > 104) p.Add("Süreyi 1-104 hafta arasında gir.");
        if (l.HoursPerWeek is < 1 or > 60) p.Add("Haftalık saati 1-60 arasında gir.");
        if (l.WorkMode != WorkMode.Remote && (l.Locations.Count == 0 || l.Locations.Any(x => !Catalog.IsCity(x.City)))) p.Add("Hibrit ve yerinde ilanlar için en az bir şehir seç.");
        if (l.Capacity is < 1 or > 100) p.Add("Kapasiteyi 1-100 arasında gir.");
        if (l.CandidateLevels.Count == 0) p.Add("En az bir aday seviyesi seç.");
        if (l.Compensation == Compensation.Paid && string.IsNullOrWhiteSpace(l.CompensationNote))
            p.Add("Ücretli ilanlarda ücret açıklaması gerekli.");
        if (l.Status == ListingStatus.Draft && DateProblem(l.ApplyBy, l.StartsAround, Clock.Today(), true) is string dateError) p.Add(dateError);
        p.AddRange(ValidateQuestions(l.Questions));
        return p;
    }

    /// <summary>
    /// Düşük ilgide akademisyene gösterilen ipucu: çok görüntülenip az başvuru alan ilan için beceri listesini
    /// daraltma önerisi. Veri azken (30 görüntülenmeden önce) ipucu verilmez.
    /// </summary>
    public static string? InterestTip(int views, int applications, int skillCount)
    {
        if (views < 30) return null;
        var rate = (double)applications / views;
        if (rate >= 0.03) return null;
        return skillCount > 5
            ? $"İlan {views} kez görüntülendi ama {applications} başvuru aldı. {skillCount} beceri istiyorsun; olmazsa olmaz 3-5 beceriye indirmek başvuruyu artırabilir."
            : $"İlan {views} kez görüntülendi ama {applications} başvuru aldı. Açıklamada öğrencinin ne öğreneceğini ve haftalık beklentiyi netleştirmek yardımcı olabilir.";
    }

    /// <summary>
    /// Tarih kuralı: son başvuru günü bugünden önce olamaz (taslakta), en fazla bir yıl sonrası olabilir;
    /// başlangıç günü son başvurudan önce olamaz. Uygunsa null.
    /// </summary>
    public static string? DateProblem(DateOnly? applyBy, DateOnly? startsAround, DateOnly today, bool isDraft)
    {
        if (applyBy is DateOnly a)
        {
            if (isDraft && a < today) return "Son başvuru tarihi bugünden önce olamaz.";
            if (a > today.AddYears(1)) return "Son başvuru tarihi en fazla bir yıl sonrası olabilir.";
        }
        if (startsAround is DateOnly s)
        {
            if (applyBy is DateOnly b && s < b) return "Başlangıç tarihi son başvuru tarihinden önce olamaz.";
            if (s > today.AddYears(2)) return "Başlangıç tarihi en fazla iki yıl sonrası olabilir.";
        }
        return null;
    }

    public static List<string> ValidateQuestions(IReadOnlyList<ListingQuestion> questions)
    {
        var p = new List<string>();
        if (questions.Count > ListingQuestion.MaxQuestions)
            p.Add($"En fazla {ListingQuestion.MaxQuestions} soru eklenebilir.");
        for (var i = 0; i < questions.Count; i++)
        {
            var q = questions[i];
            var n = i + 1;
            if (string.IsNullOrWhiteSpace(q.Text)) p.Add($"{n}. sorunun metni boş.");
            else if (q.Text.Length > ListingQuestion.MaxTextLength) p.Add($"{n}. sorunun metni en fazla {ListingQuestion.MaxTextLength} karakter olabilir.");
            if (q.HasOptions)
            {
                if (q.Options.Count < 2) p.Add($"{n}. soru için en az 2 seçenek gerekli.");
                if (q.Options.Count > ListingQuestion.MaxOptions) p.Add($"{n}. soruda en fazla {ListingQuestion.MaxOptions} seçenek olabilir.");
                if (q.Options.Any(o => o.Length > ListingQuestion.MaxOptionLength)) p.Add($"{n}. soruda bir seçenek çok uzun.");
            }
        }
        return p;
    }

    /// <summary>Kapasiteye göre durumu eşitler. Kapasite artınca bekleme listesindekiler değerlendirmeye alınır.</summary>
    public async Task SyncCapacityStatusAsync(Listing listing)
    {
        if (listing.Status == ListingStatus.Published && listing.AcceptedCount >= listing.Capacity)
            listing.Status = ListingStatus.Full;
        else if (listing.Status == ListingStatus.Full && listing.AcceptedCount < listing.Capacity)
        {
            listing.Status = ListingStatus.Published;
            var waiting = await db.Applications
                .Where(a => a.ListingId == listing.Id && a.Status == ApplicationStatus.Waitlisted).ToListAsync();
            foreach (var a in waiting) a.Status = ApplicationStatus.Pending;
        }
    }
}
