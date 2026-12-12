using Asisteer.Data;

namespace Asisteer.Services;

/// <summary>Profil tamamlanma göstergesi: her adım bir puan; sıradaki eksik adım önerilir. Veritabanı kullanmaz.</summary>
public static class ProfileStrength
{
    public sealed record Step(string Text, string Link, bool Done);

    public sealed record Result(int Percent, IReadOnlyList<Step> Steps)
    {
        public Step? Next => Steps.FirstOrDefault(s => !s.Done);
    }

    public static Result ForStudent(StudentProfile p, bool hasCv, bool accountEmailConfirmed, bool institutionalVerified)
    {
        var steps = new List<Step>
        {
            new("Temel bilgiler (ad, okul, bölüm, şehir)", "/ogrenci/profil/duzenle",
                p.FullName.Length >= 3 && !string.IsNullOrWhiteSpace(p.University) && !string.IsNullOrWhiteSpace(p.DepartmentLabel) && !string.IsNullOrWhiteSpace(p.City)),
            new("En az 3 beceri ekle", "/ogrenci/profil/duzenle", p.Skills.Count >= 3),
            new("Hedefini en az 100 karakterle anlat", "/ogrenci/profil/duzenle", (p.Goal?.Trim().Length ?? 0) >= 100),
            new("CV ekle", "/ogrenci/profil/duzenle#cv", hasCv),
            new("GitHub ya da başka bir bağlantı ekle", "/ogrenci/profil/duzenle", !string.IsNullOrWhiteSpace(p.GithubUrl) || p.OtherLinkList.Count > 0),
            new("Hesap e-postanı doğrula", "/ogrenci/profil/duzenle#hesap", accountEmailConfirmed),
            new("Okul e-postanı doğrula (mavi rozet)", "/ogrenci/profil?dogrula=1", institutionalVerified),
        };
        var done = steps.Count(s => s.Done);
        return new Result((int)Math.Round(100.0 * done / steps.Count), steps);
    }
}
