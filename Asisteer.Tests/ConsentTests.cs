using Asisteer.Data;
using Asisteer.Services;

namespace Asisteer.Tests;

public class ConsentTests
{
    // ---------------------------------------------------------------- açık rıza kararı

    [Fact]
    public void Stored_consent_allows_without_storing_again()
    {
        var d = LlmConsent.Decide(stored: true, formValue: null);
        Assert.True(d.Allowed);
        Assert.False(d.ShouldStore);
    }

    [Fact]
    public void Checked_box_gives_new_consent_that_must_be_stored()
    {
        var d = LlmConsent.Decide(stored: false, formValue: "evet");
        Assert.True(d.Allowed);
        Assert.True(d.ShouldStore);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("on")]
    [InlineData("true")]
    [InlineData("EVET")]
    public void Without_stored_consent_anything_but_the_exact_form_value_is_denied(string? formValue)
    {
        var d = LlmConsent.Decide(stored: false, formValue: formValue);
        Assert.False(d.Allowed);
        Assert.False(d.ShouldStore);
    }
}
