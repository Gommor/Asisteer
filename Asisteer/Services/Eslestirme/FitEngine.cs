using System.Text.RegularExpressions;
using Asisteer.Data;

namespace Asisteer.Services;

/// <summary>
/// Açıklanabilir hibrit uyum modeli (belge Bölüm 7–8). Saf hesap: veritabanı ya da ağ kullanmaz.
/// 1) Kesin koşullar: son tarih, düzey, bölüm, çalışma şekli, konum (birden çok şehir; en yakınına göre).
/// 2) Her gereksinim r için m(r) = max(kesin, ontoloji (Wu–Palmer), anlamsal (SBERT, en çok 0,7)).
/// 3) F1 = Σ w·m / Σ w (Gerekli 2, Tercih edilen 1); F2 profil uyumu (2.5: ilan konusu ↔ profilin bütün metinleri); F3 2.5'ten beri puana girmez (düzey ve bölüm kesin koşul); F4 saat ve mesafe.
/// 4) Puan = S · 100 · (w1·C·F1 + w2·F2 + w3·F3 + w4·F4) / Σw, C = karşılanan Gerekli / tüm Gerekli (2.4; önce 0,75^sayı), ceza yalnızca F1;
///    S = min(1, öğrencinin saati / ilanın saati)^0,75 (saat çarpanı, bütün puana; 2.4'ten beri F4 yalnızca konum).
/// 5) Rapor: etiket, özet, en güçlü iki gerekçe, ✓ ~ ✗ satırları ve kanıtları, eksikler. Hepsi aynı hesaptan.
/// Gömme sağlayıcısı verilmezse anlamsal katman ve F2 kapalıdır (ağırlıklar kalanlara göre yeniden ölçeklenir).
/// </summary>
public sealed partial class FitEngine(CachedEmbedder? embedder, FitWeights? weights = null)
{
    private readonly FitWeights w = weights ?? FitWeights.Default.ForModel(embedder?.Thresholds);

    public FitWeights Weights => w;

    // ------------------------------------------------------------------ Kesin koşullar

    /// <summary>Başvuruyu engelleyen ilk koşul; yoksa null. Boş bırakılan ilan alanı herkese açık demektir.</summary>
    public static string? Block(CandidateInput c, ListingInput l, DateOnly today)
    {
        if (l.ApplyBy is DateOnly by && by < today)
            return "Son başvuru tarihi geçti.";
        if (l.CandidateLevels.Count > 0 && !l.CandidateLevels.Contains(c.LevelKey))
            return "İlan senin düzeyine açık değil.";
        if (!DepartmentAllowed(c, l))
            return "İlan bölümüne açık değil.";
        if (!c.AcceptedModes.HasFlag(l.WorkMode.ToFlag()))
            return $"{l.WorkMode.Label()} çalışmayı kabul etmiyorsun.";
        if (l.WorkMode != WorkMode.Remote && l.Locations.Count > 0)
        {
            var near = NearestLocation(c, l);
            if (!near.Reachable && !c.CanRelocate)
                return $"İlan {string.Join(", ", l.Locations.Select(x => x.City).Distinct())} konumunda ve taşınmaya açık değilsin.";
        }
        return null;
    }

    private static bool DepartmentAllowed(CandidateInput c, ListingInput l)
    {
        if (l.DepartmentIds.Count > 0)
            return c.DepartmentId is int id && l.DepartmentIds.Contains(id)
                || l.DepartmentNames.Any(n => string.Equals(n, c.Department, StringComparison.OrdinalIgnoreCase));
        if (l.DepartmentNames.Count > 0)
            return l.DepartmentNames.Any(n => string.Equals(n, c.Department, StringComparison.OrdinalIgnoreCase));
        return true;
    }

    /// <summary>İlanın öğrenciye en yakın konumu, uzaklığı ve taşınmadan gidip gelinebilirliği.</summary>
    public readonly record struct NearestPlace(ListingLocation? Location, double? Km, Proximity Proximity, bool Reachable);

    public static NearestPlace NearestLocation(CandidateInput c, ListingInput l)
    {
        if (l.WorkMode == WorkMode.Remote || l.Locations.Count == 0) return new(null, null, Proximity.Same, true);
        NearestPlace? best = null;
        foreach (var loc in l.Locations)
        {
            var prox = CityDistance.Of(c.City, loc.City);
            var km = prox == Proximity.Same ? 0 : CityDistance.Km(c.City, loc.City);
            var reachable = prox == Proximity.Same
                || (l.WorkMode == WorkMode.Hybrid && prox == Proximity.Near)
                || (l.WorkMode == WorkMode.OnSite && km <= CityDistance.DailyCommuteKm);
            var cand = new NearestPlace(loc, km, prox, reachable);
            if (best is null || (km ?? double.MaxValue) < (best.Value.Km ?? double.MaxValue)) best = cand;
        }
        return best!.Value;
    }

    // ------------------------------------------------------------------ Ana hesap

    public FitReport Evaluate(CandidateInput c, ListingInput l, DateOnly today)
    {
        var block = Block(c, l, today);
        var useEmb = embedder is not null;
        var evidence = Evidence.From(c);

        // Gereksinimler
        var reqs = l.Requirements.Where(r => !string.IsNullOrWhiteSpace(r.Skill)).ToList();
        var reqVectors = useEmb && w.UseSemantic && reqs.Count > 0
            ? embedder!.EmbedMany(reqs.Select(r => r.Skill).ToList(), EmbedRole.Query) : null;
        var unitVectors = useEmb && w.UseSemantic && evidence.SemanticUnits.Count > 0
            ? embedder!.EmbedMany(evidence.SemanticUnits.Select(u => u.Text).ToList(), EmbedRole.Passage) : null;

        var lines = new List<RequirementLine>();
        for (var i = 0; i < reqs.Count; i++)
            lines.Add(MatchRequirement(reqs[i], evidence, reqVectors?[i], unitVectors));

        // F1
        double? f1 = null;
        if (lines.Count > 0)
        {
            double sw = 0, sm = 0;
            foreach (var line in lines)
            {
                var weight = line.Importance == Importance.Required ? w.RequiredWeight : w.PreferredWeight;
                sw += weight;
                // ✗ (eksik) satırı ortalamaya 0 olarak girebilir: öğrencinin gördüğü işaret ile puan tutarlı olsun (2.8 denemesi).
                sm += weight * (w.MissingCountsZero && line.Value < w.MissingBelow ? 0 : line.Value);
            }
            f1 = sw > 0 ? sm / sw : null;
        }
        var missing = lines.Count(x => x.Importance == Importance.Required && x.Value < w.MissingBelow);
        var requiredCount = lines.Count(x => x.Importance == Importance.Required);
        var penalty = !w.UsePenalty ? 1
            : w.PenaltyByRatio ? (requiredCount == 0 ? 1
                : w.RatioPower > 0 ? Math.Pow(1 - missing / (double)requiredCount, w.RatioPower)
                : 1 - w.RatioPenalty * missing / (double)requiredCount)
            : Math.Pow(w.MissingPenalty, missing);

        // F2 konu
        var topicText = $"{l.Title}. {l.Description}";
        float[]? topicVec = useEmb ? embedder!.Embed(topicText, EmbedRole.Query) : null;
        double? f2 = null;
        string? topicEvidence = null; IReadOnlyList<string>? topicMore = null; string? topicPart = null;
        if (w.ProfileFit)
            (f2, topicEvidence, topicMore, topicPart) = ProfileTopic(c, l, evidence, lines);
        else if (topicVec is not null && w.UseTopic && evidence.InterestUnits.Count > 0)
        {
            var vecs = embedder!.EmbedMany(evidence.InterestUnits.Select(u => u.Text).ToList(), EmbedRole.Passage);
            var best = -1.0;
            for (var i = 0; i < vecs.Count; i++)
            {
                var cos = EmbeddingMath.Cosine(topicVec, vecs[i]);
                if (cos > best) { best = cos; topicEvidence = evidence.InterestUnits[i].Label; }
            }
            f2 = Scale(best, w.TopicLow, w.TopicHigh);
        }

        // F3 deneyim ve eğitim
        var (f3, backgroundReason) = Background(c, l, topicVec, lines, today);


        // F4 koşullar
        var (f4, conditions) = Conditions(c, l);

        // Saat çarpanı (bütün puana): ilanın istediği süreyi ayıramayan öğrenci için uyum orantılı düşer.
        var hoursFactor = l.HoursPerWeek > 0 && c.HoursPerWeek < l.HoursPerWeek && w.HoursPower > 0
            ? Math.Pow(Math.Max(0, c.HoursPerWeek) / (double)l.HoursPerWeek, w.HoursPower)
            : 1;

        // Birleştirme
        var feats = new List<(string Key, string Name, double Weight, double Value)>();
        if (f1 is double v1) feats.Add(("F1", "Gereksinim", w.WRequirements, v1));
        if (f2 is double v2) feats.Add(("F2", w.ProfileFit ? "Konu uyumu" : "Proje konusu", w.WTopic, v2));
        if (!w.ProfileFit) feats.Add(("F3", "Düzey ve bölüm", w.WBackground, f3));
        feats.Add(("F4", "Konum", w.WConditions, f4));
        var totalW = feats.Sum(f => f.Weight);
        var features = feats.Select(f =>
        {
            var max = 100 * f.Weight / totalW;
            // Ceza yalnızca gereksinim puanına (F1) uygulanır.
            var factor = (f.Key == "F1" ? penalty : 1) * hoursFactor;
            var strength = StrengthOf(f.Value);
            // 2.7.9: süre ayrı başlık (FitReport.HoursStrength); "Konum" yalnızca konumun derecesini gösterir.
            return new FeatureScore(f.Key, f.Name, f.Value, max * factor * f.Value, max, strength);
        }).ToList();
        var score = Math.Round(features.Sum(f => f.Points), 2);

        // Etiket tavanları: gerekli becerilerin hiçbiri yoksa öneriye girmez; çok gerekli eksikse en fazla "Kısmen uyumlu".
        string? capNote = null;
        var required = lines.Count(x => x.Importance == Importance.Required);
        if (w.UseBandCaps && required > 0)
        {
            if (missing == required && score >= w.BandWeak)
                (score, capNote) = (Math.Round(w.BandWeak - 0.01, 2), "gerekli becerilerin hiçbiri karşılanmıyor");
            else if (w.UseGoodCap && missing >= w.MissingForGoodCap && missing >= w.GoodCapRatio * required && score >= w.BandGood)
                (score, capNote) = (Math.Round(w.BandGood - 0.01, 2), $"{missing} gerekli beceri eksik");
        }
        var band = block is not null ? FitScale.None
            : score >= w.BandVeryGood ? FitScale.VeryGood
            : score >= w.BandGood ? FitScale.Good
            : score >= w.BandWeak ? FitScale.Weak
            : FitScale.None;

        // Açıklama
        var summary = SummaryLine(lines);
        var strengths = StrengthsOf(features, lines, topicEvidence, backgroundReason, conditions);
        var weaknesses = new List<string>();
        foreach (var line in lines.Where(x => x.Importance == Importance.Required && x.Mark == FitKind.No))
            weaknesses.Add($"Gerekli beceri profilinde görünmüyor: {line.Skill}");
        foreach (var cond in conditions.Where(x => x.Kind != FitKind.Yes))
            weaknesses.Add(cond.Text);
        FitLine? profileLine = f2 is double t && topicEvidence is not null ? ProfileLineOf(StrengthOf(t), topicEvidence, t, topicMore, topicPart) : null;
        if (topicEvidence == "") topicEvidence = null;   // ölçülemedi: güçlü yan olarak yazılmaz

        var suggestions = new List<string>();
        // Öğrenciyi bilmediği beceriyi eklemeye çağırmaz; yalnızca kullandıysa eklemesini söyler (2.7, kullanıcı kararı 20.12).
        foreach (var line in lines.Where(x => x.Mark != FitKind.Yes).OrderBy(x => x.Mark).ThenBy(x => x.Importance))
            suggestions.Add(line.Kind == MatchKind.Semantic && line.Mark == FitKind.Partial
                ? $"{line.Skill} adı profilinde geçmiyor; kullandıysan becerilerine ekle."
                : line.Kind == MatchKind.Ontology
                    ? $"{line.Skill} profilinde ayrıca yazmıyor; kullandıysan becerilerine ekle."
                    : $"{line.Skill} profilinde görünmüyor; kullandıysan becerilerine ekle.");

        string? notRecommended = block is not null ? $"Başvuramazsın: {block}"
            : band is FitScale.None ? $"Düşük uyum: {LowFitDetail(lines, summary)}"
            : null;

        return new FitReport
        {
            EngineVersion = w.EngineVersion,
            Eligible = block is null,
            BlockReason = block,
            Score = score,
            Band = band,
            Penalty = penalty,
            HoursFactor = hoursFactor,
            CapNote = capNote,
            MissingRequired = missing,
            Features = features,
            Requirements = lines,
            Summary = summary,
            Strengths = strengths,
            Weaknesses = weaknesses,
            Suggestions = suggestions.Take(3).ToList(),
            Conditions = conditions,
            ProfileLine = profileLine,
            NotRecommendedReason = notRecommended,
        };
    }

    // ------------------------------------------------------------------ Gereksinim düzeyi

    private RequirementLine MatchRequirement(ListingRequirement r, Evidence ev, float[]? reqVec, IReadOnlyList<float[]>? unitVecs)
    {
        (double Value, MatchKind Kind, string Evidence, string? Source, string? From) best = (0, MatchKind.None, "Profilinde karşılığı bulunamadı", null, null);

        void Offer(double value, MatchKind kind, string text, string? source = null, string? from = null)
        {
            if (value > best.Value + 1e-9) best = (value, kind, text, source, from);
        }

        if (w.UseExact)
        {
            foreach (var s in ev.ExplicitSkills)
                if (SkillMatch.Matches(s.Name, r.Skill)) { Offer(1, MatchKind.Exact, s.Label, s.Name); break; }
            if (best.Value < 1)
                foreach (var lang in ev.Languages)
                    if (SkillMatch.Matches(lang.Name, r.Skill)) { Offer(1, MatchKind.Exact, $"Dil: {lang.Name} {lang.Level}".Trim()); break; }
            if (best.Value < 1)
                foreach (var t in ev.Texts)
                    if (Mentions(t.Text, r.Skill, w.UseTextAliases))
                    {
                        // Genel bir kavramın metinde geçmesi ("algoritmalar") beceri olarak yazılmasıyla bir değil (2.7, ölçümle seçilir).
                        var v = SkillOntology.IsNamedTool(r.Skill) ? 1 : w.TextConceptCap;
                        Offer(v, MatchKind.Exact, v >= w.FullAt ? $"{t.Label} içinde geçiyor" : $"{t.Label} içinde geçiyor, ama beceri olarak yazmıyor", from: t.From);
                        break;
                    }
        }

        if (w.UseOntology && best.Value < 1)
            foreach (var s in ev.ExplicitSkills)
            {
                var wp = SkillOntology.WuPalmer(s.Name, r.Skill);
                if (wp < w.OntologyMin || wp >= 1) continue;
                if (SkillOntology.IsNarrowerThan(r.Skill, s.Name))
                    // Genel beceri → araç: eksik; → iki+ kademe aşağıdaki konu: en zayıf kısmen; → bir kademe: kısmen (2.6).
                    wp = Math.Min(wp, SkillOntology.IsNamedTool(r.Skill) ? w.BroaderToolCap
                        : SkillOntology.StepsBelow(r.Skill, s.Name) >= 2 ? Math.Min(w.BroaderCap, w.BroaderFarCap)
                        : w.BroaderCap);
                else if (!SkillOntology.IsNarrowerThan(s.Name, r.Skill)) wp = Math.Min(wp, w.SiblingCap);
                Offer(wp, MatchKind.Ontology, OntologyText(s.Name, r.Skill, s.Shown), s.Shown);
            }

        // Uzak anlam benzerliğinin kaynağı (yalnızca açıklama için, 2.7.11).
        Evidence.Unit? semUnit = null;
        // Çok kısa adlar (R, C) anlamsal karşılaştırmada rastgele eşleşir ("R" ~ "RAG"); metin aramasındaki 3 karakter sınırı burada da geçerli.
        if (w.UseSemantic && r.Skill.Trim().Length >= 3 && reqVec is not null && unitVecs is not null && best.Value < w.SemanticCap)
        {
            var bestCos = -1.0;
            var bestIdx = -1;
            for (var i = 0; i < unitVecs.Count; i++)
            {
                var cos = EmbeddingMath.Cosine(reqVec, unitVecs[i]);
                if (cos > bestCos) { bestCos = cos; bestIdx = i; }
            }
            if (bestIdx >= 0)
            {
                // Araç adı (PyTorch, SQL) cümlede hiç geçmiyorsa anlamca yakınlık onu kullandığını göstermez (2.6). Adın bir parçası
                // geçiyorsa ("MATLAB/Simulink" ← "Simulink'te modelledim") sınır uygulanmaz.
                var cap = SkillOntology.IsNamedTool(r.Skill) && !NamesPart(ev.SemanticUnits[bestIdx].Text, r.Skill)
                    ? Math.Min(w.SemanticCap, w.ToolSemanticCap) : w.SemanticCap;
                // Yalnızca proje ya da deneyim adına yakınlık ("Routiva: Harita Tabanlı Lojistik…" ~ Dağıtık sistemler) kullanıldığını göstermez (2.7).
                if (ev.SemanticUnits[bestIdx].IsTitle) cap = Math.Min(cap, w.TitleSemanticCap);
                var v = cap * Scale(bestCos, w.SemanticLow, w.SemanticHigh);
                semUnit = ev.SemanticUnits[bestIdx];
                if (v > best.Value + 1e-9)
                {
                    var u = ev.SemanticUnits[bestIdx];
                    // Kısmen sayılacaksa cümleyi alıntılamak yerine yakınlığı getiren kelimeler gösterilir (2.7.9, kullanıcı kararı 21.12):
                    // öğrenci hangi kelimenin bu beceriye benzetildiğini görür ("analiz eden" ~ Veri analizi).
                    var words = v >= w.MissingBelow ? NearWords(reqVec, u.Text) : [];
                    // Yakınlığı yalnızca genel kelimeler getiriyorsa ("analiz", "deney", "model") kısmen sayılmaz: "Jeofizik yöntemler" ←
                    // "basınç deneyleri", "Zaman serisi analizi" ← "gen ifadesi analizi" (2.7.9 denemesi).
                    if (words.Count > 0 && words.All(IsGenericWord) && v > w.SemanticGenericCap)
                    {
                        v = w.SemanticGenericCap;
                        if (v < w.MissingBelow) words = [];
                    }
                    var text = words.Count > 0
                        ? $"Adı geçmiyor; anlamca en yakın kanıt {u.Label}. Oradaki {JoinTr(words.Select(x => $"“{x}”").ToList())} {(words.Count == 1 ? "kelimesi" : "kelimeleri")} {SkillOntology.DisplayName(r.Skill)} becerisine anlamca yakın."
                        : $"Adı geçmiyor; anlamca en yakın kanıt {u.Label}: “{Shorten(u.Text, 160)}”";
                    Offer(v, MatchKind.Semantic, text, from: u.From);
                }
            }
        }

        var mark = best.Value >= w.FullAt ? FitKind.Yes : best.Value >= w.MissingBelow ? FitKind.Partial : FitKind.No;
        // Eksik satırında zayıf anlamsal alıntı gösterilmez (alakasız görünür); yakın/genel beceri ise kendi gerekçesiyle yazılır.
        var evidenceText = mark == FitKind.Yes ? WithOtherEvidence(best.Evidence, best.Source, best.From, r.Skill, ev)
            : mark != FitKind.No ? best.Evidence
            : best.Kind == MatchKind.Ontology ? best.Evidence
            : best.Value >= w.FarFrom ? FarText(r.Skill, best.Kind == MatchKind.Semantic ? semUnit : null, reqVec)
            : $"Profilinde {SkillOntology.DisplayName(r.Skill)} ya da ona yakın bir beceri görünmüyor";
        // İlan sihirbazı becerileri küçük harfle saklar ("python"); raporda katalogdaki adı görünür (2.7.1).
        return new RequirementLine(SkillOntology.DisplayName(r.Skill), r.Importance, Math.Round(best.Value, 4), best.Kind, mark, evidenceText) { Source = best.Source, From = best.From };
    }

    /// <summary>
    /// "≈ uzak" satırı: benzerliğin nereden geldiği yazılır ("yalnızca DeepVerify projenden uzak bir anlam benzerliği var
    /// (“yapay”)"). Yalnızca açıklama; puanı etkilemez (2.7.11, kullanıcı isteği 22.12).
    /// </summary>
    private string FarText(string skill, Evidence.Unit? u, float[]? reqVec)
    {
        var name = SkillOntology.DisplayName(skill);
        if (u?.From is null) return $"Profilinde {name} yazmıyor; yalnızca uzak bir anlam benzerliği var";
        var words = reqVec is null ? [] : NearWords(reqVec, u.Text);
        var hint = words.Count > 0 ? $" ({string.Join(", ", words.Select(x => $"“{x}”"))})"
            : u.From.EndsWith("becerinden", StringComparison.Ordinal) ? ""
            : $" (“{Shorten(u.Text, 80)}”)";
        return $"Profilinde {name} yazmıyor; yalnızca {u.From} uzak bir anlam benzerliği var{hint}";
    }

    /// <summary>
    /// "✓" satırında beceri profilin başka yerlerinde de geçiyorsa onlar da yazılır ("Becerilerinde var, “DeepVerify” projende de
    /// var"). Yalnızca açıklama; puan en iyi kanıttan gelir, eklenenler değiştirmez (2.7.11, kullanıcı isteği 22.12). En çok 3 ek.
    /// </summary>
    private string WithOtherEvidence(string evidence, string? source, string? from, string skill, Evidence ev)
    {
        var extra = new List<string>();
        var projects = new HashSet<string>(StringComparer.Ordinal);
        void Add(string text, string? project = null)
        {
            if (project is not null && !projects.Add(project)) return;
            if (evidence.Contains(text, StringComparison.Ordinal) || extra.Contains(text)) return;
            extra.Add(text);
        }
        foreach (var s in ev.ExplicitSkills.Where(s => SkillMatch.Matches(s.Name, skill)))
        {
            if (s.Label == evidence) continue;
            var title = s.Label.StartsWith('“') ? s.Label[1..s.Label.IndexOf('”')] : null;
            if (title is not null && evidence.Contains($"“{title}”", StringComparison.Ordinal)) continue;
            Add(s.Label == "Becerilerinde var" ? "becerilerinde de var"
                : title is not null ? $"“{title}” projende de var"
                : LowerFirst(s.Label), title);
        }
        foreach (var t in ev.Texts.Where(t => Mentions(t.Text, skill, w.UseTextAliases)))
        {
            if (from is not null && t.From == from) continue;
            var title = t.Label.StartsWith('“') ? t.Label[1..t.Label.IndexOf('”')] : null;
            if (title is not null && evidence.Contains($"“{title}”", StringComparison.Ordinal)) continue;
            Add(title is not null ? $"“{title}” projende de var" : $"{LowerFirst(t.Label)} içinde de geçiyor", title);
        }
        return extra.Count == 0 ? evidence : $"{evidence}, {string.Join(", ", extra.Take(3))}";
    }

    private static string LowerFirst(string s) => s.Length == 0 ? s : char.ToLower(s[0], Tr) + s[1..];

    private static string OntologyText(string haveName, string wantName, string have)
    {
        var want = SkillOntology.DisplayName(wantName);
        if (SkillOntology.IsNarrowerThan(haveName, wantName)) return $"Profilinde {have} var; {have}, {want} kapsamında bir beceri";
        // Neden tam sayılmadığı satırın kendisinde yazılır: istenen beceri ayrıca yazmıyor (kullanıcı kararı 20.12).
        if (SkillOntology.IsNarrowerThan(wantName, haveName))
            return SkillOntology.IsNamedTool(wantName)
                ? $"Profilinde daha genel olan {have} var; {want} ayrıca yazmıyor, alanı bilmek bu aracı kullandığını göstermez"
                : SkillOntology.StepsBelow(wantName, haveName) >= 2
                    ? $"Profilinde yalnızca genel bir alan olarak {have} var; {want} çok daha özel bir konu ve ayrıca yazmıyor"
                    : $"Profilinde daha genel olan {have} var; {want} ayrıca yazmıyor";
        var parent = SkillOntology.CommonParent(haveName, wantName);
        return parent is null ? $"Profilinde yakın bir beceri var: {have}; {want} ayrıca yazmıyor"
            : $"Profilinde yakın bir beceri var: {have} (ikisi de {parent}); {want} ayrıca yazmıyor";
    }

    /// <summary>Araç adının 3 harf ve üstü bir parçası (/, boşluk, - ile ayrılmış) metinde geçiyor mu; ek almış biçim de sayılır.</summary>
    private static bool NamesPart(string text, string skill)
    {
        var hay = " " + text.ToLower(Catalog.Tr);
        return skill.Split(['/', ' ', '-', '(', ')', ','], StringSplitOptions.RemoveEmptyEntries)
            .Where(p => p.Length >= 3)
            .Any(p => hay.Contains(" " + p.ToLower(Catalog.Tr), StringComparison.Ordinal)
                   || hay.Contains("(" + p.ToLower(Catalog.Tr), StringComparison.Ordinal));
    }

    /// <summary>Beceri adı metinde bütün sözcük olarak geçiyor mu. Çok kısa adlar (R, C) metinde aranmaz.</summary>
    private static bool Mentions(string text, string skill, bool aliases = false)
    {
        var key = SkillMatch.Key(skill);
        if (key.Length < 3) return false;
        var hay = " " + SkillMatch.Key(text) + " ";
        if (hay.Contains(" " + key + " ", StringComparison.Ordinal)) return true;
        var canonical = SkillMatch.CanonicalKey(skill);
        if (canonical.Length >= 3 && canonical != key && hay.Contains(" " + canonical + " ", StringComparison.Ordinal)) return true;
        // "machine learning" yazan proje "Makine öğrenmesi" isteğini karşılar.
        return aliases && SkillMatch.AliasKeysOf(skill).Any(a => hay.Contains(" " + a + " ", StringComparison.Ordinal));
    }

    // ------------------------------------------------------------------ F3, F4

    private (double Value, string? Reason) Background(CandidateInput c, ListingInput l, float[]? topicVec,
        List<RequirementLine> lines, DateOnly today)
    {
        var parts = new List<double>();
        string? reason = null;

        // Düzey: ilanın kabul ettiği en yüksek düzeye göre; 1 / 0,5 (bir alt) / 0.
        if (l.CandidateLevels.Count > 0)
        {
            var target = l.CandidateLevels
                .Select(k => Enum.TryParse<Stage>(k.Split(':')[0], out var s) ? (int)s : -1)
                .Where(x => x >= 0).DefaultIfEmpty((int)c.Stage).Max();
            var diff = target - (int)c.Stage;
            parts.Add(diff <= 0 ? 1 : diff == 1 ? 0.5 : 0);
        }

        // İlgili eğitim: bölümü ilanın istediği bölümlerden biriyse 1; ilan her bölüme açıksa alanın konuya yakınlığı.
        // Tez burada sayılmaz: F2'de zaten ilgi alanı olarak karşılaştırılıyor (çift sayım, 2.4.2).
        var deptListed = l.DepartmentIds.Count > 0 || l.DepartmentNames.Count > 0;
        if (deptListed && DepartmentAllowed(c, l))
        {
            parts.Add(1);
            reason = $"Bölümün ilanın aradığı bölümlerden: {c.Department}";
        }
        else if (topicVec is not null)
        {
            var eduTexts = c.Education
                .Select(e => (e.Field ?? "").Trim(' ', '.'))
                .Append(c.Department)
                .Where(x => x.Length > 0).Distinct().ToList();
            if (eduTexts.Count > 0)
            {
                var vecs = embedder!.EmbedMany(eduTexts, EmbedRole.Passage);
                var best = vecs.Max(v => EmbeddingMath.Cosine(topicVec, v));
                var s = Scale(best, w.TopicLow, w.TopicHigh);
                parts.Add(s);
                if (s >= w.StrengthMedium) reason = $"Eğitimin ilanın konusuna yakın: {c.Department}";
            }
        }

        // İlgili deneyim: gereksinimi metninde geçen ya da konuya yakın deneyim kayıtları.
        var related = c.Experience.Where(x => lines.Any(r => Mentions($"{x.Title} {x.Summary}", r.Skill))).ToList();
        if (related.Count == 0 && topicVec is not null && c.Experience.Count > 0)
        {
            var vecs = embedder!.EmbedMany(c.Experience.Select(x => $"{x.Title}. {x.Summary}").ToList(), EmbedRole.Passage);
            for (var i = 0; i < vecs.Count; i++)
                if (Scale(EmbeddingMath.Cosine(topicVec, vecs[i]), w.TopicLow, w.TopicHigh) >= w.StrengthStrong)
                    related.Add(c.Experience[i]);
        }
        var minMonths = l.Requirements.Max(r => r.MinMonths) ?? 0;
        if (minMonths > 0)
        {
            var months = related.Sum(x => Months(x, today));
            parts.Add(Math.Min(1, months / (double)minMonths));
        }
        if (related.Count > 0)
        {
            var x = related[0];
            reason = $"İlgili deneyimin var: {x.Title}{(string.IsNullOrWhiteSpace(x.Organization) ? "" : ", " + x.Organization)}";
        }

        return (parts.Count == 0 ? 0.5 : parts.Average(), reason);
    }

    /// <summary>
    /// Profil uyumu (2.5): ilanın konusu (başlık + açıklamanın ilk N cümlesi) ile profilin bütün metinleri
    /// arasındaki kosinüslerden en yüksek K tanesinin ortalaması, profil eşikleriyle ölçeklenir.
    /// </summary>
    private (double? Value, string? Evidence, IReadOnlyList<string>? More, string? Part) ProfileTopic(CandidateInput c, ListingInput l, Evidence evidence, List<RequirementLine> lines)
    {
        if (embedder is null || !w.UseTopic) return (null, null, null, null);
        var units = evidence.InterestUnits.ToList();
        // Proje ve deneyim metni seyrelebilir: "Python ve Gemini API ile geliştirilen…", "web arayüzü entegrasyonu" gibi kısımlar
        // konuyu bulandırır. Açıksa adı tek başına ve/veya ad + her cümlesi ayrıca karşılaştırılır, en yakını sayılır (2.7.9 denemesi).
        void AddParts(string title, string? summary, string label, bool titleAlone)
        {
            if (string.IsNullOrWhiteSpace(title)) return;
            if (titleAlone && title.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).Length >= w.ProfileTitleMinWords)
                units.Add(new(title.Trim(), label));
            if (w.ProfileSentenceUnits && !string.IsNullOrWhiteSpace(summary))
            {
                var raw = w.ProfileSentenceSplitSemicolon ? Evidence.ProseSentences(summary) : NoSemicolonSentenceRegex().Split(summary);
                var sents = raw.Select(s => s.Trim()).Where(s => s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length >= w.ProfileSentenceMinWords).ToList();
                if (sents.Count > 1) foreach (var s in sents) units.Add(new($"{title.Trim()}. {s}", label));
            }
        }
        foreach (var p in c.Projects) AddParts(p.Title, p.Summary, $"“{p.Title}” projen", w.ProfileTitleUnits);
        foreach (var x in c.Experience) AddParts(x.Title, x.Summary, $"“{x.Title}” deneyimin", w.ProfileTitleUnits && w.ProfileExperienceTitles);
        if (w.ProfileIncludeEducation)
        {
            foreach (var e in c.Education.Where(e => !string.IsNullOrWhiteSpace(e.Field)))
                units.Add(new(e.Field!, $"eğitimin ({e.Field})"));
            if (!string.IsNullOrWhiteSpace(c.Department) && units.All(u => u.Text != c.Department))
                units.Add(new(c.Department, $"bölümün ({c.Department})"));
        }
        // Konu metni (hedef, tanıtım, tez, proje, deneyim) yoksa ölçülemez: nötr 0,5, açıklamada "ölçülemedi" (2.6.2).
        if (units.Count == 0) return (0.5, "", null, null);
        var (parts, titlePart) = ListingParts(l);
        var listingVecs = parts.Count == 1 ? [embedder.Embed(parts[0], EmbedRole.Query)] : embedder.EmbedMany(parts, EmbedRole.Query);
        var vecs = embedder.EmbedMany(units.Select(u => u.Text).ToList(), EmbedRole.Passage);
        var scored = vecs.Select((v, i) =>
            {
                var cosines = listingVecs.Select(lv => EmbeddingMath.Cosine(lv, v)).ToList();
                var bestPart = cosines.Select((cos, j) => (cos, j))
                    .Where(x => x.j != titlePart || cosines[0] >= w.ProfileListingTitleGate).MaxBy(x => x.cos);
                return (Cos: bestPart.cos, Part: bestPart.j, Unit: units[i]);
            })
            .OrderByDescending(x => x.Cos).ToList();
        var k = Math.Clamp(w.ProfileTopK, 1, scored.Count);
        var agg = scored.Take(k).Average(x => x.Cos);
        var top = scored[0];
        // Hedef, tanıtım ya da tez birkaç cümleyse açıklamada ilana en yakın cümlesi alıntılanır (ilk cümle çoğu zaman okul adıdır; 2.7).
        string LabelOf((double Cos, int Part, Evidence.Unit Unit) top)
        {
            var label = top.Unit.Label;
            if (top.Unit.Frame is { } frame)
            {
                var sents = Evidence.ProseSentences(top.Unit.Text).Select(s => s.Trim()).Where(s => s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length >= 3).ToList();
                // Okul ve bölüm cümlesi ("… Bilgisayar Mühendisliği 3. sınıf öğrencisiyim") konuyu anlatmaz; başka cümle varsa alıntılanmaz.
                var topical = sents.Where(s => !s.Contains("niversite", StringComparison.OrdinalIgnoreCase) && !GradeRegex().IsMatch(s)
                    && (c.Department.Length == 0 || !s.Contains(c.Department, StringComparison.OrdinalIgnoreCase))).ToList();
                if (topical.Count > 0) sents = topical;
                if (sents.Count == 1 && topical.Count == 1)
                    label = string.Format(frame, Evidence.Snip(sents[0], 90));
                else if (sents.Count > 1)
                {
                    var sv = embedder.EmbedMany(sents, EmbedRole.Passage);
                    var bi = sv.Select((v, i) => (Cos: EmbeddingMath.Cosine(listingVecs[top.Part], v), i)).MaxBy(x => x.Cos).i;
                    label = string.Format(frame, Evidence.Snip(sents[bi], 90));
                }
            }
            return label;
        }
        var label = LabelOf(top);
        var value = Scale(agg, w.ProfileLow ?? w.TopicLow, w.ProfileHigh ?? w.TopicHigh);
        // Ek gerekçeler (2.7.10, kullanıcı kararı 21.12): başka profil metinleri de Güçlü derecede yakınsa açıklamada onlar da
        // söylenir, toplam en çok ProfileMaxReasons. Orta derecede ek gerekçe yazılmaz: yargıçlı kümelerde Orta'nın alt ucu
        // ilgisiz kaynaklar getiriyordu (arıtma tesisi ilanına "Yaz stajyeri" deneyimi). Puan değişmez: konu uyumu yine en yakın
        // metinden gelir (toplamak aynı konuyu birkaç yerde yazan uzun profili ödüllendirirdi).
        List<string>? more = null;
        if (StrengthOf(value) == Strength.Strong && w.ProfileMaxReasons > 1)
            more = scored.Skip(1)
                .Where(x => StrengthOf(Scale(x.Cos, w.ProfileLow ?? w.TopicLow, w.ProfileHigh ?? w.TopicHigh)) == Strength.Strong)
                .DistinctBy(x => x.Unit.Label).Where(x => x.Unit.Label != top.Unit.Label)
                .Take(w.ProfileMaxReasons - 1).Select(LabelOf).ToList();

        // Sertifika (2.7.8, kullanıcı kararı 20.12): bu ilanda bir beceri satırına kanıt olmadıysa konu uyumuna sınırlı katkı verir;
        // katkı ilanla anlam yakınlığı oranında, en çok CertTopicCap. Beceriye kanıt olduysa çift sayılmasın diye konuya girmez.
        var fromCert = false;
        if (w.CertTopicCap > 0)
        {
            var certs = c.Certifications.Where(x => !string.IsNullOrWhiteSpace(x.Name) && !UsedBySkill(x, lines)).ToList();
            if (certs.Count > 0)
            {
                var cv = embedder.EmbedMany(certs.Select(x => x.Name).ToList(), EmbedRole.Passage);
                var bestCert = cv.Select((v, i) =>
                {
                    var cs = listingVecs.Select(lv => EmbeddingMath.Cosine(lv, v)).ToList();
                    return (Cos: cs.Where((x, j) => j != titlePart || cs[0] >= w.ProfileListingTitleGate).Max(), i);
                }).MaxBy(x => x.Cos);
                var certValue = w.CertTopicCap * Scale(bestCert.Cos, w.ProfileLow ?? w.TopicLow, w.ProfileHigh ?? w.TopicHigh);
                if (certValue > value) { value = certValue; label = $"“{Evidence.Snip(certs[bestCert.i].Name, 60)}” sertifikan"; more = null; fromCert = true; }
            }
        }
        // Düşük benzerlikte en yakın metnin ilana en yakın kısmı da alıntılanır (kullanıcı isteği 23.12). Tek kelime yazılmaz:
        // denemede ilanla ilgisiz kelimeler çıkıyordu (yönetmelik asistanına “ASP”). Yalnızca açıklama: puan metnin bütününden gelir.
        string? NearPart()
        {
            // Proje ve deneyimde tam cümle; hedef, tanıtım ve tezde virgülle ayrılan kısım (tek cümlede birçok alan sayılabiliyor).
            var pieces = (top.Unit.Frame is null ? Evidence.ProseSentences(top.Unit.Text) : PieceRegex().Split(top.Unit.Text)).Select(s => s.Trim(' ', '.', ',', ';'))
                .Where(s => s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length >= 3 && !GradeRegex().IsMatch(s)
                    && !s.Contains("niversite", StringComparison.OrdinalIgnoreCase)
                    && (c.Department.Length == 0 || !s.Contains(c.Department, StringComparison.OrdinalIgnoreCase))
                    && !label.Contains(s, StringComparison.Ordinal)).Distinct().ToList();
            if (pieces.Count == 0) return null;
            var pv = embedder.EmbedMany(pieces, EmbedRole.Passage);
            return Evidence.Snip(pieces[pv.Select((v, i) => (Cos: EmbeddingMath.Cosine(listingVecs[top.Part], v), i)).MaxBy(x => x.Cos).i], 140);
        }
        var part = !fromCert && value > 0 && StrengthOf(value) is not (Strength.Strong or Strength.Medium) ? NearPart() : null;
        return (value, label, more is { Count: > 0 } ? more : null, part);
    }

    /// <summary>Sertifika bu ilanda bir beceri satırının kanıtı mı (tam eşleşme, metinde geçme ya da anlamca yakınlık)?</summary>
    private static bool UsedBySkill(CertificationEntry cert, List<RequirementLine> lines) =>
        lines.Any(r => r.Value > 0 && (r.Evidence.Contains(cert.Name, StringComparison.Ordinal)
            || (cert.Skill is { } s && r.Source is { } src && SkillMatch.Matches(src, s) && r.Evidence.StartsWith("Sertifikan", StringComparison.Ordinal))
            || r.From == $"{Evidence.ShortTitle(cert.Name)} sertifikandan"));

    /// <summary>Deneme ilanlarının "Deneme: " ön eki konu karşılaştırmasına girmez.</summary>
    /// <summary>Konu uyumunda ilan tarafının sorgu metinleri (bütün ilan, başlık, pencere parçaları); titlePart başlığın sırası ya da -1.</summary>
    private (List<string> Parts, int TitlePart) ListingParts(ListingInput l)
    {
        var desc = l.Description ?? "";
        if (w.ProfileListingSentences > 0)
            desc = string.Join(". ", desc.Split(['.', '!', '?'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Take(w.ProfileListingSentences));
        var title = DemoPrefix(l.Title);
        // İlan metni: başlık + açıklamanın tamamı; pencere açıksa ayrıca başlık + art arda N cümlelik parçalar (2.7):
        // süre, saat ve çıktı cümleleri konuyu bulandırmasın, en konulu parça sayılsın.
        // Başlık ayrıca sorgu olursa (2.7.9) yalnızca bütün ilan metninin zaten yakın bulduğu metni yukarı taşıyabilir
        // (kapı ProfileListingTitleGate): kısa başlıkta "trafik" gibi tek kelime benzerliği eşleşme yaratmasın.
        var parts = new List<string> { $"{title}. {desc}".Trim(' ', '.') };
        var titlePart = -1;
        if (w.ProfileListingTitle && !string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(desc)) { titlePart = parts.Count; parts.Add(title.Trim()); }
        if (w.ProfileListingWindow > 0)
        {
            var sents = Evidence.Sentences(desc.Replace("\r", "").Replace("\n", " ")).Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
            for (var i = 0; i + w.ProfileListingWindow <= sents.Count; i++)
                parts.Add($"{title}. {string.Join(" ", sents.Skip(i).Take(w.ProfileListingWindow))}");
        }
        return (parts, titlePart);
    }

    /// <summary>
    /// İlan tarafının bütün gömme vektörlerini önceden hesaplar (gereksinim adları, ilan metni, konu parçaları), böylece
    /// öğrencinin ilk eşleşmesinde yalnızca kendi metinleri hesaplanır. Sonuç değişmez; yalnızca önbellek dolar.
    /// </summary>
    public void Warm(ListingInput l)
    {
        if (embedder is null) return;
        var reqs = l.Requirements.Where(r => !string.IsNullOrWhiteSpace(r.Skill)).Select(r => r.Skill).ToList();
        if (w.UseSemantic && reqs.Count > 0) embedder.EmbedMany(reqs, EmbedRole.Query);
        embedder.Embed($"{l.Title}. {l.Description}", EmbedRole.Query);
        if (w.ProfileFit && w.UseTopic) embedder.EmbedMany(ListingParts(l).Parts, EmbedRole.Query);
    }

    private static string DemoPrefix(string title) =>
        title.StartsWith("Deneme: ", StringComparison.Ordinal) ? title["Deneme: ".Length..] : title;

    private static int Months(ExperienceEntry x, DateOnly today)
    {
        if (x.StartYear is not int sy) return 0;
        var start = sy * 12 + (x.StartMonth ?? 1);
        var end = x.Current || x.EndYear is null ? today.Year * 12 + today.Month : x.EndYear.Value * 12 + (x.EndMonth ?? 12);
        return Math.Max(0, end - start + 1);
    }

    private (double Value, List<FitLine> Lines) Conditions(CandidateInput c, ListingInput l)
    {
        var lines = new List<FitLine>();
        double hours = 1;
        if (l.HoursPerWeek > 0)
        {
            hours = Math.Min(1, c.HoursPerWeek / (double)l.HoursPerWeek);
            lines.Add(c.HoursPerWeek >= l.HoursPerWeek
                ? new(FitKind.Yes, "Haftalık ayırabileceğin süre yetiyor", IsHours: true)
                : new(c.HoursPerWeek * 2 >= l.HoursPerWeek ? FitKind.Partial : FitKind.No,
                    $"İlan haftada {l.HoursPerWeek} saat istiyor, sen {c.HoursPerWeek} saat ayırabiliyorsun; bu açık toplam uyumu oranlı düşürür", IsHours: true));
        }

        double distance;
        if (l.WorkMode == WorkMode.Remote || l.Locations.Count == 0)
        {
            distance = 1;
            lines.Insert(0, new(FitKind.Yes, "İlan uzaktan, şehir sorun değil"));
        }
        else
        {
            var near = NearestLocation(c, l);
            var place = near.Location?.ToString() ?? "";
            if (near.Km is not double km)
            {
                distance = 0.5;
                lines.Insert(0, new(FitKind.Partial, $"İlan {place} konumunda; şehrinle uzaklık bilinmiyor"));
            }
            else if (km == 0)
            {
                distance = 1;
                lines.Insert(0, new(FitKind.Yes, $"İlan senin şehrinde: {place}"));
            }
            else
            {
                var lambda = l.WorkMode == WorkMode.Hybrid ? w.LambdaHybridKm : w.LambdaOnSiteKm;
                distance = Math.Exp(-km / lambda);
                var kmText = $"yaklaşık {Math.Max(10, Math.Round(km / 10) * 10):0} km";
                lines.Insert(0, near.Reachable
                    ? new(FitKind.Partial, l.WorkMode == WorkMode.Hybrid
                        ? $"İlan {place} konumunda, {kmText} uzakta; hibrit çalışmada gidip gelinebilir"
                        : $"İlan {place} konumunda, {kmText} uzakta; her gün gidip gelmen gerekir")
                    : new(FitKind.No, $"İlan {place} konumunda ({kmText}); taşınman gerekir"));
            }
        }
        // Saat ayrıca bütün puanı çarptığı için (S) F4'te yalnızca konum sayılabilir; satır açıklamada kalır.
        return (w.HoursInConditions ? (hours + distance) / 2 : distance, lines);
    }

    // ------------------------------------------------------------------ Metinler

    private Strength StrengthOf(double v) =>
        v >= w.StrengthStrong ? Strength.Strong : v >= w.StrengthMedium ? Strength.Medium : Strength.Weak;

    private List<string> StrengthsOf(List<FeatureScore> features, List<RequirementLine> lines, string? topicEvidence,
        string? backgroundReason, List<FitLine> conditions)
    {
        var options = new List<(double Points, string Text)>();
        foreach (var f in features.Where(f => f.Strength != Strength.Weak))
        {
            string? text = f.Key switch
            {
                "F1" => RequirementStrength(lines),
                "F2" => TopicStrength(topicEvidence),
                "F3" => backgroundReason,
                "F4" => conditions.All(x => x.Kind == FitKind.Yes)
                    ? string.Join("; ", conditions.Select(x => x.Text))
                    : null,
                _ => null,
            };
            if (text is not null) options.Add((f.Points, text));
        }
        return options.OrderByDescending(o => o.Points).Take(2).Select(o => o.Text).ToList();
    }

    private static string? RequirementStrength(List<RequirementLine> lines)
    {
        var req = lines.Where(x => x.Importance == Importance.Required).ToList();
        var met = req.Where(x => x.Mark != FitKind.No).ToList();
        if (met.Count == 0)
        {
            var pref = lines.Where(x => x.Mark != FitKind.No).ToList();
            return pref.Count == 0 ? null : $"Tercih edilen becerilerden sende olanlar: {JoinTr(pref.Select(Named).ToList())}";
        }
        var full = met.Where(x => x.Mark == FitKind.Yes).ToList();
        var part = met.Where(x => x.Mark == FitKind.Partial).ToList();
        if (part.Count == 0)
            return full.Count == req.Count
                ? $"Gerekli becerilerin hepsi sende var: {JoinTr(full.Select(Named).ToList())}"
                : $"Gerekli becerilerden sende olanlar: {JoinTr(full.Select(Named).ToList())}";
        var partText = $"kısmen olanlar: {JoinTr(part.Select(Named).ToList())}";
        return full.Count == 0
            ? $"Gerekli becerilerden {partText}"
            : $"Gerekli becerilerden sende olanlar: {JoinTr(full.Select(Named).ToList())}; {partText}";
    }

    /// <summary>F2 güçlü yanı. En yakın metin eğitim alanı ya da bölümse "ilgi alanın" denmez (2.6).</summary>
    private static string? TopicStrength(string? evidence)
    {
        if (evidence is null) return null;
        foreach (var (prefix, phrase) in new[] { ("eğitimin (", "eğitim alanınla"), ("bölümün (", "bölümünle") })
            if (evidence.StartsWith(prefix, StringComparison.Ordinal) && evidence.EndsWith(')'))
                return $"İlanın konusu {phrase} ilgili: {evidence[prefix.Length..^1]}";
        return $"İlanın konusu {With(evidence)} ilgili";
    }

    /// <summary>"“X” projen" → "“X” projenle"; hedef, tez, tanıtım ve deneyim etiketleri için de.</summary>
    private static string With(string label)
    {
        foreach (var (end, with) in new[] { ("projen", "projenle"), ("deneyimin", "deneyiminle"), ("hedefin", "hedefinle"), ("tezin", "tezinle"), ("tanıtımın", "tanıtımınla"), ("sertifikan", "sertifikanla") })
            if (label.EndsWith(end, StringComparison.Ordinal)) return label[..^end.Length] + with;
        return label;
    }

    /// <summary>Düşük benzerlikte kısa ad: "“X” projenle"; uzun alıntılı hedef, tanıtım ve tez yalnızca "hedefinle".</summary>
    private static string WithShort(string label)
    {
        foreach (var with in new[] { "hedefin", "tanıtımın", "tezin" })
            if (label.EndsWith(with, StringComparison.Ordinal)) return With(with);
        var named = With(label);
        return named == label ? $"{label} ile" : named;
    }

    /// <summary>
    /// Profil uyumu satırı (2.6.1): F2'nin gücü ve ilanın konusuna en yakın profil metni.
    /// "eğitimin (X)" etiketi "eğitim alanın (X)" olarak yazılır.
    /// </summary>
    internal static FitLine ProfileLineOf(Strength strength, string evidence, double value = 0, IReadOnlyList<string>? more = null, string? part = null)
    {
        if (evidence.Length == 0)
            return new(FitKind.Partial, "Profilinde hedef, tanıtım, tez, proje ya da deneyim yazılı olmadığı için konu uyumu ölçülemedi ve orta sayıldı. Bunları eklersen ilanlar konuna göre de sıralanır.");
        var near = evidence.StartsWith("eğitimin (", StringComparison.Ordinal) ? "eğitim alanın" + evidence["eğitimin".Length..] : evidence;
        var hint = part is null ? "" : $" (ilana en yakın kısmı: “{part}”)";
        return strength switch
        {
            Strength.Strong when more is { Count: > 0 } => new(FitKind.Yes, $"İlanın konusu {JoinTr([With(near), .. more.Select(With)])} güçlü biçimde örtüşüyor."),
            Strength.Strong => new(FitKind.Yes, $"İlanın konusu {With(near)} güçlü biçimde örtüşüyor."),
            Strength.Medium => new(FitKind.Partial, $"İlanın konusuna en yakın olan {near}, ama konuları yalnızca kısmen benziyor; daha yakın bir proje, deneyim ya da hedef görünmüyor."),
            // Zayıf konu uyumu eksik değildir: yalnızca ek artı yoktur (2.7, kullanıcı kararı 20.12).
            // Zayıfken de puan varsa kaynağı olan metin söylenir (kullanıcı kararı 23.12; öğrenci artık puanı gördüğü için). Cümle
            // benzerliğin düşük olduğunu açıkça yazar; hedef, tanıtım ve tez alıntılanmaz. Puan 0 ise ad yazılmaz.
            // Sertifika yalnızca sınırlı katkı verebilir (en çok CertTopicCap); bunu söyler (2.7.8).
            _ when near.EndsWith("sertifikan", StringComparison.Ordinal) => new(FitKind.Neutral,
                $"Profilinde ilanın konusuna yakın bir proje, deneyim ya da hedef görünmüyor; en yakını bir sertifikan. Sertifikalar konu uyumuna yalnızca küçük bir katkı verir. Konuya yakın bir proje, deneyim ya da hedef uyumu daha çok yükseltir."),
            _ => new(FitKind.Neutral, value > 0
                ? $"Profilinde ilanın konusuna yakın bir proje, deneyim ya da hedef görünmüyor. Bu küçük puan, en yakın metin olan {WithShort(near)} arasındaki düşük benzerlikten geliyor{hint}. Bu başlık ek bir artıdır: konuya daha yakın bir proje, deneyim ya da hedef uyumu yükseltir."
                : $"Profilinde ilanın konusuna yakın bir proje, deneyim ya da hedef görünmüyor. Bu başlık ek bir artıdır: konuya yakın bir proje, deneyim ya da hedef uyumu yükseltir."),
        };
    }

    /// <summary>Not ortalaması cümlesi ("3.59/4.00 ortalamamla", "GPA 3,2") konuyu anlatmaz; alıntılanmaz (2.8).</summary>
    [GeneratedRegex(@"ortalama|\bGPA\b|\bAGNO\b|\d[.,]\d{1,2}\s*/\s*[45]", RegexOptions.IgnoreCase)]
    private static partial Regex GradeRegex();

    /// <summary>Alıntı parçası: cümle sonu, noktalı virgül ya da virgül (ondalık sayıda bölmez).</summary>
    [GeneratedRegex(@"(?<=[.!?;,])\s+")]
    private static partial Regex PieceRegex();

    /// <summary>Konu uyumu cümle birimi: noktalı virgülde bölmez, sayıdan sonraki nokta cümle sonu sayılmaz.</summary>
    [GeneratedRegex(@"(?<=(?<!\d)[.!?])\s+")]
    private static partial Regex NoSemicolonSentenceRegex();

    private static string Named(RequirementLine x) => x.Kind switch
    {
        MatchKind.Ontology when x.Source is { } s && SkillOntology.IsNarrowerThan(x.Skill, s) => $"{x.Skill} (genel becerinden: {s})",
        MatchKind.Ontology when x.Source is { } s && SkillOntology.IsNarrowerThan(s, x.Skill) => $"{x.Skill} ({s} üzerinden)",
        MatchKind.Ontology => $"{x.Skill} (yakın beceriyle)",
        MatchKind.Semantic => x.From is { } f ? $"{x.Skill} ({f})" : $"{x.Skill} (profilindeki bir metinden)",
        _ => x.Skill,
    };

    /// <summary>"Gerekli 3 becerinin 3'ü sende (biri kısmen), tercih edilen 2 becerinin 1'i sende."</summary>
    internal static string SummaryLine(IReadOnlyList<RequirementLine> lines)
    {
        if (lines.Count == 0) return "İlan belirli bir beceri istemiyor.";
        var parts = new List<string>();
        foreach (var imp in new[] { Importance.Required, Importance.Preferred })
        {
            var group = lines.Where(x => x.Importance == imp).ToList();
            if (group.Count == 0) continue;
            var met = group.Count(x => x.Mark != FitKind.No);
            var partial = group.Count(x => x.Mark == FitKind.Partial);
            var name = imp == Importance.Required ? "gerekli" : "tercih edilen";
            var text = met == 0
                ? $"{name} {group.Count} becerinin hiçbiri sende görünmüyor"
                : $"{name} {group.Count} becerinin {Possessive(met)} sende var";
            if (partial > 0) text += $" ({PartialWord(partial)} kısmen)";
            parts.Add(text);
        }
        var s = string.Join(", ", parts) + ".";
        return char.ToUpper(s[0], Catalog.Tr) + s[1..];
    }

    private static string LowFitDetail(IReadOnlyList<RequirementLine> lines, string summary)
    {
        var missing = lines.Where(x => x.Importance == Importance.Required && x.Mark == FitKind.No).Select(x => x.Skill).ToList();
        var head = summary.TrimEnd('.');
        return missing.Count == 0 ? head + "." : $"{head}; {JoinTr(missing.Take(3).ToList())} eksik.";
    }

    /// <summary>Sayı + iyelik eki: 1'i, 2'si, 3'ü, 4'ü, 5'i, 6'sı, 7'si, 8'i, 9'u, 10'u.</summary>
    internal static string Possessive(int n)
    {
        var last = n % 10;
        var suffix = n % 10 == 0 && n > 0
            ? (n % 100) switch { 10 => "u", 20 => "si", 30 => "u", 40 => "ı", 50 => "si", 60 => "ı", 70 => "i", 80 => "i", 90 => "ı", _ => "ü" }
            : last switch { 1 => "i", 2 => "si", 3 => "ü", 4 => "ü", 5 => "i", 6 => "sı", 7 => "si", 8 => "i", 9 => "u", _ => "ı" };
        return $"{n}'{suffix}";
    }

    private static string PartialWord(int n) => n switch
    {
        1 => "biri", 2 => "ikisi", 3 => "üçü", 4 => "dördü", 5 => "beşi", _ => Possessive(n),
    };

    internal static string JoinTr(IReadOnlyList<string> items) =>
        items.Count <= 1
            ? items.FirstOrDefault() ?? ""
            : string.Join(", ", items.Take(items.Count - 1)) + " ve " + items[^1];

    private static double Scale(double x, double low, double high) =>
        high <= low ? (x >= high ? 1 : 0) : Math.Clamp((x - low) / (high - low), 0, 1);

    /// <summary>
    /// Anlamca eşleşen cümlede gereksinime en yakın bir ya da iki kelime (en yakına 0,05'ten fazla uzak olmayan ikincisi).
    /// Birim zaten kısa bir adsa (katalog dışı beceri) boş döner, eski alıntı kullanılır. Kelime vektörleri önbellekten gelir.
    /// </summary>
    private List<string> NearWords(float[] reqVec, string text)
    {
        if (embedder is null) return [];
        var words = WordRegex().Matches(text).Select(m => m.Value.Trim('\'', '’', '-'))
            .Where(x => x.Length >= 3 && !StopWords.Contains(x.ToLower(Tr)))
            .DistinctBy(x => x.ToLower(Tr)).ToList();
        if (words.Count < 4) return [];
        var vecs = embedder.EmbedMany(words, EmbedRole.Passage);
        var scored = vecs.Select((v, i) => (Cos: EmbeddingMath.Cosine(reqVec, v), Word: words[i])).OrderByDescending(x => x.Cos).ToList();
        return scored.Take(2).Where((x, i) => i == 0 || x.Cos >= scored[0].Cos - 0.05).Select(x => x.Word).ToList();
    }

    private static readonly string[] GenericStems =
    [
        "analiz", "deney", "test", "ölçüm", "ölçme", "yöntem", "model", "sistem", "tasarım", "tasarla", "uygulama", "geliştir",
        "veri", "çalışma", "araştırma", "süreç", "yönetim", "işlem", "hesapla", "değerlendir", "program", "teknik", "inceleme",
    ];

    private static bool IsGenericWord(string word)
    {
        var lw = word.ToLower(Tr);
        return GenericStems.Any(s => lw.StartsWith(s, StringComparison.Ordinal));
    }

    private static readonly System.Globalization.CultureInfo Tr = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");

    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "bir", "ve", "ile", "için", "bu", "şu", "olan", "olarak", "gibi", "daha", "çok", "en", "da", "de", "ya", "veya", "ise", "her",
        "kullanılarak", "kullanarak", "geliştirilen", "geliştirdim", "geliştirildi", "tabanlı", "amacıyla", "üzerine", "üzerinde",
        "içerir", "sahip", "yapılan", "yaptım", "çalıştım", "çalışılmıştır", "kapsamında", "proje", "projesi", "platformudur",
        "uygulamasıdır", "sistemidir", "aracıdır", "the", "and", "with", "for", "using",
    };

    [GeneratedRegex(@"\p{L}[\p{L}\p{N}'’-]*")]
    private static partial Regex WordRegex();

    private static string Shorten(string s, int max) => s.Length <= max ? s : s[..(max - 1)].TrimEnd() + "…";

    // ------------------------------------------------------------------ Kanıt birimleri

    /// <summary>Adayın kanıt birimleri. Hedef ve tanıtım beceri kanıtı sayılmaz, yalnızca konu uyumunda (F2) kullanılır.</summary>
    private sealed partial class Evidence
    {
        /// <param name="Name">Öğrencinin yazdığı ad (eşleştirmede).</param><param name="Shown">Açıklamada gösterilen ad: katalogdaki yazımı (2.7).</param>
        public record Skill(string Name, string Label, string Shown);
        /// <param name="From">Kanıtın kaynağı, ayrılma hâlinde ("Routiva projenden"): özetteki "(… projenden)" için (2.7).</param>
        /// <param name="IsTitle">Yalnızca bir proje ya da deneyim adı: anlamca yakınlığı "kısmen" saydırmaz (2.7).</param>
        /// <param name="Frame">Konu birimi çok cümleliyse açıklamadaki alıntının kalıbı ("“{0}” hedefin"); en yakın cümle yerleşir (2.7).</param>
        public record Unit(string Text, string Label, string? From = null, bool IsTitle = false, string? Frame = null);

        public List<Skill> ExplicitSkills { get; } = [];
        public List<LanguageEntry> Languages { get; } = [];
        /// <summary>Beceri adının aranacağı metinler (deneyim, proje, tez, sertifika).</summary>
        public List<Unit> Texts { get; } = [];
        /// <summary>Anlamsal eşleştirmenin kanıtları: cümleler ve katalog dışı beceri adları.</summary>
        public List<Unit> SemanticUnits { get; } = [];
        /// <summary>Konu uyumu birimleri: hedef, tanıtım, tez, proje ve deneyim.</summary>
        public List<Unit> InterestUnits { get; } = [];

        public static Evidence From(CandidateInput c)
        {
            var e = new Evidence();
            foreach (var s in c.Skills.Where(s => !string.IsNullOrWhiteSpace(s)))
                e.ExplicitSkills.Add(new(s, "Becerilerinde var", SkillOntology.DisplayName(s)));
            foreach (var p in c.Projects)
                foreach (var s in p.Skills.Where(s => !string.IsNullOrWhiteSpace(s)))
                    e.ExplicitSkills.Add(new(s, $"“{p.Title}” projende kullanmışsın", SkillOntology.DisplayName(s)));
            foreach (var cert in c.Certifications.Where(x => !string.IsNullOrWhiteSpace(x.Skill)))
                e.ExplicitSkills.Add(new(cert.Skill!, $"Sertifikan var: {cert.Name}", SkillOntology.DisplayName(cert.Skill!)));
            e.Languages.AddRange(c.Languages.Where(l => !string.IsNullOrWhiteSpace(l.Name)));

            foreach (var x in c.Experience)
                e.AddText($"{x.Title}. {x.Summary}", $"Deneyimin ({x.Title}{(string.IsNullOrWhiteSpace(x.Organization) ? "" : ", " + x.Organization)})",
                    $"{ShortTitle(x.Title)} deneyiminden", x.Title);
            foreach (var p in c.Projects)
                e.AddText($"{p.Title}. {p.Summary}", $"“{p.Title}” projen", $"{ShortTitle(p.Title)} projenden", p.Title);
            foreach (var ed in c.Education.Where(x => !string.IsNullOrWhiteSpace(x.Thesis)))
                e.AddText(ed.Thesis!, "Tezin", "tezinden");
            foreach (var cert in c.Certifications)
                e.AddText(cert.Name, $"Sertifikan ({cert.Name})", $"{ShortTitle(cert.Name)} sertifikandan");
            foreach (var s in e.ExplicitSkills.Where(s => !SkillOntology.Knows(s.Name)).DistinctBy(s => s.Name))
                e.SemanticUnits.Add(new(s.Name, s.Label + $" ({s.Name})", $"{s.Name} becerinden"));

            if (!string.IsNullOrWhiteSpace(c.Goal)) e.InterestUnits.Add(new(c.Goal, $"“{Snip(c.Goal)}” hedefin", Frame: "“{0}” hedefin"));
            if (!string.IsNullOrWhiteSpace(c.Bio)) e.InterestUnits.Add(new(c.Bio!, $"“{Snip(c.Bio!)}” tanıtımın", Frame: "“{0}” tanıtımın"));
            foreach (var ed in c.Education.Where(x => !string.IsNullOrWhiteSpace(x.Thesis)))
                e.InterestUnits.Add(new(ed.Thesis!, $"“{Snip(ed.Thesis!)}” tezin", Frame: "“{0}” tezin"));
            foreach (var p in c.Projects)
                e.InterestUnits.Add(new($"{p.Title}. {p.Summary}", $"“{p.Title}” projen"));
            foreach (var x in c.Experience)
                e.InterestUnits.Add(new($"{x.Title}. {x.Summary}", $"“{x.Title}” deneyimin"));
            return e;
        }

        /// <summary>Açıklamada gösterilecek kısa alıntı: ilk <paramref name="max"/> karakter, sözcük sınırında.</summary>
        internal static string Snip(string s, int max = 60)
        {
            s = s.Trim();
            if (s.Length <= max) return s.TrimEnd('.');
            var cut = s.LastIndexOf(' ', max);
            return s[..(cut > max / 2 ? cut : max)].TrimEnd(',', ';', '.') + "…";
        }

        /// <summary>Kaynak adının kısası: "Routiva: Harita Tabanlı …" → "Routiva".</summary>
        internal static string ShortTitle(string title)
        {
            var t = title.Trim();
            var colon = t.IndexOf(':');
            if (colon is > 1 and <= 40) t = t[..colon];
            return Snip(t, 40);
        }

        private void AddText(string text, string label, string from, string? title = null)
        {
            text = text.Trim(' ', '.');
            if (text.Length == 0) return;
            Texts.Add(new(text, label, from));
            var titleKey = title is null ? null : title.Trim(' ', '.');
            foreach (var sentence in Sentences(text))
            {
                var s = sentence.Trim();
                if (s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length >= 2)
                    SemanticUnits.Add(new(s, label, from, IsTitle: titleKey is not null && s.Trim(' ', '.') == titleKey));
            }
        }

        internal static string[] Sentences(string text) => SentenceRegex().Split(text);

        /// <summary>Alıntı için cümleler: sayıdan sonraki nokta ("3. sınıf", "2. dönem") cümle sonu sayılmaz.</summary>
        internal static string[] ProseSentences(string text) => ProseSentenceRegex().Split(text);

        [GeneratedRegex(@"(?<=(?<!\d)[.!?;])\s+")]
        private static partial Regex ProseSentenceRegex();

        [GeneratedRegex(@"(?<=[.!?;])\s+")]
        private static partial Regex SentenceRegex();
    }
}
