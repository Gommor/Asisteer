using Asisteer.Data;
using Asisteer.Models;
using Asisteer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Controllers;

public class ProfilesController(AppDbContext db, CvProtector cvs, OrcidService orcid) : AppController
{
    /// <summary>Öğrenci profilini yalnızca kendisi ve ona gelen başvuruyu alan akademisyenler görür.</summary>
    [Authorize, HttpGet("/ogrenciler/{id:guid}")]
    public async Task<IActionResult> Student(Guid id)
    {
        var self = id == CurrentUserId;
        if (!await StudentDataAccess.CanViewAsync(db, CurrentUserId, IsMentor, id)) return NotFound();

        var profile = await db.StudentProfiles.AsNoTracking().Include(p => p.Department).Include(p => p.User).FirstOrDefaultAsync(p => p.UserId == id);
        if (profile is null) return NotFound();
        if (profile.PublishedAt is null) return self ? Redirect("/ogrenci/baslangic") : NotFound();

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

    /// <summary>CV'yi öğrenci kendisi açar; akademisyen yalnızca açık veya kabul edilmiş bir başvuruda açar.</summary>
    [Authorize, HttpGet("/cv/{id:guid}")]
    public async Task<IActionResult> Cv(Guid id)
    {
        if (!await StudentDataAccess.CanViewCvAsync(db, CurrentUserId, IsMentor, id)) return NotFound();

        var cv = await db.StudentCvs.AsNoTracking().FirstOrDefaultAsync(c => c.UserId == id);
        if (cv is null) return NotFound();
        StudentDataAccess.ApplyCvHeaders(Response.Headers);
        var pdf = cvs.Unprotect(cv.Content);
        if (pdf is null) return NotFound();
        return File(pdf, "application/pdf");
    }

    [HttpGet("/akademisyenler/{id:guid}")]
    public async Task<IActionResult> Mentor(Guid id)
    {
        var self = User.Identity?.IsAuthenticated == true && id == CurrentUserId;
        var profile = await db.MentorProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == id);
        if (profile is null || profile.PublishedAt is null)
            return self ? Redirect("/akademisyen/baslangic") : NotFound();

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
            IsSelf = self,
            Listings = listings,
            CompletedProjects = completed,
            Works = string.IsNullOrWhiteSpace(profile.OrcidId) ? [] : await orcid.WorksAsync(profile.OrcidId, HttpContext.RequestAborted),
            ProjectTitles = await db.Projects.AsNoTracking()
                .Where(p => p.Status == ProjectStatus.Completed && p.Application.Listing.MentorId == id
                    && p.Application.Student.StudentProfile != null && p.Application.Student.StudentProfile.ShowCompletedProjects)
                .OrderByDescending(p => p.CompletedAt)
                .Select(p => p.Application.Listing.Title).Take(10).ToListAsync(),
            Rating = scores.Count >= 3 ? new RatingVm { Average = scores.Average(), Count = scores.Count } : null,
        });
    }
}
