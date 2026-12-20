using Asisteer.Data;
using Asisteer.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Asisteer.Services;

/// <summary>
/// Profil formundaki eğitim ve deneyim satırlarını doğrular ve kayda çevirir. Boş satırlar atlanır; hatalar ilgili
/// alanın altına yazılır. Yıllar 1950 ile gelecek 7 yıl arasında, bitiş başlangıçtan önce olamaz.
/// </summary>
public static class CareerForm
{
    public static int MinYear => 1950;
    public static int MaxYear => DateTime.UtcNow.Year + 7;

    public static List<EducationEntry> ReadEducation(IList<EducationRowVm>? rows, ModelStateDictionary state, string prefix = "Educations")
    {
        var list = new List<EducationEntry>();
        if (rows is null) return list;
        for (var i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            if (r is null || r.IsBlank) continue;
            var key = $"{prefix}[{i}]";
            var institution = Clean(r.Institution, EducationEntry.MaxText);
            if (institution.Length < 2) state.AddModelError($"{key}.Institution", "Okulun adını yaz.");
            if (r.Level is null || !Enum.IsDefined(r.Level.Value)) state.AddModelError($"{key}.Level", "Düzeyi seç.");
            CheckYears(r.StartYear, r.Ongoing ? null : r.EndYear, null, null, $"{key}.StartYear", $"{key}.EndYear", state);
            if (list.Count >= EducationEntry.MaxEntries)
            {
                state.AddModelError($"{key}.Institution", $"En fazla {EducationEntry.MaxEntries} eğitim kaydı eklenebilir.");
                continue;
            }
            list.Add(new EducationEntry
            {
                Level = r.Level ?? EducationLevel.Other,
                Field = Clean(r.Field, EducationEntry.MaxText),
                Institution = institution,
                StartYear = r.StartYear,
                EndYear = r.Ongoing ? null : r.EndYear,
                Ongoing = r.Ongoing,
                Thesis = NullIfEmpty(Clean(r.Thesis, EducationEntry.MaxThesis)),
            });
        }
        return list.Ordered().ToList();
    }

    public static List<ExperienceEntry> ReadExperience(IList<ExperienceRowVm>? rows, ModelStateDictionary state, string prefix = "Experiences")
    {
        var list = new List<ExperienceEntry>();
        if (rows is null) return list;
        for (var i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            if (r is null || r.IsBlank) continue;
            var key = $"{prefix}[{i}]";
            var title = Clean(r.Title, ExperienceEntry.MaxText);
            var organization = Clean(r.Organization, ExperienceEntry.MaxText);
            if (title.Length < 2) state.AddModelError($"{key}.Title", "Görevini yaz.");
            if (organization.Length < 2) state.AddModelError($"{key}.Organization", "Kurumun adını yaz.");
            if (r.Kind is ExperienceKind k && !Enum.IsDefined(k)) state.AddModelError($"{key}.Kind", "Türü seç.");
            if (r.StartMonth is int sm && sm is < 1 or > 12) state.AddModelError($"{key}.StartYear", "Ayı listeden seç.");
            if (r.EndMonth is int em && em is < 1 or > 12) state.AddModelError($"{key}.EndYear", "Ayı listeden seç.");
            CheckYears(r.StartYear, r.Current ? null : r.EndYear, r.StartMonth, r.Current ? null : r.EndMonth, $"{key}.StartYear", $"{key}.EndYear", state);
            if (list.Count >= ExperienceEntry.MaxEntries)
            {
                state.AddModelError($"{key}.Title", $"En fazla {ExperienceEntry.MaxEntries} deneyim eklenebilir.");
                continue;
            }
            list.Add(new ExperienceEntry
            {
                Title = title,
                Organization = organization,
                Unit = NullIfEmpty(Clean(r.Unit, ExperienceEntry.MaxText)),
                Kind = r.Kind ?? ExperienceKind.Academic,
                StartYear = r.StartYear,
                StartMonth = r.StartYear is null ? null : r.StartMonth,
                EndYear = r.Current ? null : r.EndYear,
                EndMonth = r.Current || r.EndYear is null ? null : r.EndMonth,
                Current = r.Current,
                Summary = NullIfEmpty(Clean(r.Summary, ExperienceEntry.MaxSummary)),
            });
        }
        return list.Ordered().ToList();
    }

    public static List<ProjectEntry> ReadProjects(IList<ProjectRowVm>? rows, ModelStateDictionary state, string prefix = "Projects")
    {
        var list = new List<ProjectEntry>();
        if (rows is null) return list;
        for (var i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            if (r is null || r.IsBlank) continue;
            var key = $"{prefix}[{i}]";
            var title = Clean(r.Title, ProjectEntry.MaxTitle);
            if (title.Length < 2) state.AddModelError($"{key}.Title", "Projenin adını yaz.");
            string? url = null;
            if (!string.IsNullOrWhiteSpace(r.Url) && !TextUtil.TryHttpsUrl(r.Url, out url))
                state.AddModelError($"{key}.Url", "Bağlantı https:// ile başlamalı.");
            if (r.Year is int y && (y < MinYear || y > DateTime.UtcNow.Year)) state.AddModelError($"{key}.Year", "Geçerli bir yıl yaz.");
            if (list.Count >= ProjectEntry.MaxEntries)
            {
                state.AddModelError($"{key}.Title", $"En fazla {ProjectEntry.MaxEntries} proje eklenebilir.");
                continue;
            }
            list.Add(new ProjectEntry
            {
                Title = title,
                Summary = NullIfEmpty(Clean(r.Summary, ProjectEntry.MaxSummary)),
                Skills = TextUtil.ParseTags(r.SkillsText).Take(ProjectEntry.MaxSkills).ToList(),
                Url = url,
                Year = r.Year,
            });
        }
        return list.OrderByDescending(p => p.Year ?? 0).ToList();
    }

    public static List<CertificationEntry> ReadCertifications(IList<CertificationRowVm>? rows, ModelStateDictionary state, string prefix = "Certifications")
    {
        var list = new List<CertificationEntry>();
        if (rows is null) return list;
        for (var i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            if (r is null || r.IsBlank) continue;
            var key = $"{prefix}[{i}]";
            var name = Clean(r.Name, CertificationEntry.MaxText);
            if (name.Length < 2) state.AddModelError($"{key}.Name", "Belgenin adını yaz.");
            if (r.Year is int y && (y < MinYear || y > DateTime.UtcNow.Year)) state.AddModelError($"{key}.Year", "Geçerli bir yıl yaz.");
            if (list.Count >= CertificationEntry.MaxEntries)
            {
                state.AddModelError($"{key}.Name", $"En fazla {CertificationEntry.MaxEntries} sertifika eklenebilir.");
                continue;
            }
            list.Add(new CertificationEntry
            {
                Name = name,
                Issuer = NullIfEmpty(Clean(r.Issuer, CertificationEntry.MaxText)),
                Year = r.Year,
                Skill = NullIfEmpty(Clean(r.Skill, CertificationEntry.MaxText)),
            });
        }
        return list;
    }

    public static List<LanguageEntry> ReadLanguages(IList<LanguageRowVm>? rows, ModelStateDictionary state, string prefix = "Languages")
    {
        var list = new List<LanguageEntry>();
        if (rows is null) return list;
        for (var i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            if (r is null || r.IsBlank) continue;
            var key = $"{prefix}[{i}]";
            var name = Clean(r.Name, 40);
            if (name.Length < 2) state.AddModelError($"{key}.Name", "Dili yaz.");
            if (!LanguageEntry.Levels.Contains(r.Level)) state.AddModelError($"{key}.Level", "Düzeyi seç.");
            if (list.Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase))) continue;
            if (list.Count >= LanguageEntry.MaxEntries)
            {
                state.AddModelError($"{key}.Name", $"En fazla {LanguageEntry.MaxEntries} dil eklenebilir.");
                continue;
            }
            list.Add(new LanguageEntry { Name = name, Level = r.Level ?? "" });
        }
        return list;
    }

    private static void CheckYears(int? start, int? end, int? startMonth, int? endMonth, string startKey, string endKey, ModelStateDictionary state)
    {
        if (start is int s && (s < MinYear || s > MaxYear)) state.AddModelError(startKey, $"Yıl {MinYear}-{MaxYear} arasında olmalı.");
        if (end is int e && (e < MinYear || e > MaxYear)) state.AddModelError(endKey, $"Yıl {MinYear}-{MaxYear} arasında olmalı.");
        if (start is int a && end is int b && (b < a || (b == a && startMonth is int m1 && endMonth is int m2 && m2 < m1)))
            state.AddModelError(endKey, "Bitiş, başlangıçtan önce olamaz.");
    }

    private static string Clean(string? value, int max)
    {
        var s = string.Join(' ', (value ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return s.Length <= max ? s : s[..max].TrimEnd();
    }

    private static string? NullIfEmpty(string s) => s.Length == 0 ? null : s;
}
