using Microsoft.EntityFrameworkCore;

namespace Asisteer.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<StudentCv> StudentCvs => Set<StudentCv>();
    public DbSet<MentorProfile> MentorProfiles => Set<MentorProfile>();
    public DbSet<Listing> Listings => Set<Listing>();
    public DbSet<Application> Applications => Set<Application>();
    public DbSet<MatchResult> MatchResults => Set<MatchResult>();
    public DbSet<ListingSummary> ListingSummaries => Set<ListingSummary>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<CheckIn> CheckIns => Set<CheckIn>();
    public DbSet<Evaluation> Evaluations => Set<Evaluation>();
    public DbSet<ReferenceLetter> ReferenceLetters => Set<ReferenceLetter>();
    public DbSet<EmailVerification> EmailVerifications => Set<EmailVerification>();
    public DbSet<DataProtectionKeyRow> DataProtectionKeys => Set<DataProtectionKeyRow>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.Email).HasMaxLength(254);
            e.Property(x => x.Username).HasMaxLength(24);
            e.HasIndex(x => x.Username).IsUnique();
            e.Property(x => x.PasswordHash).HasMaxLength(500);
            e.Property(x => x.GoogleSubject).HasMaxLength(128);
            e.HasIndex(x => x.GoogleSubject).IsUnique().HasFilter("\"GoogleSubject\" IS NOT NULL");
            e.Property(x => x.VerifiedEmail).HasMaxLength(254);
            e.HasIndex(x => x.VerifiedEmail).IsUnique().HasFilter("\"VerifiedEmail\" IS NOT NULL");
            e.Property(x => x.SecurityStamp).HasMaxLength(64);
            e.HasOne(x => x.StudentProfile).WithOne(x => x.User).HasForeignKey<StudentProfile>(x => x.UserId);
            e.HasOne(x => x.MentorProfile).WithOne(x => x.User).HasForeignKey<MentorProfile>(x => x.UserId);
        });

        b.Entity<Department>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Name).HasMaxLength(120);
            e.HasData(Catalog.Departments);
        });

        b.Entity<EmailVerification>(e =>
        {
            e.Property(x => x.Email).HasMaxLength(254);
            e.Property(x => x.TokenHash).HasMaxLength(64);
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasIndex(x => x.UserId);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<DataProtectionKeyRow>(e =>
        {
            e.ToTable("DataProtectionKeys");
            e.Property(x => x.FriendlyName).HasMaxLength(200);
        });

        b.Entity<StudentCv>(e =>
        {
            e.HasKey(x => x.UserId);
            e.Property(x => x.FileName).HasMaxLength(120);
            e.HasOne(x => x.User).WithOne().HasForeignKey<StudentCv>(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<StudentProfile>(e =>
        {
            e.HasKey(x => x.UserId);
            e.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.SetNull);
            e.Ignore(x => x.LevelKey);
            e.Property(x => x.ContactEmail).HasMaxLength(254);
            e.Property(x => x.GithubUrl).HasMaxLength(300);
            e.Property(x => x.OtherLinks).HasMaxLength(1000);
        });

        b.Entity<MentorProfile>(e =>
        {
            e.HasKey(x => x.UserId);
            e.Property(x => x.Title).HasMaxLength(80);
            e.Property(x => x.Institution).HasMaxLength(160);
            e.Property(x => x.Department).HasMaxLength(120);
            e.Property(x => x.Links).HasMaxLength(1000);
        });

        b.Entity<Listing>(e =>
        {
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasIndex(x => x.Status);
            e.Ignore(x => x.Questions);
            e.Ignore(x => x.IsOpenForApplications);
            e.HasOne(x => x.Mentor).WithMany().HasForeignKey(x => x.MentorId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.QuestionsJson).HasColumnType("jsonb");
        });

        b.Entity<Application>(e =>
        {
            e.HasIndex(x => new { x.ListingId, x.StudentId }).IsUnique();
            e.Ignore(x => x.Answers);
            e.HasOne(x => x.Listing).WithMany(x => x.Applications).HasForeignKey(x => x.ListingId);
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.AnswersJson).HasColumnType("jsonb");
        });

        b.Entity<MatchResult>(e =>
        {
            e.HasKey(x => new { x.StudentId, x.ListingId });
            e.HasOne(x => x.Listing).WithMany().HasForeignKey(x => x.ListingId);
        });

        b.Entity<ListingSummary>(e =>
        {
            e.HasKey(x => new { x.StudentId, x.ListingId });
            e.Property(x => x.Text).HasMaxLength(2000);
            e.Property(x => x.MentorText).HasMaxLength(2000);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Listing>().WithMany().HasForeignKey(x => x.ListingId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Project>(e =>
        {
            e.HasOne(x => x.Application).WithOne(x => x.Project).HasForeignKey<Project>(x => x.ApplicationId);
            e.HasIndex(x => x.ApplicationId).IsUnique();
        });

        b.Entity<CheckIn>(e => e.HasOne(x => x.Project).WithMany(x => x.CheckIns).HasForeignKey(x => x.ProjectId));

        b.Entity<Evaluation>(e =>
        {
            e.Ignore(x => x.Average);
            e.HasIndex(x => new { x.ProjectId, x.FromUserId }).IsUnique();
            e.HasOne(x => x.Project).WithMany(x => x.Evaluations).HasForeignKey(x => x.ProjectId);
        });

        b.Entity<ReferenceLetter>(e =>
        {
            e.HasIndex(x => x.ProjectId).IsUnique();
            e.HasOne(x => x.Project).WithOne(x => x.ReferenceLetter).HasForeignKey<ReferenceLetter>(x => x.ProjectId);
        });
    }
}
