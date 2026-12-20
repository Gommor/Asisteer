using Asisteer.Data;
using Asisteer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

/// <summary>Öğrencinin kaydettikleri, kayıtlı aramaları, görünürlük tercihleri ve davetleri.</summary>
[Authorize(Roles = nameof(UserRole.Student))]
public class StudentHubController(AppDbContext db) : AppController
{
    public sealed class SavedVm
    {
        public List<Listing> Listings { get; set; } = [];
        public List<SavedSearch> Searches { get; set; } = [];
        public bool WeeklyDigest { get; set; }
        public bool FitDigest { get; set; }
        public DateOnly Today { get; set; }
    }

    [HttpGet("/ogrenci/kaydettiklerim")]
    public async Task<IActionResult> Saved()
    {
        var me = CurrentUserId;
        return View(new SavedVm
        {
            Listings = (await db.SavedListings.AsNoTracking().Where(s => s.StudentId == me)
                .Include(s => s.Listing).ThenInclude(l => l.Mentor).ThenInclude(u => u.MentorProfile)
                .OrderByDescending(s => s.CreatedAt).ToListAsync())
                .Select(s => s.Listing).ToList(),
            Searches = await db.SavedSearches.AsNoTracking().Where(s => s.StudentId == me).OrderByDescending(s => s.CreatedAt).ToListAsync(),
            WeeklyDigest = await db.Users.AsNoTracking().Where(u => u.Id == me).Select(u => u.WeeklyDigest).FirstAsync(),
            FitDigest = await db.Users.AsNoTracking().Where(u => u.Id == me).Select(u => u.FitDigest).FirstAsync(),
            Today = Clock.Today(),
        });
    }

    [HttpPost("/ogrenci/aramalar/{id:guid}/sil")]
    public async Task<IActionResult> DeleteSearch(Guid id)
    {
        var me = CurrentUserId;
        await db.SavedSearches.Where(s => s.Id == id && s.StudentId == me).ExecuteDeleteAsync();
        Flash("Kayıtlı arama silindi.");
        return Redirect("/ogrenci/kaydettiklerim");
    }

    [HttpPost("/ogrenci/haftalik-ozet")]
    public async Task<IActionResult> WeeklyDigest(bool acik)
    {
        var me = CurrentUserId;
        await db.Users.Where(u => u.Id == me).ExecuteUpdateAsync(s => s.SetProperty(u => u.WeeklyDigest, acik));
        Flash(acik ? "Haftalık özet açıldı: kayıtlı aramalarına uyan yeni ilanlar haftada bir e-postayla gelir." : "Haftalık özet kapatıldı.");
        return Redirect("/ogrenci/kaydettiklerim");
    }

    /// <summary>Uygun ilan özeti: eşleştirmenin "Çok uyumlu" bulduğu yeni ilanlar haftada bir e-postayla.</summary>
    [HttpPost("/ogrenci/uygun-ilan-ozeti")]
    public async Task<IActionResult> FitDigest(bool acik, string? donus)
    {
        var me = CurrentUserId;
        // Açılınca ilk özet bir hafta sonra; o ana kadar yayınlanan ilanlar zaten panelde görünüyor.
        DateTimeOffset? start = DateTimeOffset.UtcNow;
        if (acik)
            await db.Users.Where(u => u.Id == me).ExecuteUpdateAsync(s => s.SetProperty(u => u.FitDigest, true).SetProperty(u => u.FitDigestSentAt, start));
        else
            await db.Users.Where(u => u.Id == me).ExecuteUpdateAsync(s => s.SetProperty(u => u.FitDigest, false));
        Flash(acik ? "Uygun ilan özeti açıldı: sana çok uyumlu yeni ilanlar haftada bir e-postayla gelir." : "Uygun ilan özeti kapatıldı.");
        return LocalRedirect(donus is "/ogrenci" ? donus : "/ogrenci/kaydettiklerim");
    }

    /// <summary>"Projelere açığım": akademisyenler aday havuzunda görür. Ad ve iletişim bilgileri havuzda gösterilmez.</summary>
    [HttpPost("/ogrenci/gorunurluk")]
    public async Task<IActionResult> Visibility(bool acik, bool projeler, string? donus)
    {
        var me = CurrentUserId;
        await db.StudentProfiles.Where(p => p.UserId == me).ExecuteUpdateAsync(s => s
            .SetProperty(p => p.OpenToProjects, acik)
            .SetProperty(p => p.ShowCompletedProjects, projeler));
        Flash("Görünürlük tercihlerin kaydedildi.");
        return LocalRedirect(donus is "/ogrenci" or "/ogrenci/profil/duzenle" ? donus : "/ogrenci");
    }
}
