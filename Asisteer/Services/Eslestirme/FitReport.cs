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

    /// <summary>Gereksinimi karşılayan öğrenci becerisi (tam ya da ontoloji eşleşmesinde); metin/anlamsal kanıtta null.</summary>
    public string? Source { get; init; }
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
    public string Breakdown => string.Join(" · ", Features.Select(f => $"{FeatureName(f.Key, f.Name)} {Math.Round(f.Points):0}/{Math.Round(f.MaxPoints):0}"));

    /// <summary>Özellik grubunun gösterilen adı. Anahtardan gelir; saklanan eski raporlardaki adlar da böylece güncel görünür.</summary>
    public static string FeatureName(string key, string fallback = "") => key switch
    {
        "F1" => "Gereksinim",
        "F2" => "Profil uyumu",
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

    public static string StrengthLabel(Strength s) => s switch
    {
        Strength.Strong => "Güçlü",
        Strength.Medium => "Orta",
        _ => "Zayıf",
    };
}
