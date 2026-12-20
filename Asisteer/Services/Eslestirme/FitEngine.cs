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
                sm += weight * line.Value;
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
        string? topicEvidence = null;
        if (w.ProfileFit)
            (f2, topicEvidence) = ProfileTopic(c, l, evidence);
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
        if (f2 is double v2) feats.Add(("F2", w.ProfileFit ? "Profil uyumu" : "Proje konusu", w.WTopic, v2));
        if (!w.ProfileFit) feats.Add(("F3", "Düzey ve bölüm", w.WBackground, f3));
        feats.Add(("F4", "Konum", w.WConditions, f4));
        var totalW = feats.Sum(f => f.Weight);
        var features = feats.Select(f =>
        {
            var max = 100 * f.Weight / totalW;
            // Ceza yalnızca gereksinim puanına (F1) uygulanır.
            var factor = (f.Key == "F1" ? penalty : 1) * hoursFactor;
            return new FeatureScore(f.Key, f.Name, f.Value, max * factor * f.Value, max, StrengthOf(f.Value));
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
        FitLine? profileLine = f2 is double t && topicEvidence is not null ? ProfileLineOf(StrengthOf(t), topicEvidence) : null;
        if (topicEvidence == "") topicEvidence = null;   // ölçülemedi: güçlü yan olarak yazılmaz

        var suggestions = new List<string>();
        foreach (var line in lines.Where(x => x.Mark == FitKind.No).OrderBy(x => x.Importance))
            suggestions.Add($"{line.Skill} eklemek bu ilan için uyumunu artırır.");
        foreach (var line in lines.Where(x => x.Mark == FitKind.Partial && x.Kind == MatchKind.Semantic))
            suggestions.Add($"{line.Skill} adı profilinde geçmiyor; kullandıysan becerilerine ekle.");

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
        (double Value, MatchKind Kind, string Evidence, string? Source) best = (0, MatchKind.None, "Profilinde karşılığı bulunamadı", null);

        void Offer(double value, MatchKind kind, string text, string? source = null)
        {
            if (value > best.Value + 1e-9) best = (value, kind, text, source);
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
                    if (Mentions(t.Text, r.Skill, w.UseTextAliases)) { Offer(1, MatchKind.Exact, $"{t.Label} içinde geçiyor"); break; }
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
                Offer(wp, MatchKind.Ontology, OntologyText(s.Name, r.Skill), s.Name);
            }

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
                var v = cap * Scale(bestCos, w.SemanticLow, w.SemanticHigh);
                if (v > 0)
                {
                    var u = ev.SemanticUnits[bestIdx];
                    Offer(v, MatchKind.Semantic, $"Adı geçmiyor; anlamca en yakın kanıt {u.Label}: “{Shorten(u.Text, 110)}”");
                }
            }
        }

        var mark = best.Value >= w.FullAt ? FitKind.Yes : best.Value >= w.MissingBelow ? FitKind.Partial : FitKind.No;
        // Eksik satırında zayıf anlamsal alıntı gösterilmez (alakasız görünür); yakın/genel beceri ise kendi gerekçesiyle yazılır.
        var evidenceText = mark != FitKind.No ? best.Evidence
            : best.Kind == MatchKind.Ontology ? best.Evidence
            : $"Profilinde {r.Skill} ya da ona yakın bir beceri görünmüyor";
        return new RequirementLine(r.Skill, r.Importance, Math.Round(best.Value, 4), best.Kind, mark, evidenceText) { Source = best.Source };
    }

    private static string OntologyText(string have, string want)
    {
        if (SkillOntology.IsNarrowerThan(have, want)) return $"Profilinde {have} var; {have}, {want} kapsamında bir beceri";
        // Neden tam sayılmadığı satırın kendisinde yazılır: istenen beceri ayrıca yazmıyor (kullanıcı kararı 20.12).
        if (SkillOntology.IsNarrowerThan(want, have))
            return SkillOntology.IsNamedTool(want)
                ? $"Profilinde daha genel olan {have} var; {want} ayrıca yazmıyor, alanı bilmek bu aracı kullandığını göstermez"
                : SkillOntology.StepsBelow(want, have) >= 2
                    ? $"Profilinde yalnızca genel bir alan olarak {have} var; {want} çok daha özel bir konu ve ayrıca yazmıyor"
                    : $"Profilinde daha genel olan {have} var; {want} ayrıca yazmıyor";
        var parent = SkillOntology.CommonParent(have, want);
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
    private (double? Value, string? Evidence) ProfileTopic(CandidateInput c, ListingInput l, Evidence evidence)
    {
        if (embedder is null || !w.UseTopic) return (null, null);
        var units = evidence.InterestUnits.ToList();
        if (w.ProfileIncludeEducation)
        {
            foreach (var e in c.Education.Where(e => !string.IsNullOrWhiteSpace(e.Field)))
                units.Add(new(e.Field!, $"eğitimin ({e.Field})"));
            if (!string.IsNullOrWhiteSpace(c.Department) && units.All(u => u.Text != c.Department))
                units.Add(new(c.Department, $"bölümün ({c.Department})"));
        }
        // Konu metni (hedef, tanıtım, tez, proje, deneyim) yoksa ölçülemez: nötr 0,5, açıklamada "ölçülemedi" (2.6.2).
        if (units.Count == 0) return (0.5, "");
        var desc = l.Description ?? "";
        if (w.ProfileListingSentences > 0)
            desc = string.Join(". ", desc.Split(['.', '!', '?'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Take(w.ProfileListingSentences));
        var listingVec = embedder.Embed($"{l.Title}. {desc}".Trim(' ', '.'), EmbedRole.Query);
        var vecs = embedder.EmbedMany(units.Select(u => u.Text).ToList(), EmbedRole.Passage);
        var scored = vecs.Select((v, i) => (Cos: EmbeddingMath.Cosine(listingVec, v), Unit: units[i]))
            .OrderByDescending(x => x.Cos).ToList();
        var k = Math.Clamp(w.ProfileTopK, 1, scored.Count);
        var agg = scored.Take(k).Average(x => x.Cos);
        return (Scale(agg, w.ProfileLow ?? w.TopicLow, w.ProfileHigh ?? w.TopicHigh), scored[0].Unit.Label);
    }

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
                ? new(FitKind.Yes, "Haftalık ayırabileceğin süre yetiyor")
                : new(c.HoursPerWeek * 2 >= l.HoursPerWeek ? FitKind.Partial : FitKind.No,
                    $"İlan haftada {l.HoursPerWeek} saat istiyor, sen {c.HoursPerWeek} saat ayırabiliyorsun"));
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
                ? $"Gerekli becerilerin hepsi sende: {JoinTr(full.Select(Named).ToList())}"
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
        foreach (var (end, with) in new[] { ("projen", "projenle"), ("deneyimin", "deneyiminle"), ("hedefin", "hedefinle"), ("tezin", "tezinle"), ("tanıtımın", "tanıtımınla") })
            if (label.EndsWith(end, StringComparison.Ordinal)) return label[..^end.Length] + with;
        return label;
    }

    /// <summary>
    /// Profil uyumu satırı (2.6.1): F2'nin gücü ve ilanın konusuna en yakın profil metni.
    /// "eğitimin (X)" etiketi "eğitim alanın (X)" olarak yazılır.
    /// </summary>
    internal static FitLine ProfileLineOf(Strength strength, string evidence)
    {
        if (evidence.Length == 0)
            return new(FitKind.Partial, "Profilinde hedef, tanıtım, tez, proje ya da deneyim yazılı olmadığı için konu uyumu ölçülemedi ve orta sayıldı. Bunları eklersen ilanlar konuna göre de sıralanır.");
        var near = evidence.StartsWith("eğitimin (", StringComparison.Ordinal) ? "eğitim alanın" + evidence["eğitimin".Length..] : evidence;
        return strength switch
        {
            Strength.Strong => new(FitKind.Yes, $"İlanın konusu {With(near)} güçlü biçimde örtüşüyor."),
            Strength.Medium => new(FitKind.Partial, $"İlanın konusuna en yakın olan {near}, ama konuları yalnızca kısmen benziyor; daha yakın bir proje, deneyim ya da hedef görünmüyor."),
            _ => new(FitKind.No, $"Projelerinde, deneyimlerinde, tezinde ve hedefinde ilanın konusuna yakın bir şey görünmüyor; en yakın olan {near}, ama konusu farklı."),
        };
    }

    private static string Named(RequirementLine x) => x.Kind switch
    {
        MatchKind.Ontology when x.Source is { } s && SkillOntology.IsNarrowerThan(x.Skill, s) => $"{x.Skill} (genel becerinden: {s})",
        MatchKind.Ontology when x.Source is { } s && SkillOntology.IsNarrowerThan(s, x.Skill) => $"{x.Skill} ({s} üzerinden)",
        MatchKind.Ontology => $"{x.Skill} (yakın beceriyle)",
        MatchKind.Semantic => $"{x.Skill} (deneyiminden)",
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
                : $"{name} {group.Count} becerinin {Possessive(met)} sende";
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

    private static string Shorten(string s, int max) => s.Length <= max ? s : s[..(max - 1)].TrimEnd() + "…";

    // ------------------------------------------------------------------ Kanıt birimleri

    /// <summary>Adayın kanıt birimleri. Hedef ve tanıtım beceri kanıtı sayılmaz, yalnızca konu uyumunda (F2) kullanılır.</summary>
    private sealed partial class Evidence
    {
        public record Skill(string Name, string Label);
        public record Unit(string Text, string Label);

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
                e.ExplicitSkills.Add(new(s, "Profilinde yazılı"));
            foreach (var p in c.Projects)
                foreach (var s in p.Skills.Where(s => !string.IsNullOrWhiteSpace(s)))
                    e.ExplicitSkills.Add(new(s, $"“{p.Title}” projende kullanmışsın"));
            foreach (var cert in c.Certifications.Where(x => !string.IsNullOrWhiteSpace(x.Skill)))
                e.ExplicitSkills.Add(new(cert.Skill!, $"Sertifikan var: {cert.Name}"));
            e.Languages.AddRange(c.Languages.Where(l => !string.IsNullOrWhiteSpace(l.Name)));

            foreach (var x in c.Experience)
                e.AddText($"{x.Title}. {x.Summary}", $"Deneyimin ({x.Title}{(string.IsNullOrWhiteSpace(x.Organization) ? "" : ", " + x.Organization)})");
            foreach (var p in c.Projects)
                e.AddText($"{p.Title}. {p.Summary}", $"“{p.Title}” projen");
            foreach (var ed in c.Education.Where(x => !string.IsNullOrWhiteSpace(x.Thesis)))
                e.AddText(ed.Thesis!, "Tezin");
            foreach (var cert in c.Certifications)
                e.AddText(cert.Name, $"Sertifikan ({cert.Name})");
            foreach (var s in e.ExplicitSkills.Where(s => !SkillOntology.Knows(s.Name)).DistinctBy(s => s.Name))
                e.SemanticUnits.Add(new(s.Name, s.Label + $" ({s.Name})"));

            if (!string.IsNullOrWhiteSpace(c.Goal)) e.InterestUnits.Add(new(c.Goal, $"“{Snip(c.Goal)}” hedefin"));
            if (!string.IsNullOrWhiteSpace(c.Bio)) e.InterestUnits.Add(new(c.Bio!, $"“{Snip(c.Bio!)}” tanıtımın"));
            foreach (var ed in c.Education.Where(x => !string.IsNullOrWhiteSpace(x.Thesis)))
                e.InterestUnits.Add(new(ed.Thesis!, $"“{Snip(ed.Thesis!)}” tezin"));
            foreach (var p in c.Projects)
                e.InterestUnits.Add(new($"{p.Title}. {p.Summary}", $"“{p.Title}” projen"));
            foreach (var x in c.Experience)
                e.InterestUnits.Add(new($"{x.Title}. {x.Summary}", $"“{x.Title}” deneyimin"));
            return e;
        }

        /// <summary>Açıklamada gösterilecek kısa alıntı: ilk 60 karakter, sözcük sınırında.</summary>
        private static string Snip(string s)
        {
            s = s.Trim();
            if (s.Length <= 60) return s.TrimEnd('.');
            var cut = s.LastIndexOf(' ', 60);
            return s[..(cut > 30 ? cut : 60)].TrimEnd(',', ';', '.') + "…";
        }

        private void AddText(string text, string label)
        {
            text = text.Trim(' ', '.');
            if (text.Length == 0) return;
            Texts.Add(new(text, label));
            foreach (var sentence in SentenceRegex().Split(text))
            {
                var s = sentence.Trim();
                if (s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length >= 2) SemanticUnits.Add(new(s, label));
            }
        }

        [GeneratedRegex(@"(?<=[.!?;])\s+")]
        private static partial Regex SentenceRegex();
    }
}
