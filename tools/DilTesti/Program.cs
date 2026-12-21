using System.Text.Json;
using Asisteer.Services;
using EslestirmeDegerlendirme;

// Dil testi: konu test kümesinin (15 ilan, 36 profil, 540 çift) Türkçe ve İngilizce sürümleriyle
// üç gömme modelini dört dil birleşiminde karşılaştırır (ilan dili × profil dili).
// Çalıştırma (depo kökünden): dotnet run --project tools/DilTesti -- tools/DilTesti [google]
// "google" verilirse gemini-embedding-2 de ölçülür (ücretli, vektörler sonuc/google_gomme_onbellek.jsonl'da önbelleklenir).
Console.OutputEncoding = System.Text.Encoding.UTF8;
var dir = args.Length > 0 ? args[0] : "tools/DilTesti";
var root = Path.GetFullPath(Path.Combine(dir, "..", ".."));
var models = new List<(string Name, IEmbeddingProvider P)>
{
    ("turkish-e5-large", OnnxEmbeddingProvider.Load(Path.Combine(root, "modeller", "turkish-e5"), 0)),
    ("multilingual-e5-large-instruct", OnnxEmbeddingProvider.Load(Path.Combine(root, "modeller", "e5-instruct"), 0)),
};
if (args.Contains("google"))
    models.Add(("gemini-embedding-2 (Google)", new GoogleGomme("gemini-embedding-2", Path.Combine(root, "tools", "EslestirmeDegerlendirme", "sonuc"), null)));

Data Load(string f) => JsonSerializer.Deserialize<Data>(File.ReadAllText(Path.Combine(dir, f)), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
var TR = Load("veri_tr.json"); var EN = Load("veri_en.json");
var combos = new (string Name, Data L, Data P)[] { ("TR ↔ TR", TR, TR), ("TR ilan ↔ EN profil", TR, EN), ("EN ilan ↔ TR profil", EN, TR), ("EN ↔ EN", EN, EN) };

double Cos(float[] a, float[] b) { double s = 0, na = 0, nb = 0; for (var i = 0; i < a.Length; i++) { s += a[i] * b[i]; na += a[i] * a[i]; nb += b[i] * b[i]; } return s / Math.Sqrt(na * nb); }
double Auc(IList<double> pos, IList<double> neg) { double n = 0; foreach (var a in pos) foreach (var b in neg) n += a > b ? 1 : a == b ? 0.5 : 0; return n / (pos.Count * (double)neg.Count); }
double Pct(IList<double> xs, double q) { var s = xs.OrderBy(x => x).ToList(); return s[(int)Math.Min(s.Count - 1, Math.Floor(q * s.Count))]; }

Console.WriteLine("Konu uyumu: profil birimleri (hedef, \"proje adı. özet\") ile bütün ilan metninin en yüksek kosinüsü.");
Console.WriteLine("Eşik her modelde TR ↔ TR'den aynı kuralla: ilgisiz çiftlerin %3'ü Orta+ (turkish-e5'in sitedeki eşiğiyle aynı oran).");
Console.WriteLine();
Console.WriteLine("| Model | Dil | aynı Orta+ | zor aynı Orta+ | yakın Orta+ | ilgisiz yanlış Orta+ | AUC aynı/ilgisiz | AUC zor/ilgisiz | gerçek DeepVerify sırası | %3 için gereken eşik kayması |");
Console.WriteLine("|---|---|---|---|---|---|---|---|---|---|");
var skillLines = new List<string>();
foreach (var (mname, prov) in models)
{
    var cache = new Dictionary<(string, EmbedRole), float[]>();
    float[] V(string t, EmbedRole r) { if (!cache.TryGetValue((t, r), out var v)) cache[(t, r)] = v = prov.Embed([t], r)[0]; return v; }
    double? thr = null;
    foreach (var (cname, LD, PD) in combos)
    {
        var rows = new List<(string P, string L, string K, double C)>();
        foreach (var c in TR.Ciftler)
        {
            string pid = c[0].GetString()!, lid = c[1].GetString()!, k = c[2].GetString()!;
            var l = LD.Ilanlar[lid]; var p = PD.Profiller[pid];
            var q = V($"{l[0]}. {l[1]}", EmbedRole.Query);
            var units = new List<string>(); if (!string.IsNullOrEmpty(p.Hedef)) units.Add(p.Hedef);
            units.AddRange(p.Projeler.Select(x => $"{x[0]}. {x[1]}"));
            rows.Add((pid, lid, k, units.Max(u => Cos(q, V(u, EmbedRole.Passage)))));
        }
        var un = rows.Where(r => r.K == "ilgisiz").Select(r => r.C).ToList();
        var t97 = Pct(un, 0.97);
        thr ??= t97;
        string Rate(string k) { var g = rows.Where(r => r.K == k).ToList(); return $"{g.Count(r => r.C >= thr) * 100.0 / g.Count:0}%"; }
        var same = rows.Where(r => r.K is "aynı" or "zor aynı").Select(r => r.C).ToList();
        var zor = rows.Where(r => r.K == "zor aynı").Select(r => r.C).ToList();
        // Gerçek DeepVerify (S00) için gerçek ilanın (L01R) 15 ilan içindeki sırası
        var s00 = rows.Where(r => r.P == "S00").OrderByDescending(r => r.C).Select(r => r.L).ToList();
        Console.WriteLine($"| {mname} | {cname} | {Rate("aynı")} | {Rate("zor aynı")} | {Rate("yakın")} | {un.Count(x => x >= thr) * 100.0 / un.Count:0.0}% | {Auc(same, un):0.000} | {Auc(zor, un):0.000} | {s00.IndexOf("L01R") + 1}/15 | {t97 - thr:+0.000;-0.000;0.000} |");
    }
    // Beceri: Türkçe katalog adı (sorgu) ↔ İngilizce yazım (kanıt)
    var right = Skills.All.Select(s => Cos(V(s.Tr, EmbedRole.Query), V(s.En, EmbedRole.Passage))).ToList();
    var wrong = new List<double>();
    for (var i = 0; i < Skills.All.Length; i++) for (var j = 0; j < Skills.All.Length; j++) if (i != j) wrong.Add(Cos(V(Skills.All[i].Tr, EmbedRole.Query), V(Skills.All[j].En, EmbedRole.Passage)));
    var w97 = Pct(wrong, 0.97);
    // Her beceri için doğru İngilizce karşılık, 30 aday içinde ilk sırada mı?
    var top1 = Skills.All.Select((s, i) => Skills.All.Select((o, j) => (j, Cos(V(s.Tr, EmbedRole.Query), V(o.En, EmbedRole.Passage)))).MaxBy(x => x.Item2).j == i).Count(x => x);
    skillLines.Add($"| {mname} | {Auc(right, wrong):0.000} | {top1}/30 | {right.Count(x => x >= w97)}/30 |");
}
Console.WriteLine();
Console.WriteLine("Beceri katmanı: 30 Türkçe katalog becerisi ↔ İngilizce yazımı (870 yanlış çift karşısında).");
Console.WriteLine();
Console.WriteLine("| Model | AUC doğru/yanlış | doğru karşılık 1. sırada | doğru çift yanlışların %97'sinin üstünde |");
Console.WriteLine("|---|---|---|---|");
foreach (var l in skillLines) Console.WriteLine(l);
foreach (var (_, p) in models) if (p is GoogleGomme g) Console.WriteLine($"\nGoogle'a giden yeni çağrı: {g.Calls}");

record Data(Dictionary<string, string[]> Ilanlar, Dictionary<string, Prof> Profiller, List<JsonElement[]> Ciftler);
record Prof(string Hedef, List<string[]> Projeler);
static class Skills
{
    public static readonly (string Tr, string En)[] All =
    [
        ("Doğal dil işleme", "Natural language processing"), ("Makine öğrenmesi", "Machine learning"), ("Derin öğrenme", "Deep learning"),
        ("Görüntü işleme", "Image processing"), ("Bilgisayarlı görü", "Computer vision"), ("Veri analizi", "Data analysis"),
        ("Veri madenciliği", "Data mining"), ("Siber güvenlik", "Cyber security"), ("Bilgisayar ağları", "Computer networks"),
        ("Gömülü sistemler", "Embedded systems"), ("Nesnelerin interneti", "Internet of Things"), ("Sonlu elemanlar analizi", "Finite element analysis"),
        ("Sinyal işleme", "Signal processing"), ("Yapı dinamiği", "Structural dynamics"), ("İstatistik", "Statistics"),
        ("Ekonometri", "Econometrics"), ("Biyoinformatik", "Bioinformatics"), ("Optimizasyon", "Optimization"),
        ("Robotik", "Robotics"), ("Bulut bilişim", "Cloud computing"), ("Veritabanı yönetimi", "Database management"),
        ("Mobil uygulama geliştirme", "Mobile app development"), ("Web geliştirme", "Web development"), ("Oyun geliştirme", "Game development"),
        ("Proje yönetimi", "Project management"), ("Zaman serisi analizi", "Time series analysis"), ("Hidroloji", "Hydrology"),
        ("Deprem mühendisliği", "Earthquake engineering"), ("Malzeme karakterizasyonu", "Materials characterization"), ("Anket tasarımı", "Survey design"),
    ];
}
