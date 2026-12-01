using Asisteer.Data;
using Asisteer.Services;

namespace Asisteer.Tests;

public class ConsentAndRankingTests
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

    // ---------------------------------------------------------------- sıralama: model yalnızca sıra verir

    private static (Listing Listing, MatchEvaluation Eval) Row(string title, double score)
        => (new Listing { Title = title }, new MatchEvaluation(true, true, score, ["kural cümlesi"], null));

    [Fact]
    public void Model_order_is_applied_and_rule_sentences_stay_untouched()
    {
        var a = Row("A", 90); var b = Row("B", 80); var c = Row("C", 70);
        var ordered = MatchService.Order([a, b, c], [c.Listing.Id, a.Listing.Id, b.Listing.Id]);
        Assert.Equal(["C", "A", "B"], ordered.Select(x => x.Listing.Title));
        Assert.All(ordered, x => Assert.Equal(["kural cümlesi"], x.Eval.Reasons));
    }

    [Fact]
    public void Foreign_and_duplicate_ids_are_ignored_and_missing_ones_follow_in_rule_order()
    {
        var a = Row("A", 90); var b = Row("B", 80); var c = Row("C", 70);
        var ordered = MatchService.Order([a, b, c], [c.Listing.Id, Guid.NewGuid(), c.Listing.Id]);
        Assert.Equal(["C", "A", "B"], ordered.Select(x => x.Listing.Title));
    }

    [Fact]
    public void Without_a_model_order_the_rule_order_is_kept()
    {
        var a = Row("A", 90); var b = Row("B", 80);
        var ordered = MatchService.Order([a, b], null);
        Assert.Equal(["A", "B"], ordered.Select(x => x.Listing.Title));
    }

    [Fact]
    public void Hard_filters_are_not_the_models_business_a_filtered_out_listing_cannot_appear()
    {
        // Model, elemeden geçmemiş bir ilanın kimliğini uydursa bile sonuca girmez.
        var a = Row("A", 90);
        var excluded = new Listing { Title = "Elenmiş" };
        var ordered = MatchService.Order([a], [excluded.Id, a.Listing.Id]);
        Assert.Single(ordered);
        Assert.Equal("A", ordered[0].Listing.Title);
    }
}
