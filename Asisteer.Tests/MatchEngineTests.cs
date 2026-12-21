using Asisteer.Data;
using Asisteer.Services;
using Xunit;

namespace Asisteer.Tests;

/// <summary>
/// Eşleştirme motoru (FitEngine): kesin, ontoloji ve anlamsal eşleşme; eksik gerekli ceza; kesin koşullar;
/// açıklamanın puanla aynı hesaptan gelmesi. Gerçek model yerine sözcük torbası sahte gömme kullanılır.
/// </summary>
public class MatchEngineTests
{
    private static readonly DateOnly Today = new(2026, 12, 16);

    /// <summary>Sözcük torbası: ortak sözcük oranı kosinüse dönüşür. Testte gerçek model gerekmez.</summary>
    private sealed class BagOfWords : IEmbeddingProvider
    {
        public string ModelId => "test-bow";
        public IReadOnlyList<float[]> Embed(IReadOnlyList<string> texts, EmbedRole role) => texts.Select(Vec).ToList();

        private static float[] Vec(string text)
        {
            var v = new float[256];
            foreach (var w in text.ToLowerInvariant().Split([' ', '.', ',', ';'], StringSplitOptions.RemoveEmptyEntries))
                v[(w.GetHashCode() & 0x7fffffff) % 256] += 1;
            EmbeddingMath.Normalize(v);
            return v;
        }
    }

    private static CandidateInput Student(params string[] skills) => new()
    {
        Stage = Stage.Undergraduate,
        Status = StudyStatus.Student,
        Department = "Bilgisayar Mühendisliği",
        City = "İzmir",
        HoursPerWeek = 10,
        AcceptedModes = WorkModes.Remote | WorkModes.Hybrid | WorkModes.OnSite,
        Skills = skills,
        Goal = "Makine öğrenmesi ile veri analizi projelerinde çalışmak istiyorum.",
    };

    private static ListingInput Listing(params (string Skill, Importance Importance)[] reqs) => new()
    {
        Title = "Veri analizi projesi",
        Description = "Makine öğrenmesi yöntemleriyle veri analizi.",
        Requirements = reqs.Select(r => new ListingRequirement { Skill = r.Skill, Importance = r.Importance }).ToList(),
        HoursPerWeek = 8,
        DurationWeeks = 12,
        WorkMode = WorkMode.Remote,
    };

    private static (string, Importance) Req(string s) => (s, Importance.Required);
    private static (string, Importance) Pref(string s) => (s, Importance.Preferred);

    private static FitReport Run(CandidateInput c, ListingInput l, FitWeights? w = null, bool model = false) =>
        new FitEngine(model ? new CachedEmbedder(new BagOfWords()) : null, w).Evaluate(c, l, Today);

    // ------------------------------------------------------------------ gereksinim eşleşmesi

    [Fact]
    public void Exact_skill_is_full_match_with_its_evidence()
    {
        var line = Run(Student("Python"), Listing(Req("python"))).Requirements.Single();
        Assert.Equal(1, line.Value);
        Assert.Equal(MatchKind.Exact, line.Kind);
        Assert.Equal(FitKind.Yes, line.Mark);
        Assert.Equal("Becerilerinde var", line.Evidence);
    }

    [Fact]
    public void Project_skill_counts_and_names_the_project()
    {
        var c = Student() with { Projects = [new ProjectEntry { Title = "Hava kalitesi", Skills = ["SQL"] }] };
        var line = Run(c, Listing(Req("SQL"))).Requirements.Single();
        Assert.Equal(MatchKind.Exact, line.Kind);
        Assert.Contains("Hava kalitesi", line.Evidence);
    }

    [Fact]
    public void Skill_mentioned_in_experience_text_is_exact()
    {
        var c = Student() with { Experience = [new ExperienceEntry { Title = "Stajyer", Organization = "Lab", Summary = "Docker ile servis kurdum." }] };
        var line = Run(c, Listing(Req("Docker"))).Requirements.Single();
        Assert.Equal(MatchKind.Exact, line.Kind);
        Assert.Contains("Deneyimin", line.Evidence);
    }

    [Fact]
    public void Language_requirement_is_met_from_languages()
    {
        var c = Student() with { Languages = [new LanguageEntry { Name = "İngilizce", Level = "B2" }] };
        var line = Run(c, Listing(Req("İngilizce"))).Requirements.Single();
        Assert.Equal(1, line.Value);
        Assert.Contains("B2", line.Evidence);
    }

    [Fact]
    public void Narrower_skill_partly_meets_broader_requirement_through_the_tree()
    {
        var w = FitWeights.Default;
        var line = Run(Student("Keras"), Listing(Req("Derin öğrenme"))).Requirements.Single();
        Assert.Equal(MatchKind.Ontology, line.Kind);
        Assert.InRange(line.Value, w.OntologyMin, 0.999);
        Assert.Contains("Keras", line.Evidence);
    }

    [Fact]
    public void Wu_Palmer_is_one_for_same_skill_and_falls_with_distance()
    {
        Assert.Equal(1, SkillOntology.WuPalmer("Keras", "keras"));
        var parent = SkillOntology.WuPalmer("Keras", "Derin öğrenme");
        var grandparent = SkillOntology.WuPalmer("Keras", "Makine öğrenmesi");
        Assert.True(parent > grandparent && grandparent > 0);
        Assert.True(SkillOntology.IsNarrowerThan("Keras", "Derin öğrenme"));
    }

    [Fact]
    public void Languages_never_match_each_other_through_the_tree()
    {
        var line = Run(Student("Almanca"), Listing(Req("İngilizce"))).Requirements.Single();
        Assert.Equal(FitKind.No, line.Mark);
    }

    [Fact]
    public void Semantic_match_is_capped_below_a_full_match()
    {
        var c = Student() with { Projects = [new ProjectEntry { Title = "Proje", Summary = "uydu görüntülerinde bina tespiti yaptım" }] };
        var w = FitWeights.Default with { UseExact = false, UseOntology = false };
        var line = Run(c, Listing(Req("uydu görüntülerinde bina tespiti")), w, model: true).Requirements.Single();
        Assert.Equal(MatchKind.Semantic, line.Kind);
        Assert.InRange(line.Value, 0.01, w.SemanticCap);
        Assert.Equal(FitKind.Partial, line.Mark);
    }

    [Fact]
    public void Unrelated_text_gives_no_semantic_credit()
    {
        var c = Student() with { Projects = [new ProjectEntry { Title = "Bahçe", Summary = "domates fidesi yetiştirdik" }] };
        var line = Run(c, Listing(Req("Kubernetes kümesi yönetimi")), model: true).Requirements.Single();
        Assert.Equal(0, line.Value);
        Assert.Equal(FitKind.No, line.Mark);
    }

    [Fact]
    public void Very_short_skill_names_get_no_semantic_credit()
    {
        var c = Student() with { Projects = [new ProjectEntry { Title = "Proje", Summary = "R RAG R uygulaması" }] };
        var w = FitWeights.Default with { UseExact = false, UseOntology = false };
        var line = Run(c, Listing(Req("R")), w, model: true).Requirements.Single();
        Assert.Equal(0, line.Value);
    }

    [Fact]
    public void Model_thresholds_override_only_what_they_set()
    {
        var w = FitWeights.Default.ForModel(new ModelThresholds(SemanticLow: 0.33, TopicHigh: 0.55));
        Assert.Equal(0.33, w.SemanticLow);
        Assert.Equal(0.55, w.TopicHigh);
        Assert.Equal(FitWeights.Default.SemanticHigh, w.SemanticHigh);
        Assert.Same(FitWeights.Default, FitWeights.Default.ForModel(null));
    }

    // ------------------------------------------------------------------ ceza ve puan

    [Fact]
    public void Each_missing_required_skill_multiplies_the_score_by_the_penalty()
    {
        var r = Run(Student("Python"), Listing(Req("Python"), Req("Docker"), Req("Kubernetes")));
        Assert.Equal(2, r.MissingRequired);
        Assert.Equal(1 / 3.0, r.Penalty, 4); // 2.4: karşılanan gerekli oranı (3 gerekliden 1'i var)
    }

    [Fact]
    public void Missing_preferred_skill_is_not_penalised()
    {
        var r = Run(Student("Python"), Listing(Req("Python"), Pref("Docker")));
        Assert.Equal(0, r.MissingRequired);
        Assert.Equal(1, r.Penalty);
        Assert.Equal("Gerekli 1/1, Tercih edilen 0/1", r.ShortCounts);
    }

    [Fact]
    public void Required_weighs_twice_preferred()
    {
        var reqMet = Run(Student("Python"), Listing(Req("Python"), Pref("Docker")));
        var prefMet = Run(Student("Docker"), Listing(Req("Python"), Pref("Docker")) with { });
        var f1a = reqMet.Features.Single(f => f.Key == "F1").Value;
        var f1b = prefMet.Features.Single(f => f.Key == "F1").Value;
        Assert.Equal(2.0 / 3, f1a, 3);
        Assert.Equal(1.0 / 3, f1b, 3);
    }

    [Fact]
    public void Explanation_points_add_up_to_the_score()
    {
        var r = Run(Student("Python", "SQL"), Listing(Req("Python"), Req("Docker"), Pref("SQL")));
        Assert.Equal(r.Score, Math.Round(r.Features.Sum(f => f.Points), 2), 2);
        Assert.Equal(100, r.Features.Sum(f => f.MaxPoints), 6);
    }

    [Fact]
    public void Without_a_model_topic_is_left_out_and_weights_are_rescaled()
    {
        var r = Run(Student("Python"), Listing(Req("Python")));
        Assert.DoesNotContain(r.Features, f => f.Key == "F2");
        Assert.Equal(100, r.Features.Sum(f => f.MaxPoints), 6);
    }

    [Fact]
    public void With_a_model_topic_is_scored()
    {
        var r = Run(Student("Python"), Listing(Req("Python")), model: true);
        Assert.Contains(r.Features, f => f.Key == "F2");
    }

    [Fact]
    public void Full_match_is_very_good_and_has_reasons()
    {
        var r = Run(Student("Python", "SQL"), Listing(Req("Python"), Req("SQL")));
        Assert.Equal(FitScale.VeryGood, r.Band);
        Assert.NotEmpty(r.Strengths);
        Assert.Null(r.NotRecommendedReason);
    }

    [Fact]
    public void Low_fit_names_the_missing_skills()
    {
        var r = Run(Student("Excel"), Listing(Req("Python"), Req("Docker"), Req("Kubernetes")));
        Assert.True(r.Eligible);
        Assert.StartsWith("Düşük uyum:", r.NotRecommendedReason);
        Assert.Contains(r.Weaknesses, x => x.Contains("Docker"));
        Assert.Contains(r.Suggestions, x => x.StartsWith("Python"));
    }

    [Fact]
    public void Same_inputs_give_the_same_report()
    {
        var a = Run(Student("Python", "Keras"), Listing(Req("Derin öğrenme"), Pref("SQL")), model: true);
        var b = Run(Student("Python", "Keras"), Listing(Req("Derin öğrenme"), Pref("SQL")), model: true);
        Assert.Equal(a.Score, b.Score);
        Assert.Equal(a.Summary, b.Summary);
        Assert.Equal(a.Requirements, b.Requirements);
    }

    [Fact]
    public void Summary_uses_turkish_possessive_suffixes()
    {
        Assert.Equal("1'i", FitEngine.Possessive(1));
        Assert.Equal("2'si", FitEngine.Possessive(2));
        Assert.Equal("3'ü", FitEngine.Possessive(3));
        Assert.Equal("6'sı", FitEngine.Possessive(6));
        var r = Run(Student("Python", "SQL", "Docker"), Listing(Req("Python"), Req("SQL"), Req("Docker")));
        Assert.StartsWith("Gerekli 3 becerinin 3'ü sende", r.Summary);
    }

    [Fact]
    public void Hours_below_the_listing_lower_the_conditions_score()
    {
        var full = Run(Student("Python"), Listing(Req("Python")));
        var half = Run(Student("Python") with { HoursPerWeek = 4 }, Listing(Req("Python")));
        // 2.4: saat F4'te değil, bütün puanı çarpan S'de (çift sayım kaldırıldı); açıklama satırı F4 koşullarında kalır.
        Assert.True(half.HoursFactor < 1 && half.Score < full.Score);
        Assert.Contains(half.Conditions, x => x.Kind != FitKind.Yes);
    }

    // ------------------------------------------------------------------ kesin koşullar

    [Fact]
    public void Passed_deadline_blocks()
    {
        var r = Run(Student("Python"), Listing(Req("Python")) with { ApplyBy = Today.AddDays(-1) });
        Assert.False(r.Eligible);
        Assert.Equal(FitScale.None, r.Band);
        Assert.Equal("Başvuramazsın: Son başvuru tarihi geçti.", r.NotRecommendedReason);
    }

    [Fact]
    public void Deadline_today_is_still_open()
    {
        Assert.Null(FitEngine.Block(Student(), Listing() with { ApplyBy = Today }, Today));
    }

    [Fact]
    public void Level_department_and_mode_block()
    {
        var c = Student();
        Assert.NotNull(FitEngine.Block(c, Listing() with { CandidateLevels = ["Master:Student"] }, Today));
        Assert.Null(FitEngine.Block(c, Listing() with { CandidateLevels = [c.LevelKey] }, Today));
        Assert.NotNull(FitEngine.Block(c, Listing() with { DepartmentNames = ["Hukuk"] }, Today));
        Assert.Null(FitEngine.Block(c, Listing() with { DepartmentNames = ["bilgisayar mühendisliği"] }, Today));
        Assert.NotNull(FitEngine.Block(c with { AcceptedModes = WorkModes.Remote }, Listing() with { WorkMode = WorkMode.OnSite }, Today));
    }

    [Fact]
    public void Empty_listing_fields_are_open_to_everyone()
    {
        Assert.Null(FitEngine.Block(Student(), Listing(), Today));
    }

    [Fact]
    public void Any_of_several_cities_is_enough()
    {
        var onSite = Listing() with { WorkMode = WorkMode.OnSite };
        var c = Student();
        Assert.NotNull(FitEngine.Block(c, onSite with { Locations = [new() { City = "Ankara" }] }, Today));
        Assert.Null(FitEngine.Block(c, onSite with { Locations = [new() { City = "Ankara" }, new() { City = "İzmir", District = "Bornova" }] }, Today));
        Assert.Null(FitEngine.Block(c with { CanRelocate = true }, onSite with { Locations = [new() { City = "Ankara" }] }, Today));
    }

    [Fact]
    public void Nearest_location_is_reported_with_its_district()
    {
        var l = Listing() with { WorkMode = WorkMode.Hybrid, Locations = [new() { City = "Ankara" }, new() { City = "İzmir", District = "Bornova" }] };
        var near = FitEngine.NearestLocation(Student(), l);
        Assert.Equal("İzmir (Bornova)", near.Location!.ToString());
        Assert.Equal(0, near.Km);
    }

    // ------------------------------------------------------------------ veri ve akademisyen tarafı

    [Fact]
    public void Old_listing_skills_become_required_and_city_becomes_a_location()
    {
        var l = new Listing { Skills = ["Python", "SQL"], City = "Bursa", WorkMode = WorkMode.OnSite };
        Assert.All(l.Requirements, r => Assert.Equal(Importance.Required, r.Importance));
        Assert.Equal(["Python", "SQL"], l.Requirements.Select(r => r.Skill));
        Assert.Equal("Bursa", Assert.Single(l.Locations).City);
    }

    [Fact]
    public void Setting_locations_keeps_the_main_city_in_step()
    {
        var l = new Listing { WorkMode = WorkMode.Hybrid };
        l.Locations = [new() { City = "Kocaeli", District = "İzmit" }, new() { City = "İstanbul" }];
        Assert.Equal("Kocaeli", l.City);
        l.Requirements = [new() { Skill = "R" }, new() { Skill = "Stata", Importance = Importance.Preferred }];
        Assert.Equal(["R", "Stata"], l.Skills);
    }

    [Fact]
    public void Blocked_applicant_sorts_as_no_fit_for_the_mentor()
    {
        var r = Run(Student("Python"), Listing(Req("Python")) with { ApplyBy = Today.AddDays(-3) });
        Assert.Equal(FitScale.None, ApplicantFit.From(r).Band);
        Assert.Equal(r.Score, ApplicantFit.From(r).Score);
    }

    [Fact]
    public void Requirement_and_fit_marks()
    {
        Assert.Equal("✓", new FitLine(FitKind.Yes, "").Mark);
        Assert.Equal("~", new FitLine(FitKind.Partial, "").Mark);
        Assert.Equal("✗", new FitLine(FitKind.No, "").Mark);
        Assert.Equal("Tercih edilen", new RequirementLine("X", Importance.Preferred, 0, MatchKind.None, FitKind.No, "").ImportanceLabel);
    }
}
