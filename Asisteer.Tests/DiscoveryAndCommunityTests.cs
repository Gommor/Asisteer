using Asisteer.Data;
using Asisteer.Services;

namespace Asisteer.Tests;

/// <summary>Son başvuru, kayıtlı arama, soru-cevap, mesaj, şikâyet, profil gücü ve kalıcı istek sınırı kuralları.</summary>
public class DiscoveryAndCommunityTests
{
    private static readonly DateOnly Today = new(2026, 12, 12);

    [Fact]
    public void Deadline_LastDayIsStillOpen_NextDayIsPast()
    {
        Assert.False(Deadline.IsPast(Today, Today));
        Assert.True(Deadline.IsPast(Today.AddDays(-1), Today));
        Assert.False(Deadline.IsPast(null, Today));
    }

    [Theory]
    [InlineData(0, "Bugün son gün")]
    [InlineData(1, "Yarın son gün")]
    [InlineData(5, "5 gün kaldı")]
    [InlineData(14, "14 gün kaldı")]
    [InlineData(15, null)]
    [InlineData(-1, null)]
    public void Deadline_Badge(int days, string? expected) =>
        Assert.Equal(expected, Deadline.Badge(Today.AddDays(days), Today));

    [Fact]
    public void Deadline_NewWithinSevenDays()
    {
        var now = DateTimeOffset.UtcNow;
        Assert.True(Deadline.IsNew(now.AddDays(-6), now));
        Assert.False(Deadline.IsNew(now.AddDays(-8), now));
        Assert.False(Deadline.IsNew(null, now));
    }

    [Fact]
    public void ListingDates_Rules()
    {
        Assert.Null(ListingService.DateProblem(null, null, Today, true));
        Assert.NotNull(ListingService.DateProblem(Today.AddDays(-1), null, Today, true));
        Assert.Null(ListingService.DateProblem(Today.AddDays(-1), null, Today, false));
        Assert.NotNull(ListingService.DateProblem(Today.AddYears(2), null, Today, true));
        Assert.NotNull(ListingService.DateProblem(Today.AddDays(10), Today.AddDays(5), Today, true));
        Assert.Null(ListingService.DateProblem(Today.AddDays(10), Today.AddDays(30), Today, true));
    }

    [Fact]
    public void InterestTip_OnlyWithEnoughViewsAndLowRate()
    {
        Assert.Null(ListingService.InterestTip(20, 0, 8));
        Assert.Null(ListingService.InterestTip(100, 5, 8));
        Assert.Contains("3-5 beceriye", ListingService.InterestTip(100, 1, 8));
        Assert.Contains("Açıklamada", ListingService.InterestTip(100, 1, 3));
    }

    [Fact]
    public void OpenApplications_LimitIsFive()
    {
        Assert.False(ApplicationService.OpenLimitReached(4));
        Assert.True(ApplicationService.OpenLimitReached(5));
    }

    [Fact]
    public void Search_TermsAreTrimmedDedupedAndCapped()
    {
        Assert.Empty(ListingSearch.Terms("  "));
        Assert.Equal(["python", "veri"], ListingSearch.Terms("python  veri PYTHON a"));
        Assert.Equal(ListingSearch.MaxTerms, ListingSearch.Terms("a1 b2 c3 d4 e5 f6 g7").Count);
        Assert.Equal("%50\\%\\_x%", ListingSearch.LikePattern("50%_x"));
    }

    [Fact]
    public void SavedSearch_Describe()
    {
        Assert.Equal("Tüm ilanlar", ListingSearch.Describe(new SavedSearch()));
        var d = ListingSearch.Describe(new SavedSearch { Query = "python", City = "İzmir", Mode = WorkMode.Remote });
        Assert.Contains("“python”", d);
        Assert.Contains("İzmir", d);
    }

    [Fact]
    public void Enquiry_Rules()
    {
        Assert.NotNull(EnquiryRules.QuestionError("kısa", 0, ListingStatus.Published));
        Assert.NotNull(EnquiryRules.QuestionError("Yeterince uzun bir soru mu bu?", EnquiryRules.MaxPerListing, ListingStatus.Published));
        Assert.NotNull(EnquiryRules.QuestionError("Yeterince uzun bir soru mu bu?", 0, ListingStatus.Closed));
        Assert.Null(EnquiryRules.QuestionError("Yeterince uzun bir soru mu bu?", 0, ListingStatus.Full));
        Assert.NotNull(EnquiryRules.AnswerError(""));
        Assert.Null(EnquiryRules.AnswerError("Evet."));
    }

    [Fact]
    public void Message_Rules()
    {
        Assert.False(MessageRules.CanWrite(ApplicationStatus.Withdrawn));
        Assert.True(MessageRules.CanWrite(ApplicationStatus.Rejected));
        Assert.NotNull(MessageRules.TextError("   "));
        Assert.NotNull(MessageRules.TextError(new string('a', MessageRules.MaxLength + 1)));
        Assert.Null(MessageRules.TextError("Merhaba"));
    }

    [Fact]
    public void Report_Rules()
    {
        Assert.NotNull(ReportRules.ReasonError("kötü"));
        Assert.Null(ReportRules.ReasonError("Bu ilan sahte görünüyor, kurum yok."));
    }

    [Theory]
    [InlineData("/ilan/x", "/ilan/x")]
    [InlineData("//kotu.com", "/")]
    [InlineData("https://kotu.com", "/")]
    [InlineData("/a\\b", "/")]
    public void Notification_LinkIsAlwaysLocal(string link, string expected) =>
        Assert.Equal(expected, NotificationService.SafeLink(link));

    [Fact]
    public void Outbox_BackoffGrows()
    {
        Assert.Equal(TimeSpan.FromMinutes(1), EmailQueue.Backoff(1));
        Assert.Equal(TimeSpan.FromMinutes(16), EmailQueue.Backoff(4));
    }

    [Fact]
    public void Csp_BlocksFramingAndInlineScriptsWithoutNonce()
    {
        var p = Csp.Policy("abc");
        Assert.Contains("frame-ancestors 'none'", p);
        Assert.Contains("script-src 'self' 'nonce-abc'", p);
        Assert.DoesNotContain("unsafe-eval", p);
        Assert.DoesNotContain("script-src 'self' 'unsafe-inline'", p);
    }

    [Fact]
    public void ProfileStrength_NextStepAndPercent()
    {
        var p = new StudentProfile { FullName = "Ayşe Kaya", University = "Ege", DepartmentCustom = "Bilgisayar", City = "İzmir", Skills = ["Python"], Goal = "kısa" };
        var r = ProfileStrength.ForStudent(p, hasCv: false, accountEmailConfirmed: false, institutionalVerified: false);
        Assert.Equal(14, r.Percent);
        Assert.Equal("En az 3 beceri ekle", r.Next!.Text);
        p.Skills = ["Python", "SQL", "R"];
        p.Goal = new string('x', 120);
        p.GithubUrl = "https://github.com/ayse";
        var full = ProfileStrength.ForStudent(p, true, true, true);
        Assert.Equal(100, full.Percent);
        Assert.Null(full.Next);
    }

    private sealed class MemoryStore : ILlmCallStore
    {
        public readonly List<(Guid, DateTimeOffset)> Calls = [];
        public IReadOnlyList<DateTimeOffset> Recent(Guid userId, DateTimeOffset since) =>
            Calls.Where(c => c.Item1 == userId && c.Item2 >= since).Select(c => c.Item2).ToList();
        public void Add(Guid userId, DateTimeOffset at) => Calls.Add((userId, at));
    }

    [Fact]
    public void Throttle_WithStore_SurvivesNewInstance()
    {
        var store = new MemoryStore();
        var user = Guid.NewGuid();
        var first = new LlmThrottle(2, TimeSpan.FromMinutes(10), TimeProvider.System, store);
        Assert.True(first.TryAcquire(user, out _));
        Assert.True(first.TryAcquire(user, out _));
        // Uygulama yeniden başladı: yeni sınırlayıcı aynı depodan okur.
        var restarted = new LlmThrottle(2, TimeSpan.FromMinutes(10), TimeProvider.System, store);
        Assert.False(restarted.TryAcquire(user, out var wait));
        Assert.True(wait > TimeSpan.Zero);
        Assert.True(restarted.TryAcquire(Guid.NewGuid(), out _));
    }
}

public class OrcidTests
{
    [Theory]
    [InlineData("0000-0002-1825-0097", true)]
    [InlineData("0000-0001-5109-3700", true)]
    [InlineData("0000-0002-1694-233X", true)]
    [InlineData("0000-0002-1825-0098", false)]
    [InlineData("0000-0002-1825-009", false)]
    [InlineData("https://orcid.org/0000-0002-1825-0097", false)]
    [InlineData(null, false)]
    public void OrcidId_ChecksumAndFormat(string? id, bool ok) => Assert.Equal(ok, Asisteer.Services.OrcidService.IsValidId(id));

    [Fact]
    public void OrcidWorks_ParsedNewestFirst_HttpsOnly()
    {
        var json = """
        {"group":[
          {"work-summary":[{"title":{"title":{"value":"Eski makale"}},"publication-date":{"year":{"value":"2019"}},"url":{"value":"http://kotu"}}]},
          {"work-summary":[{"title":{"title":{"value":"Yeni makale"}},"publication-date":{"year":{"value":"2024"}},"url":{"value":"https://doi.org/10.1/x"}}]},
          {"work-summary":[{"title":null}]}
        ]}
        """;
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var works = Asisteer.Services.OrcidService.ParseWorks(doc.RootElement);
        Assert.Equal(2, works.Count);
        Assert.Equal("Yeni makale", works[0].Title);
        Assert.Equal("https://doi.org/10.1/x", works[0].Url);
        Assert.Null(works[1].Url);
    }
}

public class InstitutionalCanonicalTests
{
    [Theory]
    [InlineData("ali+2@uni.edu.tr", "ali@uni.edu.tr")]
    [InlineData("ali@uni.edu.tr", "ali@uni.edu.tr")]
    [InlineData("+x@uni.edu.tr", "+x@uni.edu.tr")]
    public void PlusTag_IsDropped_SoOneMailboxVerifiesOneProfile(string input, string expected) =>
        Assert.Equal(expected, Asisteer.Services.InstitutionalEmail.Canonical(input));

    [Fact]
    public void TryAccept_ReturnsCanonical()
    {
        Assert.True(Asisteer.Services.InstitutionalEmail.TryAccept("Ali+Proje@Ogr.Ege.Edu.Tr", out var email, out _));
        Assert.Equal("ali@ogr.ege.edu.tr", email);
    }
}

public class DocumentVerificationRulesTests
{
    [Fact]
    public void Request_NeedsNoteAndFileOrLink()
    {
        Assert.NotNull(Asisteer.Services.DocumentVerificationRules.RequestError("kısa", null, true, false, 0, false));
        Assert.NotNull(Asisteer.Services.DocumentVerificationRules.RequestError("Ege Üniversitesi 2024 mezunuyum", null, false, false, 0, false));
        Assert.Null(Asisteer.Services.DocumentVerificationRules.RequestError("Ege Üniversitesi 2024 mezunuyum", null, true, false, 0, false));
        Assert.Null(Asisteer.Services.DocumentVerificationRules.RequestError("TÜBİTAK BİLGEM araştırmacısıyım", "https://bilgem.tubitak.gov.tr/kisi/ali", false, false, 0, false));
    }

    [Fact]
    public void Request_BlocksPendingLimitAndVerified()
    {
        const string note = "Ege Üniversitesi 2024 mezunuyum";
        Assert.NotNull(Asisteer.Services.DocumentVerificationRules.RequestError(note, null, true, true, 0, false));
        Assert.NotNull(Asisteer.Services.DocumentVerificationRules.RequestError(note, null, true, false, Asisteer.Services.DocumentVerificationRules.MaxPerMonth, false));
        Assert.NotNull(Asisteer.Services.DocumentVerificationRules.RequestError(note, null, true, false, 0, true));
    }

    [Theory]
    [InlineData("http://kurum.gov.tr/ali", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("https://localhost/x", false)]
    [InlineData("https://kurum.gov.tr/ali", true)]
    public void Link_MustBeHttpsDomain(string link, bool ok) =>
        Assert.Equal(ok, Asisteer.Services.DocumentVerificationRules.IsValidLink(link));

    [Fact]
    public void File_OnlyPdfPngJpg()
    {
        Assert.True(Asisteer.Services.DocumentVerificationRules.IsAllowedFile("%PDF-1.7"u8, out var t1));
        Assert.Equal("application/pdf", t1);
        Assert.True(Asisteer.Services.DocumentVerificationRules.IsAllowedFile(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, out _));
        Assert.False(Asisteer.Services.DocumentVerificationRules.IsAllowedFile("<html>"u8, out _));
        Assert.False(Asisteer.Services.DocumentVerificationRules.IsAllowedFile("PK\u0003\u0004"u8, out _));
    }

    [Fact]
    public void Badge_SaysHowVerified()
    {
        Assert.Equal("Akademisyen maili onaylanmış", Asisteer.Services.DocumentVerificationRules.BadgeTip(Asisteer.Data.UserRole.Mentor, true, null));
        Assert.Equal("Mezun belgesiyle doğrulandı", Asisteer.Services.DocumentVerificationRules.BadgeTip(Asisteer.Data.UserRole.Student, false, Asisteer.Data.VerificationDocKind.Graduate));
        Assert.Equal("Kurum belgesiyle doğrulandı", Asisteer.Services.DocumentVerificationRules.BadgeTip(Asisteer.Data.UserRole.Mentor, false, Asisteer.Data.VerificationDocKind.Institution));
    }

    [Fact]
    public void User_IsVerified_ByEmailOrDocument()
    {
        Assert.False(new Asisteer.Data.User().IsVerified);
        Assert.True(new Asisteer.Data.User { VerifiedEmail = "a@uni.edu.tr", EmailVerifiedAt = DateTimeOffset.UtcNow }.IsVerified);
        Assert.True(new Asisteer.Data.User { DocumentVerifiedAt = DateTimeOffset.UtcNow }.IsVerified);
    }
}

public class DbConnectionStringTests
{
    [Fact]
    public void KeyValue_KeepsValues_AndDisablesGss()
    {
        var b = new Npgsql.NpgsqlConnectionStringBuilder(Asisteer.Data.DbConnectionString.Normalize("Host=localhost;Database=x"));
        Assert.Equal("localhost", b.Host);
        Assert.Equal("x", b.Database);
        Assert.Equal(Npgsql.GssEncryptionMode.Disable, b.GssEncryptionMode);
    }

    [Fact]
    public void Url_IsConverted_WithSsl()
    {
        var b = new Npgsql.NpgsqlConnectionStringBuilder(Asisteer.Data.DbConnectionString.Normalize(
            "postgresql://kullanici:p%40rola@ep-ornek-123.eu-central-1.aws.neon.tech/asisteer?sslmode=require&channel_binding=require"));
        Assert.Equal("ep-ornek-123.eu-central-1.aws.neon.tech", b.Host);
        Assert.Equal(5432, b.Port);
        Assert.Equal("asisteer", b.Database);
        Assert.Equal("kullanici", b.Username);
        Assert.Equal("p@rola", b.Password);
        Assert.Equal(Npgsql.SslMode.Require, b.SslMode);
        Assert.Equal(Npgsql.GssEncryptionMode.Disable, b.GssEncryptionMode);
    }

    [Fact]
    public void Empty_IsNull() => Assert.Null(Asisteer.Data.DbConnectionString.Normalize("  "));
}
