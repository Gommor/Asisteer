using Asisteer.Data;
using Asisteer.Services;
using Microsoft.AspNetCore.DataProtection;

namespace Asisteer.Tests;

/// <summary>Hesap güvenliği kuralları, CV şifreleme ve eşleşme açıklaması.</summary>
public class AccountAndMatchTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);

    // ---------------------------------------------------------------- giriş kilidi

    [Fact]
    public void Lockout_FourFailures_DoNotLock()
    {
        var failed = 0;
        DateTimeOffset? until = null;
        for (var i = 0; i < 4; i++) (failed, until) = LoginLockout.AfterFailure(failed, Now);
        Assert.Equal(4, failed);
        Assert.Null(until);
    }

    [Fact]
    public void Lockout_FifthFailure_LocksFor15MinutesAndResetsCounter()
    {
        var (failed, until) = LoginLockout.AfterFailure(4, Now);
        Assert.Equal(0, failed);
        Assert.Equal(Now + TimeSpan.FromMinutes(15), until);
        Assert.True(LoginLockout.IsLocked(until, Now.AddMinutes(14)));
        Assert.False(LoginLockout.IsLocked(until, Now.AddMinutes(15)));
        Assert.False(LoginLockout.IsLocked(null, Now));
    }

    // ---------------------------------------------------------------- Google ile bağlama

    [Fact]
    public void GoogleLink_OnlyConfirmedEmail_Links()
    {
        Assert.True(GoogleLink.CanLinkByEmail(Now));
        Assert.False(GoogleLink.CanLinkByEmail(null));
    }

    // ---------------------------------------------------------------- şifre kuralı

    [Theory]
    [InlineData("kisa", false)]
    [InlineData("yeterince-uzun", true)]
    public void NewPassword_Length(string password, bool ok) =>
        Assert.Equal(ok, AuthService.NewPasswordError("baska", password) is null);

    [Fact]
    public void NewPassword_SameAsUsername_Rejected()
    {
        Assert.NotNull(AuthService.NewPasswordError("ayse_kaya", "AYSE_KAYA"));
        Assert.Null(AuthService.NewPasswordError("ayse_kaya", "baska-bir-sifre"));
        Assert.NotNull(AuthService.NewPasswordError("ayse_kaya", new string('a', 73)));
    }

    // ---------------------------------------------------------------- e-posta ayarı

    [Fact]
    public void Email_DevLog_CountsAsConfiguredWithoutKey()
    {
        Assert.False(new EmailOptions().IsConfigured);
        Assert.True(new EmailOptions { DevLog = true }.IsConfigured);
        Assert.False(new EmailOptions { DevLog = true }.HasKey);
        Assert.True(new EmailOptions { SendGridApiKey = "SG.sahte" }.IsConfigured);
    }

    // ---------------------------------------------------------------- CV şifreleme

    private static CvProtector Protector() => new(new EphemeralDataProtectionProvider());

    [Fact]
    public void Cv_ProtectedBytes_AreNotPlainPdf_AndRoundTrip()
    {
        var cvs = Protector();
        var pdf = "%PDF-1.4 deneme icerik"u8.ToArray();
        var stored = cvs.Protect(pdf);
        Assert.False(CvProtector.IsPlainPdf(stored));
        Assert.DoesNotContain("deneme"u8.ToArray(), Chunks(stored, 6));
        Assert.Equal(pdf, cvs.Unprotect(stored));
    }

    [Fact]
    public void Cv_LegacyPlainPdf_IsReturnedAsIs()
    {
        var pdf = "%PDF-1.7 eski kayit"u8.ToArray();
        Assert.True(CvProtector.IsPlainPdf(pdf));
        Assert.Equal(pdf, Protector().Unprotect(pdf));
    }

    [Fact]
    public void Cv_ForeignOrBrokenBytes_ReturnNull()
    {
        var other = new CvProtector(new EphemeralDataProtectionProvider());
        var stored = other.Protect("%PDF-1.4 x"u8.ToArray());
        Assert.Null(Protector().Unprotect(stored));
        Assert.Null(Protector().Unprotect([1, 2, 3]));
        Assert.Null(Protector().Unprotect(null));
    }

    private static IEnumerable<byte[]> Chunks(byte[] bytes, int size)
    {
        for (var i = 0; i + size <= bytes.Length; i++) yield return bytes[i..(i + size)];
    }

    [Fact]
    public void ApplicationEmails_HaveUnsubscribeNote()
    {
        Assert.Contains("Bildirimler ve hesap sayfasından kapatabilirsin", ApplicationService.NotificationFooter);
    }
}
