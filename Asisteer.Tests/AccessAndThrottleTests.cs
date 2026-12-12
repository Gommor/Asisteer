using Asisteer.Services;
using Microsoft.AspNetCore.Http;

namespace Asisteer.Tests;

public class AccessAndThrottleTests
{
    private static readonly Guid Student = Guid.NewGuid();
    private static readonly Guid OwnerMentor = Guid.NewGuid();
    private static readonly Guid OtherMentor = Guid.NewGuid();
    private static readonly Guid OtherStudent = Guid.NewGuid();

    // ---------------------------------------------------------------- rol tabanlı erişim kuralı

    [Theory]
    [InlineData(Asisteer.Data.ApplicationStatus.Pending, true)]
    [InlineData(Asisteer.Data.ApplicationStatus.Waitlisted, true)]
    [InlineData(Asisteer.Data.ApplicationStatus.Accepted, true)]
    [InlineData(Asisteer.Data.ApplicationStatus.Rejected, false)]
    [InlineData(Asisteer.Data.ApplicationStatus.Withdrawn, false)]
    [InlineData(Asisteer.Data.ApplicationStatus.Closed, false)]
    public void Mentor_sees_cv_only_while_application_is_open_or_accepted(Asisteer.Data.ApplicationStatus status, bool open)
        => Assert.Equal(open, StudentDataAccess.IsCvOpen(status));

    [Fact]
    public void Student_can_view_own_data()
        => Assert.True(StudentDataAccess.Decide(Student, viewerIsMentor: false, Student, mentorHasApplication: false));

    [Fact]
    public void Mentor_with_an_application_from_that_student_can_view()
        => Assert.True(StudentDataAccess.Decide(OwnerMentor, viewerIsMentor: true, Student, mentorHasApplication: true));

    [Fact]
    public void Mentor_without_an_application_from_that_student_cannot_view()
        => Assert.False(StudentDataAccess.Decide(OtherMentor, viewerIsMentor: true, Student, mentorHasApplication: false));

    [Fact]
    public void Other_student_cannot_view_even_if_the_application_flag_were_true()
        => Assert.False(StudentDataAccess.Decide(OtherStudent, viewerIsMentor: false, Student, mentorHasApplication: true));

    [Fact]
    public void Anonymous_viewer_is_always_denied()
    {
        Assert.False(StudentDataAccess.Decide(Guid.Empty, viewerIsMentor: true, Student, mentorHasApplication: true));
        Assert.False(StudentDataAccess.Decide(Guid.Empty, viewerIsMentor: false, Guid.Empty, mentorHasApplication: false));
    }

    // ---------------------------------------------------------------- CV yanıt başlıkları

    [Fact]
    public void Cv_response_headers_forbid_caching_sniffing_and_framing()
    {
        var ctx = new DefaultHttpContext();
        StudentDataAccess.ApplyCvHeaders(ctx.Response.Headers);
        var h = ctx.Response.Headers;
        Assert.Equal("private, no-store", h["Cache-Control"]);
        Assert.Equal("nosniff", h["X-Content-Type-Options"]);
        Assert.Equal("DENY", h["X-Frame-Options"]);
        Assert.Contains("frame-ancestors 'none'", h["Content-Security-Policy"].ToString());
        Assert.Equal("no-referrer", h["Referrer-Policy"]);
        Assert.StartsWith("inline", h["Content-Disposition"].ToString());
    }

    // ---------------------------------------------------------------- kullanım sınırı

    private sealed class ManualTime : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan by) => _now += by;
    }

    [Fact]
    public void Allows_up_to_the_limit_then_blocks_with_a_wait_time()
    {
        var time = new ManualTime();
        var throttle = new LlmThrottle(3, TimeSpan.FromMinutes(10), time);
        var user = Guid.NewGuid();

        for (var i = 0; i < 3; i++)
        {
            Assert.True(throttle.TryAcquire(user, out _));
            time.Advance(TimeSpan.FromMinutes(1));
        }

        Assert.False(throttle.TryAcquire(user, out var wait));
        Assert.InRange(wait.TotalMinutes, 6.9, 7.1);   // ilk istek 3 dk önceydi, pencere 10 dk
        Assert.Contains("7 dakika", LlmThrottle.Message(wait));
    }

    [Fact]
    public void Window_slides_and_frees_a_slot()
    {
        var time = new ManualTime();
        var throttle = new LlmThrottle(2, TimeSpan.FromMinutes(10), time);
        var user = Guid.NewGuid();
        Assert.True(throttle.TryAcquire(user, out _));
        Assert.True(throttle.TryAcquire(user, out _));
        Assert.False(throttle.TryAcquire(user, out _));

        time.Advance(TimeSpan.FromMinutes(10));
        Assert.True(throttle.TryAcquire(user, out _));
    }

    [Fact]
    public void Limits_are_per_user()
    {
        var throttle = new LlmThrottle(1, TimeSpan.FromMinutes(10), new ManualTime());
        var a = Guid.NewGuid(); var b = Guid.NewGuid();
        Assert.True(throttle.TryAcquire(a, out _));
        Assert.False(throttle.TryAcquire(a, out _));
        Assert.True(throttle.TryAcquire(b, out _));
    }

    [Fact]
    public async Task Concurrent_calls_never_exceed_the_limit()
    {
        var throttle = new LlmThrottle(5, TimeSpan.FromMinutes(10), TimeProvider.System);
        var user = Guid.NewGuid();
        var results = await Task.WhenAll(Enumerable.Range(0, 50).Select(i => Task.Run(() => throttle.TryAcquire(user, out TimeSpan _))));
        Assert.Equal(5, results.Count(r => r));
    }

    [Fact]
    public void Default_throttle_has_a_sane_limit()
    {
        var throttle = new LlmThrottle();
        var user = Guid.NewGuid();
        var allowed = Enumerable.Range(0, 100).Count(i => throttle.TryAcquire(user, out TimeSpan _));
        Assert.Equal(LlmThrottle.DefaultLimit, allowed);
    }
}
