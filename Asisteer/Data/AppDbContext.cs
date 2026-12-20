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
    public DbSet<MatchEvent> MatchEvents => Set<MatchEvent>();
    public DbSet<ListingSummary> ListingSummaries => Set<ListingSummary>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<CheckIn> CheckIns => Set<CheckIn>();
    public DbSet<Evaluation> Evaluations => Set<Evaluation>();
    public DbSet<ReferenceLetter> ReferenceLetters => Set<ReferenceLetter>();
    public DbSet<EmailVerification> EmailVerifications => Set<EmailVerification>();
    public DbSet<DataProtectionKeyRow> DataProtectionKeys => Set<DataProtectionKeyRow>();
    public DbSet<SavedListing> SavedListings => Set<SavedListing>();
    public DbSet<SavedSearch> SavedSearches => Set<SavedSearch>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<ListingEnquiry> ListingEnquiries => Set<ListingEnquiry>();
    public DbSet<Invitation> Invitations => Set<Invitation>();
    public DbSet<Milestone> Milestones => Set<Milestone>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<OutboxEmail> OutboxEmails => Set<OutboxEmail>();
    public DbSet<LlmCall> LlmCalls => Set<LlmCall>();
    public DbSet<VerificationRequest> VerificationRequests => Set<VerificationRequest>();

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
            e.Ignore(x => x.Education);
            e.Ignore(x => x.Experience);
            e.Property(x => x.EducationJson).HasColumnType("jsonb").HasDefaultValueSql("'[]'::jsonb");
            e.Property(x => x.ExperienceJson).HasColumnType("jsonb").HasDefaultValueSql("'[]'::jsonb");
            e.Ignore(x => x.Projects);
            e.Ignore(x => x.Certifications);
            e.Ignore(x => x.Languages);
            e.Property(x => x.ProjectsJson).HasColumnType("jsonb").HasDefaultValueSql("'[]'::jsonb");
            e.Property(x => x.CertificationsJson).HasColumnType("jsonb").HasDefaultValueSql("'[]'::jsonb");
            e.Property(x => x.LanguagesJson).HasColumnType("jsonb").HasDefaultValueSql("'[]'::jsonb");
        });

        b.Entity<MentorProfile>(e =>
        {
            e.HasKey(x => x.UserId);
            e.Property(x => x.Title).HasMaxLength(80);
            e.Property(x => x.Institution).HasMaxLength(160);
            e.Property(x => x.Department).HasMaxLength(120);
            e.Property(x => x.Links).HasMaxLength(1000);
            e.Ignore(x => x.Education);
            e.Ignore(x => x.Experience);
            e.Property(x => x.EducationJson).HasColumnType("jsonb").HasDefaultValueSql("'[]'::jsonb");
            e.Property(x => x.ExperienceJson).HasColumnType("jsonb").HasDefaultValueSql("'[]'::jsonb");
        });

        b.Entity<Listing>(e =>
        {
            e.Property(x => x.AllowEnquiries).HasDefaultValue(true);
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasIndex(x => x.Status);
            e.Ignore(x => x.Questions);
            e.Ignore(x => x.IsOpenForApplications);
            e.HasOne(x => x.Mentor).WithMany().HasForeignKey(x => x.MentorId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.QuestionsJson).HasColumnType("jsonb");
            e.Ignore(x => x.Requirements);
            e.Ignore(x => x.Locations);
            e.Ignore(x => x.LocationLabel);
            e.Property(x => x.RequirementsJson).HasColumnType("jsonb").HasDefaultValueSql("'[]'::jsonb");
            e.Property(x => x.LocationsJson).HasColumnType("jsonb").HasDefaultValueSql("'[]'::jsonb");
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
            e.Ignore(x => x.Report);
            e.Property(x => x.ReportJson).HasColumnType("jsonb").HasDefaultValueSql("'{}'::jsonb");
            e.Property(x => x.EngineVersion).HasMaxLength(20).HasDefaultValue("");
            e.Property(x => x.Band).HasDefaultValue(Services.FitScale.None);
        });

        b.Entity<MatchEvent>(e =>
        {
            e.HasIndex(x => new { x.StudentId, x.At });
            e.HasIndex(x => new { x.ListingId, x.Kind });
            e.Property(x => x.EngineVersion).HasMaxLength(20);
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

        b.Entity<SavedListing>(e =>
        {
            e.HasKey(x => new { x.StudentId, x.ListingId });
            e.HasOne<User>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Listing).WithMany().HasForeignKey(x => x.ListingId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<SavedSearch>(e =>
        {
            e.HasIndex(x => x.StudentId);
            e.Property(x => x.Query).HasMaxLength(100);
            e.Property(x => x.City).HasMaxLength(60);
            e.Property(x => x.Level).HasMaxLength(40);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Notification>(e =>
        {
            e.HasIndex(x => new { x.UserId, x.ReadAt });
            e.Property(x => x.Text).HasMaxLength(300);
            e.Property(x => x.Link).HasMaxLength(300);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Message>(e =>
        {
            e.HasIndex(x => new { x.ApplicationId, x.CreatedAt });
            e.Property(x => x.Text).HasMaxLength(2000);
            e.HasOne(x => x.Application).WithMany().HasForeignKey(x => x.ApplicationId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ListingEnquiry>(e =>
        {
            e.HasIndex(x => x.ListingId);
            e.Property(x => x.Question).HasMaxLength(600);
            e.Property(x => x.Answer).HasMaxLength(1500);
            e.HasOne(x => x.Listing).WithMany().HasForeignKey(x => x.ListingId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.AskerId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Invitation>(e =>
        {
            e.HasIndex(x => new { x.StudentId, x.ListingId }).IsUnique();
            e.Property(x => x.Note).HasMaxLength(500);
            e.HasOne(x => x.Listing).WithMany().HasForeignKey(x => x.ListingId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Milestone>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(200);
            e.HasOne(x => x.Project).WithMany(x => x.Milestones).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<VerificationRequest>(e =>
        {
            e.HasIndex(x => new { x.Status, x.CreatedAt });
            e.HasIndex(x => x.UserId);
            e.Property(x => x.Note).HasMaxLength(1000);
            e.Property(x => x.Link).HasMaxLength(300);
            e.Property(x => x.FileName).HasMaxLength(200);
            e.Property(x => x.FileType).HasMaxLength(60);
            e.Property(x => x.ReviewNote).HasMaxLength(300);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Report>(e =>
        {
            e.HasIndex(x => x.ResolvedAt);
            e.Property(x => x.Reason).HasMaxLength(1000);
            e.Property(x => x.Resolution).HasMaxLength(300);
        });

        b.Entity<OutboxEmail>(e =>
        {
            e.HasIndex(x => new { x.SentAt, x.NextAttemptAt });
            e.Property(x => x.To).HasMaxLength(254);
            e.Property(x => x.Subject).HasMaxLength(300);
            e.Property(x => x.LastError).HasMaxLength(500);
        });

        b.Entity<LlmCall>(e => e.HasIndex(x => new { x.UserId, x.At }));
    }
}
