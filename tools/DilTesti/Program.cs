using System.Text.Json;
using Asisteer.Services;

Console.OutputEncoding = System.Text.Encoding.UTF8;
// Çalıştırma (depo kökünden): dotnet run --project tools/DilTesti -- tools/DilTesti
var dir = args.Length > 0 ? args[0] : "tools/DilTesti";
var modelDir = Path.GetFullPath(Path.Combine(dir, "..", "..", "modeller", "turkish-e5"));
var model = OnnxEmbeddingProvider.Load(modelDir, 0);
var cfgJson = JsonDocument.Parse(File.ReadAllText(Path.Combine(modelDir, "asisteer_model.json"))).RootElement;
string QTR = cfgJson.GetProperty("QueryPrefix").GetString()!;
const string QGEN = "Instruct: Given a search query, retrieve relevant passages that best answer the query\nQuery: ";
var cache = new Dictionary<string, float[]>();
float[] V(string text, string prefix)
{
    var k = prefix + "\u0001" + text;
    if (!cache.TryGetValue(k, out var v))
    {
        v = model.Embed([prefix + text], EmbedRole.Passage)[0];
        var n = (float)Math.Sqrt(v.Sum(x => x * x)); v = v.Select(x => x / n).ToArray();
        cache[k] = v;
    }
    return v;
}
double Cos(float[] a, float[] b) { double s = 0; for (var i = 0; i < a.Length; i++) s += a[i] * b[i]; return s; }
double Scale(double c, double lo, double hi) => Math.Clamp((c - lo) / (hi - lo), 0, 1);

Data Load(string f) => JsonSerializer.Deserialize<Data>(File.ReadAllText(Path.Combine(dir, f)), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
var TR = Load("veri_tr.json"); var EN = Load("veri_en.json");

// Konu uyumu: motor 2.7.9 gibi: birimler = hedef + "ad. özet"; sorgu = bütün ilan, başlık ayrıca (bütün ilanla kos >= 0,40 ise)
List<(string P, string L, string K, double Cos, double F2)> Run(Data ilanD, Data profD, string qpre)
{
    var res = new List<(string, string, string, double, double)>();
    foreach (var c in TR.Ciftler)
    {
        string pid = c[0].GetString()!, lid = c[1].GetString()!, k = c[2].GetString()!;
        var l = ilanD.Ilanlar[lid]; var p = profD.Profiller[pid];
        var full = V($"{l[0]}. {l[1]}", qpre); var title = V(l[0], qpre);
        var units = new List<string>(); if (!string.IsNullOrEmpty(p.Hedef)) units.Add(p.Hedef);
        units.AddRange(p.Projeler.Select(x => $"{x[0]}. {x[1]}"));
        var best = units.Max(u => { var uv = V(u, ""); var cf = Cos(full, uv); return cf >= 0.40 ? Math.Max(cf, Cos(title, uv)) : cf; });
        res.Add((pid, lid, k, best, Scale(best, 0.30, 0.55)));
    }
    return res;
}
double Auc(List<double> pos, List<double> neg) { double n = 0; foreach (var a in pos) foreach (var b in neg) n += a > b ? 1 : a == b ? 0.5 : 0; return n / (pos.Count * neg.Count); }
string Row(string name, List<(string P, string L, string K, double Cos, double F2)> r)
{
    var g = r.GroupBy(x => x.K).ToDictionary(x => x.Key, x => x.ToList());
    string P(string k, double th) => $"{g[k].Count(x => x.F2 >= th) * 100.0 / g[k].Count,3:0}%";
    var same = g["aynı"].Concat(g["zor aynı"]).Select(x => x.Cos).ToList();
    var dv = r.First(x => x.P == "S00" && x.L == "L01R").F2;
    return $"| {name} | {g["aynı"].Average(x => x.F2):0.00} | {P("aynı", .45)} | {P("aynı", .75)} | {P("zor aynı", .45)} | {P("zor aynı", .75)} | {P("yakın", .45)} | {P("ilgisiz", .45)} ({g["ilgisiz"].Count(x => x.F2 >= .45)}) | {g["ilgisiz"].Average(x => x.Cos):0.000} | {Auc(same, g["ilgisiz"].Select(x => x.Cos).ToList()):0.000} | {dv:0.00} |";
}
Console.WriteLine("| İlan ↔ profil | aynı ort F2 | aynı Orta+ | aynı Güçlü | zor Orta+ | zor Güçlü | yakın Orta+ | ilgisiz yanlış Orta+ | ilgisiz ort kos | AUC aynı/ilgisiz | gerçek DeepVerify |");
Console.WriteLine("|---|---|---|---|---|---|---|---|---|---|---|");
var runs = new (string, Data, Data, string)[]
{
    ("TR ↔ TR (bugünkü)", TR, TR, QTR), ("TR ilan ↔ EN profil", TR, EN, QTR), ("EN ilan ↔ TR profil", EN, TR, QTR), ("EN ↔ EN", EN, EN, QTR),
    ("TR ↔ TR, dilsiz talimat", TR, TR, QGEN), ("TR ilan ↔ EN profil, dilsiz talimat", TR, EN, QGEN), ("EN ilan ↔ TR profil, dilsiz talimat", EN, TR, QGEN), ("EN ↔ EN, dilsiz talimat", EN, EN, QGEN),
};
var all = new Dictionary<string, List<(string P, string L, string K, double Cos, double F2)>>();
foreach (var (n, a, b, q) in runs.Where(x => !x.Item1.Contains("dilsiz"))) { var r = Run(a, b, q); all[n] = r; Console.WriteLine(Row(n, r)); }


Console.WriteLine();
foreach (var n in new[] { "TR ↔ TR (bugünkü)", "TR ilan ↔ EN profil", "EN ilan ↔ TR profil", "EN ↔ EN" })
{
    var r = all[n];
    foreach (var lo in new[] { 0.30, 0.32, 0.34, 0.36, 0.38, 0.40 })
    {
        double F(double c) => Scale(c, lo, lo + 0.25);
        var un = r.Where(x => x.K == "ilgisiz").ToList(); var same = r.Where(x => x.K == "aynı").ToList(); var zor = r.Where(x => x.K == "zor aynı").ToList(); var yak = r.Where(x => x.K == "yakın").ToList();
        Console.WriteLine($"{n} eşik {lo:0.00}/{lo+0.25:0.00}: ilgisiz yanlış Orta+ {un.Count(x => F(x.Cos) >= .45) * 100.0 / un.Count:0.0}% | aynı Orta+ {same.Count(x => F(x.Cos) >= .45) * 100.0 / same.Count:0}% Güçlü {same.Count(x => F(x.Cos) >= .75) * 100.0 / same.Count:0}% | zor Orta+ {zor.Count(x => F(x.Cos) >= .45) * 100.0 / zor.Count:0}% Güçlü {zor.Count(x => F(x.Cos) >= .75) * 100.0 / zor.Count:0}% | yakın Orta+ {yak.Count(x => F(x.Cos) >= .45) * 100.0 / yak.Count:0}%");
    }
}

// Beceri katmanı: ilan becerisi (Türkçe katalog adı, sorgu) ↔ CV'deki İngilizce yazımı (kanıt metni)
(string Tr, string En)[] skills =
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
double Sem(double c) => 0.7 * Math.Clamp((c - 0.33) / (0.45 - 0.33), 0, 1);
var right = skills.Select(s => Cos(V(s.Tr, QTR), V(s.En, ""))).ToList();
var wrong = new List<double>();
for (var i = 0; i < skills.Length; i++) for (var j = 0; j < skills.Length; j++) if (i != j) wrong.Add(Cos(V(skills[i].Tr, QTR), V(skills[j].En, "")));
var trtr = skills.Select(s => Cos(V(s.Tr, QTR), V(s.Tr, ""))).ToList();
var enen = skills.Select(s => Cos(V(s.En, QTR), V(s.En, ""))).ToList();
Console.WriteLine();
Console.WriteLine($"Beceri TR→EN doğru çift: ort kos {right.Average():0.000}, en düşük {right.Min():0.000}; anlamsal değer ≥0,6 (kısmen): {right.Count(c => Sem(c) >= 0.6)}/{right.Count}, >0: {right.Count(c => Sem(c) > 0)}/{right.Count}");
Console.WriteLine($"Beceri TR→EN yanlış çift ({wrong.Count}): ort kos {wrong.Average():0.000}, en yüksek {wrong.Max():0.000}; anlamsal >0: {wrong.Count(c => Sem(c) > 0)}, ≥0,6: {wrong.Count(c => Sem(c) >= 0.6)}");
Console.WriteLine($"Aynı dil kendisiyle: TR ort {trtr.Average():0.000}, EN ort {enen.Average():0.000}");
foreach (var (s, c) in skills.Zip(right).OrderBy(x => x.Second).Take(8)) Console.WriteLine($"  en zayıf: {s.Tr} ↔ {s.En}: {c:0.000} → {Sem(c):0.00}");
var top = new List<(string, string, double)>();
for (var i = 0; i < skills.Length; i++) for (var j = 0; j < skills.Length; j++) if (i != j) top.Add((skills[i].Tr, skills[j].En, Cos(V(skills[i].Tr, QTR), V(skills[j].En, ""))));
foreach (var t in top.OrderByDescending(x => x.Item3).Take(6)) Console.WriteLine($"  en yüksek yanlış: {t.Item1} ↔ {t.Item2}: {t.Item3:0.000} → {Sem(t.Item3):0.00}");
// En çok değişen çiftler (TR↔TR'ye göre)
Console.WriteLine();
foreach (var n in new[] { "TR ilan ↔ EN profil", "EN ↔ EN" })
{
    var basis = all["TR ↔ TR (bugünkü)"]; var other = all[n];
    var d = basis.Zip(other).Where(x => x.First.K != "ilgisiz").Select(x => (x.First.P, x.First.L, x.First.K, x.First.F2, x.Second.F2)).OrderBy(x => x.Item5 - x.Item4).Take(5);
    foreach (var x in d) Console.WriteLine($"  {n} en çok düşen: {x.P}-{x.L} ({x.K}) {x.Item4:0.00} → {x.Item5:0.00}");
}

record Data(Dictionary<string, string[]> Ilanlar, Dictionary<string, Prof> Profiller, List<JsonElement[]> Ciftler);
record Prof(string Hedef, List<string[]> Projeler);
