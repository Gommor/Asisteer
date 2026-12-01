using Asisteer.Data;
using Asisteer.Services;

namespace Asisteer.Tests;

public class EmailVerificationTests
{
    [Theory]
    [InlineData("ada@itu.edu.tr")]
    [InlineData("Ada@CS.ITU.EDU.TR")]
    [InlineData("ogrenci@metu.edu.tr")]
    [InlineData("a@sabanciuniv.edu")]
    [InlineData("a@cam.ac.uk")]
    [InlineData("a@csb.gov.tr")]
    [InlineData("a@ibb.bel.tr")]
    [InlineData("a@egm.pol.tr")]
    [InlineData("a@tsk.mil.tr")]
    [InlineData("a@okul.k12.tr")]
    [InlineData("a@agency.gov")]
    [InlineData("a@uni.edu.au")]
    public void Accepts_institutional_addresses(string raw)
    {
        Assert.True(InstitutionalEmail.TryAccept(raw, out var email, out var error), error);
        Assert.Null(error);
        Assert.DoesNotContain(" ", email);
        Assert.Equal(email, email.ToLowerInvariant());
    }

    [Theory]
    [InlineData("ada@gmail.com")]
    [InlineData("ada@googlemail.com")]
    [InlineData("ada@hotmail.com")]
    [InlineData("ada@outlook.com")]
    [InlineData("ada@yahoo.com")]
    [InlineData("ada@icloud.com")]
    [InlineData("ada@proton.me")]
    [InlineData("ada@yandex.com")]
    [InlineData("ada@mynet.com")]
    [InlineData("ada@gmail.com.edu.tr")]
    [InlineData("ada@hotmail.com.gov.tr")]
    [InlineData("ada@notreal.com")]
    [InlineData("ada@uni-muenchen.de")]
    [InlineData("ada@university.edu.tr.attacker.com")]
    [InlineData("not-an-email")]
    [InlineData("Ada Kişi <ada@itu.edu.tr>")]
    [InlineData("")]
    [InlineData(null)]
    public void Rejects_personal_and_lookalike_addresses(string? raw)
    {
        Assert.False(InstitutionalEmail.TryAccept(raw, out _, out var error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void Personal_provider_rejection_explains_why()
    {
        InstitutionalEmail.TryAccept("ada@gmail.com", out _, out var error);
        Assert.Contains("kişisel", error);
    }

    [Theory]
    [InlineData(true, true, VerificationMark.Blue)]
    [InlineData(true, false, VerificationMark.Blue)]
    [InlineData(false, true, VerificationMark.Gray)]
    [InlineData(false, false, VerificationMark.Hidden)]
    public void Badge_is_blue_for_everyone_and_gray_only_for_the_owner(bool verified, bool isSelf, VerificationMark expected)
        => Assert.Equal(expected, EmailVerificationRules.Mark(verified, isSelf));

    [Fact]
    public void Verified_hover_text_names_the_role_and_not_the_address()
    {
        Assert.Equal("Öğrenci maili onaylanmış", EmailVerificationRules.VerifiedTip(UserRole.Student));
        Assert.Equal("Akademisyen maili onaylanmış", EmailVerificationRules.VerifiedTip(UserRole.Mentor));
        Assert.DoesNotContain("@", EmailVerificationRules.VerifiedTip(UserRole.Student));
        Assert.DoesNotContain("@", EmailVerificationRules.GrayTip);
    }

    [Fact]
    public void Send_limit_blocks_a_burst_and_a_full_day()
    {
        var now = DateTimeOffset.Parse("2026-12-01T12:00:00Z");
        Assert.Null(EmailVerificationRules.SendBlockReason(now, []));

        var burst = EmailVerificationRules.SendBlockReason(now, [now.AddSeconds(-20)]);
        Assert.Contains("Bir dakika", burst);

        var day = Enumerable.Range(1, EmailVerificationRules.MaxPerDay)
            .Select(i => now.AddHours(-i))
            .ToArray();
        Assert.Contains("Yarın", EmailVerificationRules.SendBlockReason(now, day));

        var four = Enumerable.Range(2, 4).Select(i => now.AddHours(-i)).ToArray();
        Assert.Null(EmailVerificationRules.SendBlockReason(now, four));
    }

    [Fact]
    public void Confirm_decision_prefers_used_over_expired_and_rejects_a_mismatch()
    {
        var now = DateTimeOffset.Parse("2026-12-01T12:00:00Z");
        Assert.Equal(ConfirmOutcome.Ok, EmailVerificationRules.Decide(true, now.AddHours(1), null, now));
        Assert.Equal(ConfirmOutcome.Expired, EmailVerificationRules.Decide(true, now, null, now));
        Assert.Equal(ConfirmOutcome.Used, EmailVerificationRules.Decide(true, now.AddHours(-1), now.AddMinutes(-5), now));
        Assert.Equal(ConfirmOutcome.Mismatch, EmailVerificationRules.Decide(false, now.AddHours(1), null, now));
    }

    [Fact]
    public void Token_is_url_safe_and_only_its_own_hash_matches()
    {
        var token = EmailVerificationTokens.Create();
        Assert.Equal(43, token.Length);
        Assert.DoesNotContain('+', token);
        Assert.DoesNotContain('/', token);
        Assert.DoesNotContain('=', token);
        Assert.True(EmailVerificationTokens.TryHash(token, out var hash));
        Assert.Equal(64, hash.Length);
        Assert.True(EmailVerificationTokens.TryHash(token, out var again));
        Assert.Equal(hash, again);

        var other = EmailVerificationTokens.Create();
        Assert.NotEqual(token, other);
        Assert.False(EmailVerificationTokens.TryHash(token + "x", out _));
        Assert.False(EmailVerificationTokens.TryHash("kısa", out _));
        Assert.False(EmailVerificationTokens.TryHash(null, out _));
    }
}
