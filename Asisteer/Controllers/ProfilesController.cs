using Asisteer.Data;
using Asisteer.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

public class ProfilesController(AppDbContext db) : AppController
{
    /// <summary>Öğrenci profilini yalnızca kendisi ve ona gelen başvuruyu alan akademisyenler görür.</summary>
    [Authorize, HttpGet("/ogrenciler/{id:guid}")]
    public async Task<IActionResult> Student(Guid id)
    {
        var self = id == CurrentUserId;
        var mentorHasApplication = IsMentor && await db.Applications.AnyAsync(a => a.StudentId == id && a.Listing.MentorId == CurrentUserId);
        if (!self && !mentorHasApplication) return NotFound();

        var profile = await db.StudentProfiles.AsNoTracking().Include(p => p.Department).Include(p => p.User).FirstOrDefaultAsync(p => p.UserId == id);
        if (profile is null) return NotFound();

        var projects = await db.Projects.AsNoTracking()
            .Where(p => p.Application.StudentId == id && p.Status == ProjectStatus.Completed)
            .Include(p => p.Application).ThenInclude(a => a.Listing).ThenInclude(l => l.Mentor).ThenInclude(u => u.MentorProfile)
            .Include(p => p.Evaluations)
            .Include(p => p.ReferenceLetter)
            .OrderByDescending(p => p.CompletedAt).ToListAsync();

        return View(new StudentPublicVm
        {
            Profile = profile,
            IsSelf = self,
            HasCv = await db.StudentCvs.AsNoTracking().AnyAsync(c => c.UserId == id),
            Projects = projects.Select(p => new CompletedProjectVm
            {
                Project = p,
                MentorName = p.Application.Listing.Mentor.MentorProfile?.FullName ?? "Akademisyen",
                // Yalnızca akademisyenin cümlesi görünür; puanlar görünmez.
                MentorComment = p.Evaluations.FirstOrDefault(e => e.FromSide == UserRole.Mentor)?.Comment,
                LetterText = p.ReferenceLetter is { Status: LetterStatus.Approved } l ? l.Text : null,
            }).ToList(),
        });
    }

    /// <summary>CV'yi öğrenci kendisi, başvurduğu ilanın akademisyeni de açar.</summary>
    [Authorize, HttpGet("/cv/{id:guid}")]
    public async Task<IActionResult> Cv(Guid id)
    {
        var self = id == CurrentUserId;
        var mentorHasApplication = IsMentor && await db.Applications.AnyAsync(a =>
            a.StudentId == id && a.Listing.MentorId == CurrentUserId);
        if (!self && !mentorHasApplication) return NotFound();

        var cv = await db.StudentCvs.AsNoTracking().FirstOrDefaultAsync(c => c.UserId == id);
        if (cv is null) return NotFound();
        return File(cv.Content, "application/pdf");
    }

    [HttpGet("/akademisyenler/{id:guid}")]
    public async Task<IActionResult> Mentor(Guid id)
    {
        var profile = await db.MentorProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == id);
        if (profile is null) return NotFound();

        var listings = await db.Listings.AsNoTracking()
            .Where(l => l.MentorId == id && (l.Status == ListingStatus.Published || l.Status == ListingStatus.Full))
            .OrderByDescending(l => l.PublishedAt).ToListAsync();
        var scores = await db.Evaluations.AsNoTracking()
            .Where(e => e.ToUserId == id && e.FromSide == UserRole.Student)
            .Select(e => (e.Score1 + e.Score2 + e.Score3) / 3.0).ToListAsync();
        var completed = await db.Projects.CountAsync(p => p.Status == ProjectStatus.Completed && p.Application.Listing.MentorId == id);

        return View(new MentorPublicVm
        {
            Profile = profile,
            Listings = listings,
            CompletedProjects = completed,
            Rating = scores.Count >= 3 ? new RatingVm { Average = scores.Average(), Count = scores.Count } : null,
        });
    }
}
