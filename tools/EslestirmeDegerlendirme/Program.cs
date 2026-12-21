using System.Globalization;
using System.Text;
using Asisteer.Services;
using EslestirmeDegerlendirme;

// Kullanım (tools/EslestirmeDegerlendirme klasöründen):
//   dotnet run -- puanla      [--model <onnx klasörü>]                      → sonuc/puanlar.csv, sonuc/raporlar.md
//   dotnet run -- degerlendir  --etiketler <csv> [--model <klasör>]          → sonuc/degerlendirme.md
//   dotnet run -- ayarla       --etiketler <csv>  --model <klasör>           → sonuc/ayar.md (yalnızca ayar profilleri)
//   dotnet run -- kalibre      --model <klasör>                             → sonuc/kalibre_<model>.md (kosinüs dağılımı, örnek çiftler)
//   dotnet run -- esik         --etiketler <csv>  --model <klasör>           → sonuc/esik.md (etiket sınırları 75/55/35'in ayarı)
//   dotnet run -- yz-modeller                                               → anahtarın erişebildiği Gemini modelleri
//   dotnet run -- yz-etiketle  --yz-model <ad> [--tekrar 3] [--bekle 15000] [--ad yz] → sonuc/<ad>_ham.jsonl, <ad>_etiketler.csv (PİLOT)
//   dotnet run -- yz-metin     [--ciftler veri_yakin/ciftler.csv] [--profiller P01,P02] [--ad elle] → sonuc/<ad>_girdi/ (elle verilecek etiketleme metinleri; PİLOT)
//   dotnet run -- yz-uret      --yz-model <ad> [--adet 20]                  → veri_genis/ (asıl küme + uydurma ek profil ve ilanlar; PİLOT)
// --google-model gemini-embedding-2 [--g-esik a,b,c,d]: turkish-e5 yerine Google gömmesi (yalnızca karşılaştırma).
// --veri <klasör>: test kümesi klasörü (varsayılan veri; genişletilmiş pilot için veri_genis).
// --deneme profil[,k=3,cumle=0,egitim=1,alt=0.35,ust=0.55,f1=0.55,f2=0.30,f4=0.15]: profil uyumu denemesi (F3 yok,
//   F2 profilin bütün metinleriyle; 20.12). Bütün komutlarda temel ağırlıkların yerine geçer.
//   dotnet run -- profil-ayar --etiketler <csv> --model <klasör> → sonuc/<önek>profil_ayar.md (ayar profillerinde ızgara)
// --onek <ön ek>: degerlendir/ayarla/esik çıktı adlarının başına eklenir (ör. yz_ → sonuc/yz_ayar.md).
// Etiket CSV'si: profil,ilan,e1,e2,e3[,yz]  (etiketleri_topla.py üretir). Ayar profilleri tek numaralı (P01, P03 …),
// rapor profilleri çift numaralı (P02, P04 …); bölme ölçümden önce sabitlendi.

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
Console.OutputEncoding = Encoding.UTF8;

var argv = args.ToList();
string? Opt(string name)
{
    var i = argv.IndexOf(name);
    return i >= 0 && i + 1 < argv.Count ? argv[i + 1] : null;
}

var command = argv.FirstOrDefault() ?? "puanla";
var root = AppContext.BaseDirectory;
var toolDir = FindToolDir();
var dataDir = Path.Combine(toolDir, Opt("--veri") ?? "veri");
var set = TestSet.Load(dataDir);
var outDir = Path.Combine(toolDir, "sonuc");
Directory.CreateDirectory(outDir);
var today = new DateOnly(2026, 12, 16);
var prefix = Opt("--onek") ?? "";

CachedEmbedder? embedder = null;
if (Opt("--model") is string modelDir)
{
    var sw = System.Diagnostics.Stopwatch.StartNew();
    embedder = new CachedEmbedder(OnnxEmbeddingProvider.Load(modelDir));
    Console.WriteLine($"Model yüklendi: {embedder.ModelId} ({sw.ElapsedMilliseconds} ms)");
}
else if (Opt("--google-model") is string gModel)
{
    // Yalnızca karşılaştırma (site turkish-e5 ile kalır). --g-esik semAlt,semUst,konuAlt,konuUst (kalibre çıktısından).
    var t = Opt("--g-esik")?.Split(',').Select(x => double.Parse(x, CultureInfo.InvariantCulture)).ToArray();
    embedder = new CachedEmbedder(new GoogleGomme(gModel, outDir, t is { Length: 4 } ? new ModelThresholds(t[0], t[1], t[2], t[3]) : null));
    Console.WriteLine($"Model: {embedder.ModelId} (bulut, önbellekli)");
}

FitWeights BaseW()
{
    var b = FitWeights.Default.ForModel(embedder?.Thresholds);
    if (Opt("--konu-alt") is string ka) b = b with { TopicLow = double.Parse(ka, CultureInfo.InvariantCulture) };
    if (argv.Contains("--ceza-yok")) b = b with { UsePenalty = false };
    if (Opt("--gerekli") is string gw) b = b with { RequiredWeight = double.Parse(gw, CultureInfo.InvariantCulture) };
    if (Opt("--beta") is string be) b = b with { RatioPower = double.Parse(be, CultureInfo.InvariantCulture) };
    if (Opt("--motor") == "2.5") b = b with { BroaderFarCap = 1, BroaderToolCap = 1, ToolSemanticCap = 1 };
    if (Opt("--arac-sinir") is string ac) b = b with { ToolSemanticCap = double.Parse(ac, CultureInfo.InvariantCulture) };
    if (Opt("--genel-sinir") is string gs) b = b with { BroaderFarCap = double.Parse(gs, CultureInfo.InvariantCulture) };
    if (Opt("--pencere") is string pw) b = b with { ProfileListingWindow = int.Parse(pw, CultureInfo.InvariantCulture) };
    if (Opt("--baslik-sinir") is string bs) b = b with { TitleSemanticCap = double.Parse(bs, CultureInfo.InvariantCulture) };
    if (argv.Contains("--eksik-sifir")) b = b with { MissingCountsZero = true };
    if (Opt("--sertifika-konu") is string sk) b = b with { CertTopicCap = double.Parse(sk, CultureInfo.InvariantCulture) };
    if (argv.Contains("--konu-ad")) b = b with { ProfileTitleUnits = true };
    if (argv.Contains("--konu-ad-proje")) b = b with { ProfileTitleUnits = true, ProfileExperienceTitles = false };
    if (Opt("--konu-ad-sozcuk") is string kas) b = b with { ProfileTitleMinWords = int.Parse(kas, CultureInfo.InvariantCulture) };
    if (Opt("--genel-kelime") is string gk) b = b with { SemanticGenericCap = double.Parse(gk, CultureInfo.InvariantCulture) };
    if (argv.Contains("--konu-cumle")) b = b with { ProfileSentenceUnits = true };
    if (Opt("--konu-cumle-sozcuk") is string kcs) b = b with { ProfileSentenceMinWords = int.Parse(kcs, CultureInfo.InvariantCulture) };
    if (argv.Contains("--konu-cumle-noktali-virgul-yok")) b = b with { ProfileSentenceSplitSemicolon = false };
    if (argv.Contains("--ilan-baslik")) b = b with { ProfileListingTitle = true };
    if (argv.Contains("--ilan-baslik-yok")) b = b with { ProfileListingTitle = false };
    if (Opt("--ilan-baslik-kapi") is string ibk) b = b with { ProfileListingTitle = true, ProfileListingTitleGate = double.Parse(ibk, CultureInfo.InvariantCulture) };
    if (Opt("--metin-sinir") is string ms) b = b with { TextConceptCap = double.Parse(ms, CultureInfo.InvariantCulture) };
    if (Opt("--motor") == "2.4.2") return b with { BroaderFarCap = 1, BroaderToolCap = 1, ToolSemanticCap = 1, ProfileFit = false, WRequirements = 0.50, WTopic = 0.20, WBackground = 0.15, WConditions = 0.15 };
    if (Opt("--deneme") is not string d) return b;
    var kv = d.Split(',').Skip(1).Select(x => x.Split('=')).ToDictionary(x => x[0], x => x[1]);
    double D(string k, double def) => kv.TryGetValue(k, out var v) ? double.Parse(v, CultureInfo.InvariantCulture) : def;
    return ProfileW(b, (int)D("k", 3), (int)D("cumle", 0), D("egitim", 1) > 0,
        kv.ContainsKey("alt") ? D("alt", 0) : null, kv.ContainsKey("ust") ? D("ust", 0) : null)
        with { WRequirements = D("f1", 0.55), WTopic = D("f2", 0.30), WConditions = D("f4", 0.15) };
}

static FitWeights ProfileW(FitWeights b, int k, int sentences, bool education, double? low, double? high) => b with
{
    ProfileFit = true, WRequirements = 0.55, WTopic = 0.30, WBackground = 0, WConditions = 0.15,
    ProfileTopK = k, ProfileListingSentences = sentences, ProfileIncludeEducation = education,
    ProfileLow = low, ProfileHigh = high,
};

switch (command)
{
    case "uygun-ciftler":
    {
        // Yalnızca bölümü tutan ve kesin koşulları geçen çiftler (kullanıcı kararı 20.12): etiketler beceri, konu ve saate dair olur.
        var skip = Opt("--haric") is string h ? File.ReadAllLines(Path.Combine(toolDir, h)).Skip(1).Select(x => x.Split(',')).Select(x => (x[0], x[1])).ToHashSet() : new HashSet<(string, string)>();
        var sb = new StringBuilder("profil,ilan,grup\n");
        var n = 0;
        foreach (var p in set.Profiles)
            foreach (var l in set.Listings)
                if (FitEngine.Block(p.Input, l.Input, today) is null && !skip.Contains((p.Id, l.Id)))
                {
                    sb.Append($"{p.Id},{l.Id},{(l.Input.DepartmentNames.Count > 0 ? "bolum" : "acik")}\n");
                    n++;
                }
        File.WriteAllText(Path.Combine(dataDir, "uygun_ciftler.csv"), sb.ToString(), new UTF8Encoding(false));
        Console.WriteLine($"Yazıldı: {Path.Combine(dataDir, "uygun_ciftler.csv")} ({n} çift)");
        break;
    }
    case "profil-ayar":
        ProfileTune(Labels.Load(Opt("--etiketler") ?? throw new ArgumentException("--etiketler gerekli")));
        break;
    case "puanla":
        Score(new FitEngine(embedder, BaseW()));
        break;
    case "saat":
        HoursCompare(Labels.Load(Opt("--etiketler") ?? throw new ArgumentException("--etiketler gerekli")));
        break;
    case "ceza":
        PenaltyCompare(Labels.Load(Opt("--etiketler") ?? throw new ArgumentException("--etiketler gerekli")));
        break;
    case "degerlendir":
        Evaluate(Labels.Load(Opt("--etiketler") ?? throw new ArgumentException("--etiketler gerekli")));
        break;
    case "ayarla":
        Tune(Labels.Load(Opt("--etiketler") ?? throw new ArgumentException("--etiketler gerekli")));
        break;
    case "kalibre":
        Calibrate(embedder ?? throw new ArgumentException("--model gerekli"));
        break;
    case "esik":
        Thresholds(Labels.Load(Opt("--etiketler") ?? throw new ArgumentException("--etiketler gerekli")));
        break;
    case "yz-modeller":
        await YzYargic.ListModelsAsync();
        break;
    case "yz-etiketle":
        await YzYargic.LabelAsync(dataDir, outDir, Opt("--yz-model") ?? throw new ArgumentException("--yz-model gerekli"),
            int.Parse(Opt("--tekrar") ?? "3"), int.Parse(Opt("--bekle") ?? "15000"), Opt("--ad") ?? "yz");
        break;
    case "yz-metin":
        YzYargic.ExportPrompts(dataDir, outDir, Opt("--ad") ?? "elle", Opt("--ciftler") is { } cf ? Path.Combine(toolDir, cf) : null,
            Opt("--profiller")?.Split(','));
        break;
    case "yz-bilgi":
        await YzYargic.ModelInfoAsync(argv.Skip(1));
        break;
    case "yz-uret":
        await YzYargic.GenerateAsync(toolDir, Opt("--yz-model") ?? throw new ArgumentException("--yz-model gerekli"), int.Parse(Opt("--adet") ?? "20"));
        break;
    default:
        Console.WriteLine("Komutlar: puanla, degerlendir, ayarla, kalibre, esik, yz-modeller, yz-etiketle");
        break;
}
return;

// ------------------------------------------------------------------------------------------------

Dictionary<(string P, string L), FitReport> RunAll(FitEngine engine)
{
    var result = new Dictionary<(string, string), FitReport>();
    foreach (var p in set.Profiles)
        foreach (var l in set.Listings)
            result[(p.Id, l.Id)] = engine.Evaluate(p.Input, l.Input, today);
    return result;
}

/// <summary>Sıralama değeri: başvurulamayan ilanlar her zaman en altta.</summary>
static double RankValue(FitReport r) => r.Eligible ? r.Score : -1;

void Score(FitEngine engine)
{
    var sw = System.Diagnostics.Stopwatch.StartNew();
    var all = RunAll(engine);
    Console.WriteLine($"400 çift {sw.ElapsedMilliseconds} ms'de puanlandı.");

    var csv = new StringBuilder("profil,ilan,basvurabilir,puan,etiket,F1,F2,F3,F4,eksik_gerekli\n");
    foreach (var ((p, l), r) in all)
    {
        string F(string k) => r.Features.FirstOrDefault(f => f.Key == k)?.Value.ToString("0.###") ?? "";
        csv.Append($"{p},{l},{(r.Eligible ? 1 : 0)},{r.Score:0.##},{r.BandLabel},{F("F1")},{F("F2")},{F("F3")},{F("F4")},{r.MissingRequired}\n");
    }
    File.WriteAllText(Path.Combine(outDir, prefix + "puanlar.csv"), csv.ToString(), new UTF8Encoding(true));

    var md = new StringBuilder($"# Örnek raporlar (motor {engine.Weights.EngineVersion}, model: {embedder?.ModelId ?? "yok"})\n\n");
    foreach (var p in set.Profiles)
    {
        md.Append($"## {p.Id} {p.Name}\n\n");
        var ranked = set.Listings.Select(l => (l, r: all[(p.Id, l.Id)])).OrderByDescending(x => RankValue(x.r)).ToList();
        var i = 0;
        foreach (var (l, r) in ranked)
        {
            i++;
            if (i <= (Environment.GetEnvironmentVariable("RAPOR_HEPSI") is null ? 5 : 1000))
            {
                md.Append($"**{i}. {l.Id} {l.Title}** — {r.BandLabel}, puan {r.Score:0.#} ({r.Breakdown}{(r.Penalty < 1 ? $", ceza ×{r.Penalty:0.##}" : "")})\n\n");
                md.Append($"- {r.Summary}\n");
                foreach (var s in r.Strengths) md.Append($"- Güçlü: {s}\n");
                foreach (var line in r.Requirements)
                    md.Append($"  - {line.Mark switch { FitKind.Yes => "✓", FitKind.Partial => "~", _ => "✗" }} {line.Skill} ({line.ImportanceLabel}, {line.Kind}, {line.Value:0.##}): {line.Evidence}\n");
                if (r.ProfileLine is { } pl) md.Append($"- Konu uyumu: {pl.Mark} {pl.Text}\n");
                foreach (var s in r.Suggestions) md.Append($"- Öneri: {s}\n");
                md.Append('\n');
            }
        }
        md.Append("Diğerleri: " + string.Join("; ", ranked.Skip(5).Select(x =>
            $"{x.l.Id} {(x.r.Eligible ? $"{x.r.Score:0}" : "başvuramaz")}")) + "\n\n");
    }
    File.WriteAllText(Path.Combine(outDir, prefix + "raporlar.md"), md.ToString(), new UTF8Encoding(false));
    Console.WriteLine($"Yazıldı: {Path.Combine(outDir, prefix + "puanlar.csv")}, raporlar.md");
}

bool IsTuning(string profileId) => int.Parse(profileId[1..]) % 2 == 1;

/// <summary>Profil başına NDCG@5, NDCG@10, Spearman (yalnızca verilen profiller).</summary>
List<(string P, double? N5, double? N10, double? Rho)> PerProfile(Dictionary<(string P, string L), FitReport> all,
    Func<(string, string), double?> truth, IEnumerable<string> profiles)
{
    var rows = new List<(string, double?, double?, double?)>();
    foreach (var p in profiles)
    {
        var pairs = set.Listings
            .Select(l => (Rank: RankValue(all[(p, l.Id)]), Truth: truth((p, l.Id))))
            .Where(x => x.Truth.HasValue)
            .Select(x => (x.Rank, Truth: x.Truth!.Value))
            .ToList();
        if (pairs.Count == 0) continue;
        // Eşit puanlarda sabit sıra: ilan sırası (iyimser sıralama yapılmaz).
        var ordered = pairs.OrderByDescending(x => x.Rank).Select(x => x.Truth).ToList();
        rows.Add((p, Metrics.Ndcg(ordered, 5), Metrics.Ndcg(ordered, 10),
            Metrics.Spearman(pairs.Select(x => x.Rank).ToList(), pairs.Select(x => x.Truth).ToList())));
    }
    return rows;
}

IEnumerable<(string Name, FitWeights Weights, bool NeedsModel)> Configurations(FitWeights baseW) =>
[
    ("Tam algoritma", baseW, false),
    ("Motor 2.4.2 (F3 var, konu F2, 0,50/0,20/0,15/0,15)", baseW with { ProfileFit = false, WRequirements = 0.50, WTopic = 0.20, WBackground = 0.15, WConditions = 0.15 }, false),
    ("− ontoloji (Wu–Palmer)", baseW with { UseOntology = false }, false),
    ("− anlamsal (gereksinim)", baseW with { UseSemantic = false }, false),
    ("− konu (F2)", baseW with { UseTopic = false }, false),
    ("− ceza (C)", baseW with { UsePenalty = false }, false),
    ("− kardeş sınırı (2.4)", baseW with { SiblingCap = 1 }, false),
    ("− etiket tavanları (2.4)", baseW with { UseBandCaps = false }, false),
    ("− metinde eş anlam (2.4)", baseW with { UseTextAliases = false }, false),
    ("− oranlı ceza (2.4; sayıya göre 0,75)", baseW with { PenaltyByRatio = false }, false),
    ("Motor 2.3 (2.4 kuralları yok)", baseW with { SiblingCap = 1, UseBandCaps = false, UseTextAliases = false, PenaltyByRatio = false, HoursPower = 1, HoursInConditions = true }, false),
    ("Yalnızca kesin eşleşme", baseW with { UseOntology = false, UseSemantic = false, UseTopic = false }, false),
    ("Eşit ağırlık (F1–F4 0,25)", baseW with { WRequirements = 0.25, WTopic = 0.25, WBackground = 0.25, WConditions = 0.25 }, false),
];

void Evaluate(Labels labels)
{
    var md = new StringBuilder($"# Değerlendirme (model: {embedder?.ModelId ?? "yok"})\n\n");
    md.Append($"Etiketli çift: {labels.Count}; etiketleyici sayısı: {labels.Raters}.\n\n");

    // Etiketleyiciler arası uyum
    var alpha = Metrics.KrippendorffInterval(labels.All.Select(x => x.Humans).ToList());
    md.Append($"## Etiketleyiciler arası uyum\n\nKrippendorff alfa (aralık): {Fmt(alpha)}\n\n");
    for (var a = 0; a < labels.Raters; a++)
        for (var b = a + 1; b < labels.Raters; b++)
        {
            var both = labels.All.Where(x => x.Humans[a].HasValue && x.Humans[b].HasValue).ToList();
            var k = Metrics.QuadraticKappa(both.Select(x => (int)x.Humans[a]!.Value).ToList(), both.Select(x => (int)x.Humans[b]!.Value).ToList());
            md.Append($"- Etiketleyici {a + 1} – {b + 1}: karesel ağırlıklı kappa {Fmt(k)} ({both.Count} çift)\n");
        }
    if (labels.HasJudge)
    {
        var both = labels.All.Where(x => x.Judge.HasValue && x.Mean.HasValue).ToList();
        md.Append($"- Yapay zekâ yargıcı ile insan ortalaması: Spearman {Fmt(Metrics.Spearman(both.Select(x => x.Judge!.Value).ToList(), both.Select(x => x.Mean!.Value).ToList()))}\n");
    }
    md.Append('\n');

    // Algoritma ve ablasyon
    var profilesTest = set.Profiles.Select(p => p.Id).Where(p => !IsTuning(p)).ToList();
    var profilesAll = set.Profiles.Select(p => p.Id).ToList();
    var baseline = (FitWeights?)null;
    md.Append("## Algoritma ve parçaları\n\nDoğru cevap: üç insanın ortalaması. Rapor profilleri (çift numaralı) ve tümü ayrı verilir.\n\n");
    md.Append("| Yapılandırma | NDCG@5 (rapor) | NDCG@10 (rapor) | %95 GA NDCG@10 | Spearman (rapor) | NDCG@10 (tümü) |\n|---|---|---|---|---|---|\n");
    List<double>? fullTest = null;
    foreach (var (name, weights, _) in Configurations(BaseW()))
    {
        var all = RunAll(new FitEngine(embedder, weights));
        var test = PerProfile(all, k => labels.Mean(k), profilesTest);
        var every = PerProfile(all, k => labels.Mean(k), profilesAll);
        var n10 = test.Where(x => x.N10.HasValue).Select(x => x.N10!.Value).ToList();
        var ci = Metrics.BootstrapCi(n10);
        fullTest ??= n10;
        baseline ??= weights;
        md.Append($"| {name} | {Avg(test.Select(x => x.N5))} | {Avg(test.Select(x => x.N10))} | {ci.Low:0.000}–{ci.High:0.000} | {Avg(test.Select(x => x.Rho))} | {Avg(every.Select(x => x.N10))} |\n");
    }
    md.Append("\nAblasyonda bir parça kapatıldığında ağırlıklar kalan özelliklere göre yeniden ölçeklenir. GA: profiller üzerinden bootstrap (5000 tekrar).\n\n");

    if (labels.HasJudge)
    {
        var all = RunAll(new FitEngine(embedder, BaseW()));
        var test = PerProfile(all, k => labels.JudgeOf(k), profilesTest);
        md.Append($"Yapay zekâ yargıcının puanları doğru cevap sayılsaydı (yalnızca karşılaştırma): NDCG@10 {Avg(test.Select(x => x.N10))}\n\n");
    }

    File.WriteAllText(Path.Combine(outDir, prefix + "degerlendirme.md"), md.ToString(), new UTF8Encoding(false));
    Console.WriteLine(md.ToString());
}

void Tune(Labels labels)
{
    // Ayar yalnızca tek numaralı profillerde yapılır; rapor profillerine bakılmaz.
    var tuning = set.Profiles.Select(p => p.Id).Where(IsTuning).ToList();
    double Objective(FitWeights wts)
    {
        var all = RunAll(new FitEngine(embedder, wts));
        return PerProfile(all, k => labels.Mean(k), tuning).Where(x => x.N10.HasValue).Average(x => x.N10!.Value);
    }

    var best = FitWeights.Default.ForModel(embedder?.Thresholds);
    var b0 = best;
    var bestScore = Objective(best);
    var log = new StringBuilder($"# Ayar (yalnızca ayar profilleri, NDCG@10)\n\nBaşlangıç: {bestScore:0.0000}\n\n");

    // Koordinat iniş: her parametre sırayla denenir, en iyisi tutulur; iki tur.
    var grid = new List<(string Name, Func<FitWeights, double, FitWeights> Set, double[] Values)>
    {
        ("F1 ağırlığı", (x, v) => x with { WRequirements = v }, [0.35, 0.45, 0.50, 0.55, 0.65]),
        ("F2 ağırlığı", (x, v) => x with { WTopic = v }, [0.10, 0.15, 0.20, 0.25, 0.30]),
        ("F3 ağırlığı", (x, v) => x with { WBackground = v }, [0.05, 0.10, 0.15, 0.20]),
        ("F4 ağırlığı", (x, v) => x with { WConditions = v }, [0.05, 0.10, 0.15, 0.20]),
        ("Gerekli ağırlığı", (x, v) => x with { RequiredWeight = v }, [1.5, 2, 3]),
        ("Saat üssü γ", (x, v) => x with { HoursPower = v }, [0, 0.5, 1, 1.5, 2]),
        ("Ceza", (x, v) => x with { MissingPenalty = v }, [0.4, 0.5, 0.6, 0.7, 0.75, 0.8, 0.9, 1.0]),
        ("τ_onto", (x, v) => x with { OntologyMin = v }, [0.5, 0.6, 0.7, 0.75, 0.8]),
        ("Anlamsal üst sınır", (x, v) => x with { SemanticCap = v }, [0.6, 0.7, 0.8]),
        ("τ_alt (gereksinim)", (x, v) => x with { SemanticLow = v }, Around(b0.SemanticLow, 0.05)),
        ("τ_üst (gereksinim)", (x, v) => x with { SemanticHigh = v }, Around(b0.SemanticHigh, 0.05)),
        ("τ_alt (konu)", (x, v) => x with { TopicLow = v }, Around(b0.TopicLow, 0.05)),
        ("τ_üst (konu)", (x, v) => x with { TopicHigh = v }, Around(b0.TopicHigh, 0.05)),
    };
    for (var round = 1; round <= 2; round++)
        foreach (var (name, setter, values) in grid)
        {
            var row = new List<string>();
            foreach (var v in values)
            {
                var cand = setter(best, v);
                var s = Objective(cand);
                row.Add($"{v}: {s:0.0000}");
                if (s > bestScore + 1e-6) { bestScore = s; best = cand; }
            }
            log.Append($"- Tur {round}, {name}: {string.Join(" · ", row)}\n");
        }
    log.Append($"\nEn iyi (ayar profilleri): {bestScore:0.0000}\n\n```\n{best}\n```\n");
    // Aşırı uyum denetimi: ayarda hiç kullanılmayan rapor profillerinde (çift numaralı) eski ve yeni değerler.
    var report = set.Profiles.Select(p => p.Id).Where(id => !IsTuning(id)).ToList();
    double Report(FitWeights wts)
    {
        var all = RunAll(new FitEngine(embedder, wts));
        return PerProfile(all, k => labels.Mean(k), report).Where(x => x.N10.HasValue).Average(x => x.N10!.Value);
    }
    log.Append($"\nRapor profilleri (ayarda kullanılmadı), NDCG@10: şu anki {Report(b0):0.0000} → ayarlanan {Report(best):0.0000}\n");
    File.WriteAllText(Path.Combine(outDir, prefix + "ayar.md"), log.ToString(), new UTF8Encoding(false));
    Console.WriteLine(log.ToString());
}

// ------------------------------------------------------------------------------------------------
// Etiket sınırları: motorun etiketi (başvuramaz → 0, Uyumsuz 0, Az 1, Uyumlu 2, Çok 3) ile etiket ortalamasının
// yuvarlanmışı arasındaki karesel ağırlıklı kappa. Sınırlar ayar profillerinde aranır, rapor profillerinde ölçülür.
void PenaltyCompare(Labels labels)
{
    // Eksik gerekli becerinin etkisi: tavan mı, sayıya göre ceza mı, orana göre ceza mı (kullanıcı sorusu 18.12).
    var b0 = FitWeights.Default.ForModel(embedder?.Thresholds); // modele özgü eşikler (ilk sürümde unutulmuştu, 18.12)
    var configs = new List<(string Name, FitWeights W)>
    {
        ("2.4 önceki (tavan + sayıya göre ceza 0,75)", b0 with { UseGoodCap = true, PenaltyByRatio = false }),
        ("2.4 son (tavansız, üslü oran β=1)", b0),
        ("Tavansız, sayıya göre ceza 0,75", b0 with { UseGoodCap = false, PenaltyByRatio = false }),
    };
    foreach (var v in new[] { 0.6, 0.7, 0.8 }) configs.Add(($"Tavansız, sayıya göre ceza {v:0.0#}", b0 with { UseGoodCap = false, PenaltyByRatio = false, MissingPenalty = v }));
    foreach (var a in new[] { 0.4, 0.5, 0.6, 0.7, 0.8, 0.9 }) configs.Add(($"Tavansız, orana göre ceza α={a:0.0#}", b0 with { UseGoodCap = false, PenaltyByRatio = true, RatioPower = 0, RatioPenalty = a }));
    foreach (var g in new[] { 0.75, 1.0, 1.5, 2.0 }) configs.Add(($"Tavansız, üslü oran β={g:0.0#}", b0 with { UseGoodCap = false, PenaltyByRatio = true, RatioPower = g }));
    configs.Add(("Tavan yalnızca eksik ≥ yarı + sayıya göre 0,75", b0 with { UseGoodCap = true, PenaltyByRatio = false, GoodCapRatio = 0.5 }));
    var tuning = set.Profiles.Select(p => p.Id).Where(IsTuning).ToHashSet();
    var md = new StringBuilder($"# Eksik gerekli beceri: tavan ve ceza biçimi (motor {b0.EngineVersion})\n\n");
    md.Append("Sınırlar 35/55/75. Doğru cevap: etiket ortalamasının yuvarlanmışı. NDCG@10 rapor profilleri.\n\n");
    md.Append("| Yapılandırma | kappa (ayar) | kappa (rapor) | tam isabet (rapor) | NDCG@10 (rapor) |\n|---|---|---|---|---|\n");
    foreach (var (name, w) in configs)
    {
        var all = RunAll(new FitEngine(embedder, w));
        var pairs = all.Where(x => labels.Mean(x.Key).HasValue)
            .Select(x => (x.Key.P, Pred: !x.Value.Eligible ? 0 : x.Value.Score >= 75 ? 3 : x.Value.Score >= 55 ? 2 : x.Value.Score >= 35 ? 1 : 0,
                          Truth: (int)Math.Round(labels.Mean(x.Key)!.Value, MidpointRounding.AwayFromZero))).ToList();
        var tun = pairs.Where(x => tuning.Contains(x.P)).ToList();
        var rep = pairs.Where(x => !tuning.Contains(x.P)).ToList();
        double? K(List<(string P, int Pred, int Truth)> l) => Metrics.QuadraticKappa(l.Select(x => x.Pred).ToList(), l.Select(x => x.Truth).ToList());
        var ndcg = PerProfile(all, k => labels.Mean(k), set.Profiles.Select(p => p.Id).Where(p => !tuning.Contains(p))).Where(x => x.N10.HasValue).Average(x => x.N10!.Value);
        md.Append($"| {name} | {Fmt(K(tun))} | {Fmt(K(rep))} | {rep.Count(x => x.Pred == x.Truth) / (double)rep.Count:P0} | {Fmt(ndcg)} |\n");
    }
    File.WriteAllText(Path.Combine(outDir, prefix + "ceza.md"), md.ToString(), new UTF8Encoding(false));
    Console.WriteLine(md);
}

void HoursCompare(Labels labels)
{
    // Saat: çift sayım (F4 + S) ve çarpanın sertliği (kullanıcı sorusu 18.12).
    var b0 = FitWeights.Default.ForModel(embedder?.Thresholds);
    var configs = new List<(string Name, FitWeights W)>();
    foreach (var f4 in new[] { true, false })
        foreach (var g in new[] { 0.0, 0.5, 0.75, 1.0 })
            configs.Add(($"F4'te saat {(f4 ? "var" : "yok")}, S üssü {g:0.0#}", b0 with { HoursInConditions = f4, HoursPower = g }));
    var tuning = set.Profiles.Select(p => p.Id).Where(IsTuning).ToHashSet();
    var md = new StringBuilder($"# Haftalık saat: çift sayım ve çarpan (motor {b0.EngineVersion})\n\n");
    md.Append("Sınırlar 35/55/75. S = min(1, öğrenci/ilan saati)^üs; üs 0 = çarpan yok.\n\n");
    md.Append("| Yapılandırma | kappa (ayar) | kappa (rapor) | tam isabet (rapor) | NDCG@10 (rapor) |\n|---|---|---|---|---|\n");
    foreach (var (name, w) in configs)
    {
        var all = RunAll(new FitEngine(embedder, w));
        var pairs = all.Where(x => labels.Mean(x.Key).HasValue)
            .Select(x => (x.Key.P, Pred: !x.Value.Eligible ? 0 : x.Value.Score >= 75 ? 3 : x.Value.Score >= 55 ? 2 : x.Value.Score >= 35 ? 1 : 0,
                          Truth: (int)Math.Round(labels.Mean(x.Key)!.Value, MidpointRounding.AwayFromZero))).ToList();
        var tun = pairs.Where(x => tuning.Contains(x.P)).ToList();
        var rep = pairs.Where(x => !tuning.Contains(x.P)).ToList();
        double? K(List<(string P, int Pred, int Truth)> l) => Metrics.QuadraticKappa(l.Select(x => x.Pred).ToList(), l.Select(x => x.Truth).ToList());
        var ndcg = PerProfile(all, k => labels.Mean(k), set.Profiles.Select(p => p.Id).Where(p => !tuning.Contains(p))).Where(x => x.N10.HasValue).Average(x => x.N10!.Value);
        md.Append($"| {name} | {Fmt(K(tun))} | {Fmt(K(rep))} | {rep.Count(x => x.Pred == x.Truth) / (double)rep.Count:P0} | {Fmt(ndcg)} |\n");
    }
    File.WriteAllText(Path.Combine(outDir, prefix + "saat.md"), md.ToString(), new UTF8Encoding(false));
    Console.WriteLine(md);
}

void Thresholds(Labels labels)
{
    var all = RunAll(new FitEngine(embedder, BaseW()));
    var tuning = set.Profiles.Select(p => p.Id).Where(IsTuning).ToHashSet();
    var pairs = all.Where(x => labels.Mean(x.Key).HasValue)
        .Select(x => (x.Key.P, Eligible: x.Value.Eligible, Score: x.Value.Score, Truth: (int)Math.Round(labels.Mean(x.Key)!.Value, MidpointRounding.AwayFromZero)))
        .ToList();
    static int Cls(bool eligible, double score, double t1, double t2, double t3) =>
        !eligible ? 0 : score >= t3 ? 3 : score >= t2 ? 2 : score >= t1 ? 1 : 0;
    double? Kappa(IEnumerable<(string P, bool Eligible, double Score, int Truth)> xs, double t1, double t2, double t3)
    {
        var l = xs.ToList();
        return Metrics.QuadraticKappa(l.Select(x => Cls(x.Eligible, x.Score, t1, t2, t3)).ToList(), l.Select(x => x.Truth).ToList());
    }
    double Exact(IEnumerable<(string P, bool Eligible, double Score, int Truth)> xs, double t1, double t2, double t3)
    {
        var l = xs.ToList();
        return l.Count(x => Cls(x.Eligible, x.Score, t1, t2, t3) == x.Truth) / (double)l.Count;
    }
    var tun = pairs.Where(x => tuning.Contains(x.P)).ToList();
    var rep = pairs.Where(x => !tuning.Contains(x.P)).ToList();

    (double T1, double T2, double T3, double K) best = (0, 0, 0, double.MinValue);
    for (double t1 = 15; t1 <= 55; t1 += 1)
        for (double t2 = t1 + 5; t2 <= 75; t2 += 1)
            for (double t3 = t2 + 5; t3 <= 95; t3 += 1)
            {
                var k = Kappa(tun, t1, t2, t3) ?? double.MinValue;
                // Eşitlikte mevcut sınırlara en yakın olanı tut (gereksiz oynamayı önler).
                if (k > best.K + 1e-9 || (Math.Abs(k - best.K) <= 1e-9 && Math.Abs(t1 - 35) + Math.Abs(t2 - 55) + Math.Abs(t3 - 75) < Math.Abs(best.T1 - 35) + Math.Abs(best.T2 - 55) + Math.Abs(best.T3 - 75)))
                    best = (t1, t2, t3, k);
            }

    var md = new StringBuilder($"# Etiket sınırları (motor {FitWeights.Default.EngineVersion}{(Opt("--deneme") is string dn ? ", deneme " + dn : "")}, model: {embedder?.ModelId ?? "yok"})\n\n");
    md.Append($"Etiketli çift: {pairs.Count} (ayar {tun.Count}, rapor {rep.Count}). Doğru cevap: etiket ortalamasının yuvarlanmışı (0–3).\n\n");
    md.Append("| Sınırlar (Az / Uyumlu / Çok) | kappa (ayar) | kappa (rapor) | tam isabet (rapor) |\n|---|---|---|---|\n");
    md.Append($"| Şu anki 35 / 55 / 75 | {Fmt(Kappa(tun, 35, 55, 75))} | {Fmt(Kappa(rep, 35, 55, 75))} | {Exact(rep, 35, 55, 75):P0} |\n");
    md.Append($"| Ayarlanan {best.T1} / {best.T2} / {best.T3} | {Fmt(best.K)} | {Fmt(Kappa(rep, best.T1, best.T2, best.T3))} | {Exact(rep, best.T1, best.T2, best.T3):P0} |\n\n");

    foreach (var (name, t1, t2, t3) in new[] { ("Şu anki", 35.0, 55.0, 75.0), ("Ayarlanan", best.T1, best.T2, best.T3) })
    {
        md.Append($"### Karışıklık tablosu, rapor profilleri ({name})\n\nSatır: etiket, sütun: motorun etiketi (0 = Uyumsuz/başvuramaz).\n\n| etiket \\ motor | 0 | 1 | 2 | 3 |\n|---|---|---|---|---|\n");
        for (var tr = 0; tr <= 3; tr++)
            md.Append($"| {tr} | {string.Join(" | ", Enumerable.Range(0, 4).Select(c => rep.Count(x => x.Truth == tr && Cls(x.Eligible, x.Score, t1, t2, t3) == c)))} |\n");
        md.Append('\n');
    }
    md.Append("Etiket dağılımı (tümü): " + string.Join(", ", Enumerable.Range(0, 4).Select(c => $"{c}: {pairs.Count(x => x.Truth == c)}")) + "\n");
    File.WriteAllText(Path.Combine(outDir, prefix + "esik.md"), md.ToString(), new UTF8Encoding(false));
    Console.WriteLine(md.ToString());
}

static string Fmt(double? v) => v is double d ? d.ToString("0.000") : "—";
static string Avg(IEnumerable<double?> v)
{
    var list = v.Where(x => x.HasValue).Select(x => x!.Value).ToList();
    return list.Count == 0 ? "—" : list.Average().ToString("0.000");
}

static string FindToolDir()
{
    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "EslestirmeDegerlendirme.csproj")))
        dir = dir.Parent;
    return dir?.FullName ?? throw new InvalidOperationException("Araç klasöründen çalıştırın (tools/EslestirmeDegerlendirme).");
}

// Modelin kendi eşiklerinin çevresi: eşikler modele göre değiştiği için ızgara mutlak değil göreli.
static double[] Around(double v, double step) => [Math.Round(v - 2 * step, 3), Math.Round(v - step, 3), v, Math.Round(v + step, 3), Math.Round(v + 2 * step, 3)];

// ------------------------------------------------------------------------------------------------
// Kalibrasyon: test kümesindeki gereksinim–kanıt cümlesi ve ilan konusu–ilgi metni çiftlerinin kosinüs dağılımı.
// Çiftlerin çoğu ilgisizdir; τ_alt ilgisizlerin üst dilimine, τ_üst açıkça ilgili örneklerin düzeyine konur.
// Örnek çiftler Türkçe, İngilizce ve karışık (TR–EN) ilgili/ilgisiz durumları gösterir.
void Calibrate(CachedEmbedder emb)
{
    static IEnumerable<string> Sentences(string? t) => (t ?? "").Split(['.', ';', '!', '?'], StringSplitOptions.RemoveEmptyEntries)
        .Select(x => x.Trim()).Where(x => x.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length >= 2);
    double Cos(string a, EmbedRole ra, string b, EmbedRole rb) => EmbeddingMath.Cosine(emb.Embed(a, ra), emb.Embed(b, rb));
    static double Pct(List<double> xs, double p) { var o = xs.OrderBy(x => x).ToList(); return o[Math.Clamp((int)Math.Round(p * (o.Count - 1)), 0, o.Count - 1)]; }

    var req = new List<double>();
    var topic = new List<double>();
    foreach (var (_, _, c) in set.Profiles)
    {
        var units = c.Experience.SelectMany(x => Sentences($"{x.Title}. {x.Summary}"))
            .Concat(c.Projects.SelectMany(x => Sentences($"{x.Title}. {x.Summary}")))
            .Concat(c.Education.SelectMany(x => Sentences(x.Thesis))).Distinct().ToList();
        var interests = new[] { c.Goal, c.Bio ?? "" }.Concat(c.Education.Select(x => x.Thesis ?? ""))
            .Concat(c.Projects.Select(x => $"{x.Title}. {x.Summary}")).Concat(c.Experience.Select(x => $"{x.Title}. {x.Summary}"))
            .Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
        foreach (var (_, _, l) in set.Listings)
        {
            foreach (var r in l.Requirements)
                foreach (var u in units) req.Add(Cos(r.Skill, EmbedRole.Query, u, EmbedRole.Passage));
            var t = $"{l.Title}. {l.Description}";
            if (interests.Count > 0) topic.Add(interests.Max(i => Cos(t, EmbedRole.Query, i, EmbedRole.Passage)));
        }
    }

    (string Kind, string A, string B)[] pairs =
    [
        ("TR ilgili", "Büyük dil modelleri (LLM)", "Açık kaynak bir dil modeline ders notlarını getirme (RAG) yöntemiyle bağlayan küçük bir uygulama"),
        ("TR ilgili", "Veri görselleştirme", "Datawrapper ile seçim sonuçlarını haritalara döktüm"),
        ("TR ilgili", "Laboratuvar güvenliği", "Kimya laboratuvarında atık yönetimi ve güvenlik kurallarından sorumluydum"),
        ("TR ilgisiz", "Flutter", "Yaz stajyeri"),
        ("TR ilgisiz", "SQL", "Keras ile transfer öğrenme kullanarak açık veri setinde %91 doğruluk elde ettim"),
        ("TR ilgisiz", "Nitel araştırma", "Arduino ile sera sıcaklığını ölçen bir devre kurdum"),
        ("EN ilgili", "Large language models", "Built a small app connecting an open-source language model to lecture notes with retrieval"),
        ("EN ilgili", "Data visualization", "Created interactive election maps with Datawrapper"),
        ("EN ilgisiz", "Flutter", "Summer intern"),
        ("EN ilgisiz", "Qualitative research", "Built an Arduino circuit to measure greenhouse temperature"),
        ("TR–EN ilgili", "Büyük dil modelleri (LLM)", "Built a small app connecting an open-source language model to lecture notes with retrieval"),
        ("TR–EN ilgili", "Veri görselleştirme", "Created interactive election maps with Datawrapper"),
        ("EN–TR ilgili", "Data visualization", "Datawrapper ile seçim sonuçlarını haritalara döktüm"),
        ("TR–EN ilgisiz", "Nitel araştırma", "Built an Arduino circuit to measure greenhouse temperature"),
    ];

    var md = new StringBuilder($"# Kalibrasyon: {emb.ModelId}\n\n");
    md.Append("## Test kümesi kosinüs dağılımı\n\n| Çift | n | %50 | %90 | %95 | %99 | %99,5 | en çok |\n|---|---|---|---|---|---|---|---|\n");
    foreach (var (name, xs) in new[] { ("Gereksinim–kanıt cümlesi", req), ("İlan konusu–en yakın ilgi metni", topic) })
        md.Append($"| {name} | {xs.Count} | {Pct(xs, .5):0.000} | {Pct(xs, .9):0.000} | {Pct(xs, .95):0.000} | {Pct(xs, .99):0.000} | {Pct(xs, .995):0.000} | {xs.Max():0.000} |\n");
    md.Append("\n## Örnek çiftler\n\n| Tür | Gereksinim | Kanıt | Kosinüs |\n|---|---|---|---|\n");
    foreach (var (k, a, b) in pairs) md.Append($"| {k} | {a} | {b} | {Cos(a, EmbedRole.Query, b, EmbedRole.Passage):0.000} |\n");
    var name2 = new string(emb.ModelId.Split('/').Last().Where(char.IsLetterOrDigit).ToArray());
    File.WriteAllText(Path.Combine(outDir, $"kalibre_{name2}.md"), md.ToString(), new UTF8Encoding(false));
    Console.WriteLine(md.ToString());
}

// ------------------------------------------------------------------------------------------------
// Profil uyumu denemesi (20.12): F3 kaldırılır, F2 profilin bütün metinleriyle hesaplanır. Seçenekler ayar
// profillerinde (tek numaralı) etiket kappa'sına göre seçilir (sınırlar 35/55/75 sabit); rapor profilleri yalnızca
// sonuç için. Eşikler (alt/üst) da burada seçilir.
void ProfileTune(Labels labels)
{
    var b0 = FitWeights.Default.ForModel(embedder?.Thresholds);
    var tuning = set.Profiles.Select(p => p.Id).Where(IsTuning).ToHashSet();
    static int Cls(FitReport r) => !r.Eligible ? 0 : r.Score >= 75 ? 3 : r.Score >= 55 ? 2 : r.Score >= 35 ? 1 : 0;
    (double? KT, double? KR, double ExR, double? RhoT, double? RhoR, double? N10R, double WeakF2, int[] Dist) Measure(FitWeights wts)
    {
        var all = RunAll(new FitEngine(embedder, wts));
        var lab = all.Where(x => labels.Mean(x.Key).HasValue)
            .Select(x => (x.Key.P, R: x.Value, Truth: (int)Math.Round(labels.Mean(x.Key)!.Value, MidpointRounding.AwayFromZero))).ToList();
        var tun = lab.Where(x => tuning.Contains(x.P)).ToList();
        var rep = lab.Where(x => !tuning.Contains(x.P)).ToList();
        double? K(List<(string P, FitReport R, int Truth)> xs) => Metrics.QuadraticKappa(xs.Select(x => Cls(x.R)).ToList(), xs.Select(x => x.Truth).ToList());
        var rt = PerProfile(all, k => labels.Mean(k), tuning);
        var rr = PerProfile(all, k => labels.Mean(k), set.Profiles.Select(p => p.Id).Where(p => !tuning.Contains(p)));
        var elig = lab.Where(x => x.R.Eligible && x.R.Features.Any(f => f.Key == "F2")).ToList();
        var weak = elig.Count == 0 ? 0 : elig.Count(x => x.R.Features.First(f => f.Key == "F2").Value < wts.StrengthMedium) / (double)elig.Count;
        return (K(tun), K(rep), rep.Count(x => Cls(x.R) == x.Truth) / (double)rep.Count,
            rt.Where(x => x.Rho.HasValue).Select(x => x.Rho!.Value).DefaultIfEmpty().Average(),
            rr.Where(x => x.Rho.HasValue).Select(x => x.Rho!.Value).DefaultIfEmpty().Average(),
            rr.Where(x => x.N10.HasValue).Select(x => x.N10!.Value).DefaultIfEmpty().Average(),
            weak, Enumerable.Range(0, 4).Select(c => rep.Count(x => Cls(x.R) == c)).ToArray());
    }

    // --sabit: ızgara yok; yakın kümede seçilen ayar (20.12) yeni kümede ayarlanmadan ölçülür.
    var fixedRun = argv.Contains("--sabit");
    var grid = new List<(string Name, FitWeights W)>();
    if (fixedRun) grid.Add(("k=1, cümle=hepsi, eğitim=var, eşik 0.30–0.55 (yakın kümede seçildi)", ProfileW(b0, 1, 0, true, 0.30, 0.55)));
    else foreach (var k in new[] { 1, 2, 3 })
        foreach (var s in new[] { 0, 1, 2 })
            foreach (var e in new[] { true, false })
                foreach (var lo in new[] { 0.25, 0.30, 0.35, 0.40 })
                    foreach (var span in new[] { 0.10, 0.15, 0.20, 0.25 })
                        grid.Add(($"k={k}, cümle={(s == 0 ? "hepsi" : s)}, eğitim={(e ? "var" : "yok")}, eşik {lo:0.00}–{lo + span:0.00}",
                            ProfileW(b0, k, s, e, lo, Math.Round(lo + span, 2))));

    var scored = new List<(string Name, FitWeights W, double? KT, double? RhoT)>();
    var n = 0;
    foreach (var (name, wts) in grid)
    {
        var m = Measure(wts);
        scored.Add((name, wts, m.KT, m.RhoT));
        if (++n % 50 == 0) Console.WriteLine($"{n}/{grid.Count}");
    }
    var ranked = scored.OrderByDescending(x => x.KT ?? -1).ThenByDescending(x => x.RhoT ?? -1).ToList();
    var best = ranked[0];

    var md = new StringBuilder($"# Profil uyumu denemesi (motor {b0.EngineVersion} tabanı, model: {embedder?.ModelId ?? "yok"})\n\n");
    md.Append("Deneme: F3 (düzey ve bölüm) puana girmez; F2 = ilan konusu ile profilin bütün metinleri (en yakın k metnin ortalaması). ");
    md.Append("Ağırlıklar F1 0,55 / F2 0,30 / F4 0,15. Seçim yalnızca ayar profillerinde (kappa, sınırlar 35/55/75 sabit).\n\n");
    md.Append($"## Ayar profillerinde en iyi 10 (toplam {grid.Count} seçenek)\n\n| Seçenek | kappa (ayar) | Spearman (ayar) |\n|---|---|---|\n");
    foreach (var x in ranked.Take(10)) md.Append($"| {x.Name} | {Fmt(x.KT)} | {Fmt(x.RhoT)} |\n");

    md.Append("\n## Karşılaştırma (rapor profilleri; ayarda kullanılmadı)\n\n");
    md.Append("| Motor | kappa (ayar) | kappa (rapor) | tam isabet (rapor) | Spearman (rapor) | NDCG@10 (rapor) | F2 zayıf payı | rapor etiket dağılımı 0/1/2/3 |\n|---|---|---|---|---|---|---|---|\n");
    foreach (var (name, wts) in new[] { ($"Şu anki ({b0.EngineVersion})", b0), ($"Şu anki, konu alt eşiği 0,30", b0 with { TopicLow = 0.30 }), ($"Deneme: {best.Name}", best.W),
                 ("Deneme, aynı seçenek, eşik = konu eşikleri", best.W with { ProfileLow = null, ProfileHigh = null }) })
    {
        var m = Measure(wts);
        md.Append($"| {name} | {Fmt(m.KT)} | {Fmt(m.KR)} | {m.ExR:P0} | {Fmt(m.RhoR)} | {Fmt(m.N10R)} | {m.WeakF2:P0} | {string.Join("/", m.Dist)} |\n");
    }
    {
        var all = RunAll(new FitEngine(embedder, b0));
        var el = all.Where(x => labels.Mean(x.Key).HasValue && x.Value.Eligible).Select(x => x.Value.Features.First(f => f.Key == "F3").Value).ToList();
        md.Append($"\nŞu anki motorda başvurulabilen etiketli çiftlerde F3 ortalaması {el.DefaultIfEmpty().Average():0.00}, F3 = 1 olanların payı {(el.Count == 0 ? 0 : el.Count(v => v >= 0.999) / (double)el.Count):P0} ({el.Count} çift).\n");
    }
    md.Append("\nF2 zayıf payı: başvurulabilen etiketli çiftlerde F2 < 0,45 (\"Zayıf\" gösterilen) olanların oranı.\n");
    File.WriteAllText(Path.Combine(outDir, prefix + "profil_ayar.md"), md.ToString(), new UTF8Encoding(false));
    Console.WriteLine(md.ToString());
}
