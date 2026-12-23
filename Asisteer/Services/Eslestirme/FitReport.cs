namespace Asisteer.Services;

/// <summary>Gereksinimi karşılayan eşleştirici.</summary>
public enum MatchKind { None = 0, Exact = 1, Ontology = 2, Semantic = 3 }

/// <summary>Uyum başlığının sözel değeri (öğrenciye sayı yerine gösterilir).</summary>
public enum Strength { Strong, Medium, Weak }

/// <summary>Bir gereksinimin sonucu: değeri m(r), işareti (✓ ~ ✗) ve kanıtı.</summary>
public sealed record RequirementLine(
    string Skill,
    Importance Importance,
    double Value,
    MatchKind Kind,
    FitKind Mark,
    string Evidence)
{
    public string ImportanceLabel => Importance == Importance.Required ? "Gerekli" : "Tercih edilen";

    /// <summary>
    /// "≈ Uzak": eksik sayılır (gerekliyse karşılanmamış), ama yakın/genel beceri ya da uzak bir anlam benzerliği puana küçük
    /// katkı verir. ✗ yalnızca hiç katkı yoksa (✗ görüp puan gelmesi çelişkili okunuyordu; 2.7.6, kullanıcı kararı 20.12).
    /// </summary>
    public bool IsFar => Mark == FitKind.No && Value >= FitWeights.Default.FarFrom;

    /// <summary>Gereksinimi karşılayan öğrenci becerisi (tam ya da ontoloji eşleşmesinde); metin/anlamsal kanıtta null.</summary>
    public string? Source { get; init; }

    /// <summary>Metin ya da anlamsal kanıtın kaynağı, ayrılma hâlinde ("Routiva projenden"); eski raporlarda null (2.7).</summary>
    public string? From { get; init; }
}

/// <summary>Bir özellik grubunun değeri, puana katkısı (C dahil) ve en yüksek olası katkısı.</summary>
public sealed record FeatureScore(string Key, string Name, double Value, double Points, double MaxPoints, Strength Strength);

/// <summary>
/// Bir öğrenci–ilan çiftinin uyum raporu. Puan, etiket, özet, gerekçeler ve eksikler aynı hesaptan gelir
/// (sadakat: <see cref="Features"/>'ın puan katkılarının toplamı <see cref="Score"/>'a eşittir).
/// </summary>
public sealed record FitReport
{
    public string EngineVersion { get; init; } = "";

    /// <summary>Kesin koşullar sağlanıyor mu (düzey, bölüm, çalışma şekli, konum, son tarih).</summary>
    public bool Eligible { get; init; }
    /// <summary>Başvuramıyorsa nedeni ("Başvuramazsın: …" satırında).</summary>
    public string? BlockReason { get; init; }

    public double Score { get; init; }
    /// <summary><see cref="FitScale"/> kademesi: Çok uyumlu, Uyumlu, Kısmen uyumlu, Düşük uyum.</summary>
    public int Band { get; init; } = FitScale.None;
    public string BandLabel => FitScale.Label(Band);

    /// <summary>Karşılanmayan Gerekli gereksinimler için çarpan C.</summary>
    public double Penalty { get; init; } = 1;
    /// <summary>Saat çarpanı (öğrencinin saati / ilanın saati, en çok 1); bütün puanı çarpar. Eski raporlarda 1.</summary>
    public double HoursFactor { get; init; } = 1;
    /// <summary>Puan etiket tavanıyla sınırlandıysa sebebi ("2 gerekli beceri eksik"); yoksa null.</summary>
    public string? CapNote { get; init; }
    public int MissingRequired { get; init; }

    public IReadOnlyList<FeatureScore> Features { get; init; } = [];
    public IReadOnlyList<RequirementLine> Requirements { get; init; } = [];

    /// <summary>"Gerekli 3 becerinin 3'ü sende (biri kısmen), tercih edilen 2 becerinin 1'i sende."</summary>
    public string Summary { get; init; } = "";
    /// <summary>Puana en çok katkı yapan iki gerekçe.</summary>
    public IReadOnlyList<string> Strengths { get; init; } = [];
    /// <summary>Zayıf yanlar (puan kazancı yazılmaz).</summary>
    public IReadOnlyList<string> Weaknesses { get; init; } = [];
    /// <summary>Eksikler için öneri: "Docker eklemek bu ilan için uyumunu artırır."</summary>
    public IReadOnlyList<string> Suggestions { get; init; } = [];
    /// <summary>Profil uyumu (F2) satırı: ✓ güçlü, ~ orta, ✗ zayıf ve ilanın konusuna en yakın profil metni (2.6.1). Eski raporlarda null.</summary>
    public FitLine? ProfileLine { get; init; }
    /// <summary>Koşullar: mesafe ve saat cümleleri.</summary>
    public IReadOnlyList<FitLine> Conditions { get; init; } = [];

    /// <summary>Tüm ilanlar sayfasındaki tek satır: "Başvuramazsın: …" ya da "Düşük uyum: …". Uyumluysa null.</summary>
    public string? NotRecommendedReason { get; init; }

    /// <summary>Akademisyen için: "Gereksinim 42/50 · Profil uyumu 15/30 · Konum 12/15".</summary>
    /// <summary>
    /// Satırın beceri puanına katkısı: F1'in süreden önceki puanı (C dahil) satırlara ağırlık × değer oranında bölünür; toplamı ona eşit.
    /// Akademisyen ve öğrenci aynı değeri görür.
    /// </summary>
    public double RequirementPoints(RequirementLine r)
    {
        var f1 = Features.FirstOrDefault(f => f.Key == "F1");
        if (f1 is null) return 0;
        static double Wt(RequirementLine x) => x.Importance == Importance.Required ? FitWeights.Default.RequiredWeight : FitWeights.Default.PreferredWeight;
        var total = Requirements.Sum(x => Wt(x) * x.Value);
        return total > 0 ? PointsBeforeHours(f1) * Wt(r) * r.Value / total : 0;
    }

    /// <summary>Başlığın süre çarpanından önceki puanı (eksik gerekli cezası C uygulanmış). Süre yetiyorsa <see cref="FeatureScore.Points"/> ile aynı.</summary>
    public double PointsBeforeHours(FeatureScore f) => f.MaxPoints * f.Value * (f.Key == "F1" ? Penalty : 1);

    /// <summary>Süre yetmediği için puan düştü mü.</summary>
    public bool HoursCut => HoursFactor < 1 - 1e-9;

    /// <summary>_FitPoints için başlığın puanları.</summary>
    public (double Before, double After, double Max, double Hours, string Format) PointsView(FeatureScore f) =>
        (PointsBeforeHours(f), f.Points, f.MaxPoints, HoursFactor, "0.0");

    /// <summary>_FitPoints için genel puan. Puan etiket tavanıyla sınırlandıysa ok gösterilmez: fark yalnızca süreden değildir.</summary>
    public (double Before, double After, double Max, double Hours, string Format) TotalView =>
        (Features.Sum(PointsBeforeHours), Score, 100, CapNote is null ? HoursFactor : 1, "0");

    public string Breakdown => string.Join(" · ", Features.Select(f => $"{FeatureName(f.Key, f.Name)} {Math.Round(f.Points):0}/{Math.Round(f.MaxPoints):0}"));

    /// <summary>Özellik grubunun gösterilen adı. Anahtardan gelir; saklanan eski raporlardaki adlar da böylece güncel görünür.</summary>
    public static string FeatureName(string key, string fallback = "") => key switch
    {
        "F1" => "Gereksinim",
        "F2" => "Konu uyumu",
        "F3" => "Düzey ve bölüm",
        "F4" => "Konum",
        _ => fallback,
    };

    public int RequiredCount => Requirements.Count(r => r.Importance == Importance.Required);
    public int RequiredMet => Requirements.Count(r => r.Importance == Importance.Required && r.Mark != FitKind.No);
    public int PreferredCount => Requirements.Count(r => r.Importance == Importance.Preferred);
    public int PreferredMet => Requirements.Count(r => r.Importance == Importance.Preferred && r.Mark != FitKind.No);

    /// <summary>"Gerekli 3/3, Tercih edilen 1/2".</summary>
    public string ShortCounts =>
        RequiredCount + PreferredCount == 0 ? "Beceri belirtilmemiş"
        : string.Join(", ", new[]
        {
            RequiredCount > 0 ? $"Gerekli {RequiredMet}/{RequiredCount}" : null,
            PreferredCount > 0 ? $"Tercih edilen {PreferredMet}/{PreferredCount}" : null,
        }.Where(x => x is not null));

    /// <summary>
    /// Başlığın derece adı. Konu uyumunda zayıf ikiye ayrılır: puana küçük katkı veriyorsa "Düşük", hiç vermiyorsa "Yok"
    /// ("Zayıf" deyip puan getirmesi çelişkili okunuyordu; 2.8, kullanıcı kararı 20.12).
    /// </summary>
    public static string FeatureLabel(FeatureScore f) =>
        f.Key == "F2" && f.Strength == Strength.Weak ? (f.Value > 0 ? "Düşük" : "Yok") : StrengthLabel(f.Strength);

    /// <summary>
    /// Süre başlığının derecesi (2.7.9, kullanıcı kararı 21.12): süre puanda ayrı bir başlık değil, bütün puanı çarpan katsayıdır (S).
    /// S = 1 güçlü, S ≥ 0,75 orta (ilanın istediğinin yaklaşık üçte ikisi), altı zayıf. Süre satırı yoksa null.
    /// </summary>
    public Strength? HoursStrength => !Conditions.Any(c => c.IsHours) ? null
        : HoursFactor >= 1 - 1e-9 ? Strength.Strong
        : HoursFactor >= FitWeights.Default.StrengthStrong ? Strength.Medium
        : Strength.Weak;

    public static string StrengthLabel(Strength s) => s switch
    {
        Strength.Strong => "Güçlü",
        Strength.Medium => "Orta",
        _ => "Zayıf",
    };
}
