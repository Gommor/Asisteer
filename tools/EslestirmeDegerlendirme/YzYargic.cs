using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;

namespace EslestirmeDegerlendirme;

/// <summary>
/// Yapay zekâ yargıcı (PİLOT): insan etiketleri gelmeden önce aynı yönergeyle bir Gemini modeline 0–3 puan verdirir.
/// Sonuç yalnızca ön izlemedir; tezde "insan etiketleriyle ayarlandı" yerine kullanılamaz (ESLESTIRME_PLANI.md:
/// yapay zekâ yargıcı ayar ve doğru cevap için kullanılmaz). Her tekrar ayrı bir "etiketleyici" sütunu olur
/// (y1, y2, y3); ilan sırası her tekrarda farklı karıştırılır (sıra etkisini azaltmak için).
/// Anahtar sitenin user-secrets kaydından okunur, ekrana ve dosyaya yazılmaz. Test kümesi uydurmadır.
/// </summary>
public static class YzYargic
{
    private const string SecretsId = "64cf72e3-c214-4389-a1ad-31fa13f73da6"; // Asisteer.csproj ile aynı
    private const string Api = "https://generativelanguage.googleapis.com/v1beta/";

    private static string Key()
    {
        var config = new ConfigurationBuilder().AddUserSecrets(SecretsId).AddEnvironmentVariables().Build();
        var key = (config["Gemini:ApiKey"] ?? "").Trim();
        if (key.Length == 0) throw new InvalidOperationException("Gemini:ApiKey user-secrets kaydında yok.");
        return key;
    }

    private static HttpClient Http()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromMinutes(6) };
        http.DefaultRequestHeaders.Add("x-goog-api-key", Key());
        return http;
    }

    /// <summary>Anahtarın erişebildiği modeller (yalnızca adlar).</summary>
    public static async Task ListModelsAsync()
    {
        using var http = Http();
        string? page = null;
        do
        {
            var json = await http.GetFromJsonAsync<JsonObject>(Api + "models?pageSize=200" + (page is null ? "" : "&pageToken=" + page));
            foreach (var m in json!["models"]!.AsArray())
            {
                var methods = string.Join(",", m!["supportedGenerationMethods"]!.AsArray().Select(x => x!.ToString()));
                if (methods.Contains("generateContent") || methods.Contains("embed"))
                    Console.WriteLine($"{m["name"]}\t{m["displayName"]}\t{methods}");
            }
            page = json["nextPageToken"]?.ToString();
        } while (!string.IsNullOrEmpty(page));
    }

    /// <summary>Bir modelin Google'daki tanımı (açıklama, giriş/çıkış sınırı, düşünme desteği).</summary>
    public static async Task ModelInfoAsync(IEnumerable<string> names)
    {
        using var http = Http();
        foreach (var n in names)
        {
            var resp = await http.GetAsync(Api + "models/" + n);
            Console.WriteLine($"--- {n}: HTTP {(int)resp.StatusCode}");
            Console.WriteLine(await resp.Content.ReadAsStringAsync());
        }
    }

    private const string Guide = """
        Sen bir değerlendiricisin. Kullanıcı mesajında bir öğrenci profili ve numaralı proje ilanları var.
        Kendini ilanı açan akademisyen ya da öğrenciye danışmanlık yapan biri yerine koy:
        "Bu öğrenciye bu ilana başvurmasını ne kadar önerirdim?"

        Puanlar (yalnızca tam sayı):
        0 = Uygun değil. Başvurmasını önermem (alan çok farklı, gerekli becerilerin çoğu yok ya da başvuramaz).
        1 = Zayıf. Bazı şeyler tutuyor ama önemli eksikler var.
        2 = Uygun. Gerekli şeylerin çoğu var; birkaç eksikle başvurabilir.
        3 = Çok uygun. Tam bu öğrenci için.

        Başvuru koşulları: İlanın aday düzeyi, bölüm, çalışma şekli ya da şehri öğrenciye uymuyorsa öğrenci başvuramaz; bu durumda 0 ver.
        Yerinde ve hibrit ilanlarda öğrencinin şehri ilanın şehirlerinden birine günlük gidip gelinebilecek yakınlıkta olmalı (ör. İstanbul–Kocaeli olur, İstanbul–Ankara olmaz) ya da öğrenci taşınmaya açık olmalı.
        Profilin tamamına bak: beceri listesine yazılmamış ama deneyim, proje ya da tezde anlatılan bir beceri de sayılır.
        Haftalık saat ve konu ilgisi de kararını etkileyebilir.
        Her ilanı ayrı değerlendir; ilanları birbiriyle kıyaslayıp puan dağıtma.

        Çıktı: her ilan için bir kayıt; ilan alanı ilanın kodu (ör. I07), puan 0-3 tam sayı, gerekce en fazla 25 kelime.
        """;

    private static readonly JsonObject Schema = new()
    {
        ["type"] = "OBJECT",
        ["properties"] = new JsonObject
        {
            ["puanlar"] = new JsonObject
            {
                ["type"] = "ARRAY",
                ["items"] = new JsonObject
                {
                    ["type"] = "OBJECT",
                    ["properties"] = new JsonObject
                    {
                        ["ilan"] = new JsonObject { ["type"] = "STRING" },
                        ["puan"] = new JsonObject { ["type"] = "INTEGER" },
                        ["gerekce"] = new JsonObject { ["type"] = "STRING" },
                    },
                    ["required"] = new JsonArray("ilan", "puan", "gerekce"),
                },
            },
        },
        ["required"] = new JsonArray("puanlar"),
    };

    /// <summary>
    /// Her profil için tek çağrı (20 ilan birlikte), <paramref name="repeats"/> tekrar. Var olan satırlar atlanır,
    /// böylece kota dolup yarıda kalırsa kaldığı yerden sürer. Çıktı: sonuc/yz_ham.jsonl (gerekçeli), sonuc/yz_etiketler.csv.
    /// </summary>
    public static async Task LabelAsync(string dataDir, string outDir, string model, int repeats, int delayMs, string name = "yz")
    {
        var profiles = JsonNode.Parse(File.ReadAllText(Path.Combine(dataDir, "profiller.json")))!.AsArray();
        var listings = JsonNode.Parse(File.ReadAllText(Path.Combine(dataDir, "ilanlar.json")))!.AsArray();
        var rawPath = Path.Combine(outDir, $"{name}_ham.jsonl");
        var done = new HashSet<(string P, int R)>();
        if (File.Exists(rawPath))
            foreach (var line in File.ReadAllLines(rawPath).Where(l => l.Length > 0))
            {
                var o = JsonNode.Parse(line)!;
                if ((string)o["model"]! == model) done.Add(((string)o["profil"]!, (int)o["tekrar"]!));
            }

        using var http = Http();
        foreach (var r in Enumerable.Range(1, repeats))
            foreach (var p in profiles)
            {
                var pid = (string)p!["id"]!;
                if (done.Contains((pid, r))) continue;
                var order = listings.Select(x => x!).ToList();
                var rng = new Random(1000 * r + int.Parse(pid[1..]));
                order = order.OrderBy(_ => rng.Next()).ToList();

                var user = new StringBuilder("ÖĞRENCİ PROFİLİ\n").Append(ProfileText(p)).Append("\n\nİLANLAR\n");
                foreach (var l in order) user.Append("\n[").Append((string)l["id"]!).Append("]\n").Append(ListingText(l)).Append('\n');

                var body = new JsonObject
                {
                    ["systemInstruction"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = Guide }) },
                    ["contents"] = new JsonArray(new JsonObject
                    {
                        ["role"] = "user",
                        ["parts"] = new JsonArray(new JsonObject { ["text"] = user.ToString() }),
                    }),
                    ["generationConfig"] = new JsonObject
                    {
                        ["responseMimeType"] = "application/json",
                        ["responseSchema"] = Schema.DeepClone(),
                    },
                };

                JsonArray? scores = null;
                for (var attempt = 1; attempt <= 6 && scores is null; attempt++)
                {
                    var resp = await http.PostAsJsonAsync(Api + $"models/{model}:generateContent", body);
                    var text = await resp.Content.ReadAsStringAsync();
                    if ((int)resp.StatusCode == 429 || (int)resp.StatusCode >= 500)
                    {
                        var wait = TimeSpan.FromSeconds(Math.Min(300, 20 * Math.Pow(2, attempt - 1)));
                        Console.WriteLine($"{pid} tekrar {r}: {(int)resp.StatusCode}, {wait.TotalSeconds:0} sn bekleniyor");
                        if ((int)resp.StatusCode == 429 && text.Contains("PerDay", StringComparison.OrdinalIgnoreCase))
                        {
                            Console.WriteLine("Günlük kota doldu; yarın aynı komutla kaldığı yerden sürer.");
                            WriteCsv(outDir, model, repeats, name);
                            return;
                        }
                        await Task.Delay(wait);
                        continue;
                    }
                    if (!resp.IsSuccessStatusCode) throw new InvalidOperationException($"{pid}: HTTP {(int)resp.StatusCode}: {Short(text)}");
                    try
                    {
                        var answer = JsonNode.Parse(text)!["candidates"]![0]!["content"]!["parts"]!.AsArray()
                            .Where(x => x!["thought"] is null).Select(x => (string?)x!["text"]).Last(x => x is not null)!;
                        var arr = JsonNode.Parse(answer)!["puanlar"]!.AsArray();
                        var ids = arr.Select(x => (string)x!["ilan"]!).ToHashSet();
                        if (listings.All(l => ids.Contains((string)l!["id"]!)) && arr.All(x => (int)x!["puan"]! is >= 0 and <= 3))
                            scores = arr;
                        else Console.WriteLine($"{pid} tekrar {r}: eksik ya da geçersiz cevap, yeniden");
                    }
                    catch (Exception ex) when (ex is JsonException or NullReferenceException or InvalidOperationException or ArgumentOutOfRangeException)
                    {
                        Console.WriteLine($"{pid} tekrar {r}: cevap okunamadı ({ex.GetType().Name}), yeniden");
                    }
                }
                if (scores is null) throw new InvalidOperationException($"{pid} tekrar {r}: 6 denemede geçerli cevap yok");

                var rec = new JsonObject { ["model"] = model, ["profil"] = pid, ["tekrar"] = r, ["puanlar"] = scores.DeepClone() };
                File.AppendAllText(rawPath, rec.ToJsonString(new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) + "\n");
                Console.WriteLine($"{pid} tekrar {r}: tamam ({string.Join(" ", scores.Select(x => $"{x!["ilan"]}={x["puan"]}"))})");
                await Task.Delay(delayMs);
            }
        WriteCsv(outDir, model, repeats, name);
    }

    /// <summary>
    /// Genişletilmiş PİLOT küme: asıl 20 profil ve 20 ilanın yanına modele <paramref name="count"/> yeni uydurma profil ve
    /// ilan yazdırır (aynı biçim, katalogdaki bölümler, bilinen şehirler). Çıktı veri_genis/ klasörüdür; insanların
    /// etiketleyeceği asıl küme (veri/) değişmez. Geçersiz kayıtlar atılır ve sayısı yazılır.
    /// </summary>
    public static async Task GenerateAsync(string toolDir, string model, int count)
    {
        var dir = Path.Combine(toolDir, "veri_genis");
        Directory.CreateDirectory(dir);
        var baseProfiles = JsonNode.Parse(File.ReadAllText(Path.Combine(toolDir, "veri", "profiller.json")))!.AsArray();
        var baseListings = JsonNode.Parse(File.ReadAllText(Path.Combine(toolDir, "veri", "ilanlar.json")))!.AsArray();
        var departments = string.Join(", ", Asisteer.Data.Catalog.Departments.Select(d => d.Name));
        var cities = "İstanbul, Ankara, İzmir, Bursa, Kocaeli, Eskişehir, Konya, Antalya, Gaziantep, Erzurum, Trabzon, Samsun, Adana, Kayseri, Sakarya, Tekirdağ, Manisa, Denizli, Malatya, Diyarbakır";
        using var http = Http();

        async Task<JsonArray> Ask(string kind, string examples, string rules, string prefix, int start)
        {
            var prompt = $$"""
                Bir eşleştirme sistemini sınamak için TAMAMEN UYDURMA Türkçe {{kind}} yaz. Gerçek kişi, kurum adı ya da iletişim bilgisi kullanma.
                Tam olarak {{count}} kayıt yaz. Kimlikler {{prefix}}{{start:00}}'dan başlayıp sırayla artar.
                Biçim aşağıdaki örneklerle birebir aynı olsun (aynı alan adları, aynı enum değerleri). Çıktı: {"kayitlar": [ ... ]}.
                Bölüm adları YALNIZCA şu listeden: {{departments}}.
                Şehirler YALNIZCA şu listeden: {{cities}}.
                {{rules}}
                Örnekler:
                {{examples}}
                """;
            var body = new JsonObject
            {
                ["contents"] = new JsonArray(new JsonObject { ["role"] = "user", ["parts"] = new JsonArray(new JsonObject { ["text"] = prompt }) }),
                ["generationConfig"] = new JsonObject { ["responseMimeType"] = "application/json", ["temperature"] = 1.0 },
            };
            for (var attempt = 1; ; attempt++)
            {
                var resp = await http.PostAsJsonAsync(Api + $"models/{model}:generateContent", body);
                var text = await resp.Content.ReadAsStringAsync();
                if (resp.IsSuccessStatusCode)
                {
                    var answer = JsonNode.Parse(text)!["candidates"]![0]!["content"]!["parts"]!.AsArray()
                        .Where(x => x!["thought"] is null).Select(x => (string?)x!["text"]).Last(x => x is not null)!;
                    return JsonNode.Parse(answer)!["kayitlar"]!.AsArray();
                }
                if (attempt >= 5) throw new InvalidOperationException($"HTTP {(int)resp.StatusCode}: {Short(text)}");
                Console.WriteLine($"{kind}: HTTP {(int)resp.StatusCode}, bekleniyor");
                await Task.Delay(TimeSpan.FromSeconds(30 * attempt));
            }
        }

        string Ex(JsonArray a, params int[] idx) => string.Join("\n", idx.Select(i => a[i]!.ToJsonString()));
        var titles = string.Join("; ", baseListings.Select(l => (string)l!["title"]!));

        var profiles = await Ask("öğrenci profilleri",
            Ex(baseProfiles, 0, 7, 14),
            """
            Çeşitlilik: farklı bölümler (mühendislik, sağlık, sosyal bilimler, hukuk, eğitim, temel bilimler), düzeyler (ön lisans, lisans, yüksek lisans, doktora; öğrenci ve mezun), şehirler ve haftalık saatler (4-30).
            Profillerin bir kısmı becerilerini yalnızca proje ya da deneyim metninde anlatsın, beceri listesine yazmasın; bir kısmı yakın ama farklı araçlar bilsin (ör. TensorFlow bilip PyTorch bilmemek); bir kısmının hedefi alanının dışında olsun.
            stage: Associate, Undergraduate, Masters, PhD. status: Student, Graduate. acceptedModes: Remote, Hybrid, OnSite. education.level: Associate, Bachelor, Master, PhD, Other. experience.kind: Academic, Industry, Other. language level: A1-C2 ya da Anadil.
            """, "P", 21);
        var listings = await Ask("araştırma projesi ilanları",
            Ex(baseListings, 0, 6, 13),
            $"""
            Çeşitlilik: farklı alanlar ve bölümler, uzaktan / hibrit / yerinde, 2-6 gereksinim (Required ya da Preferred), 4-20 saat, 8-40 hafta. Açıklama 3-5 cümle, öğrencinin yapacağı işleri somut anlatsın.
            Bazı ilanlar birden çok bölüme açık olsun, bazıları tek bölüme; bazılarında departments boş liste (tüm bölümler) olsun.
            candidateLevels anahtarları: Associate:Student, Associate:Graduate, Undergraduate:Student, Undergraduate:Graduate, Masters:Student, Masters:Graduate, PhD:Student, PhD:Graduate. workMode: Remote, Hybrid, OnSite. Uzaktan ilanda locations boş liste olabilir.
            Bu başlıkları tekrar etme: {titles}
            """, "I", 21);

        var knownDept = Asisteer.Data.Catalog.Departments.Select(d => d.Name).ToHashSet();
        bool ProfileOk(JsonNode p) => knownDept.Contains((string?)p["department"] ?? "") && Asisteer.Services.CityDistance.IsKnown((string?)p["city"]);
        bool ListingOk(JsonNode l) =>
            l["departments"]!.AsArray().All(d => knownDept.Contains((string?)d ?? ""))
            && l["locations"]!.AsArray().All(x => Asisteer.Services.CityDistance.IsKnown((string?)x!["city"]))
            && l["requirements"]!.AsArray().Count > 0;
        var goodP = profiles.Where(p => { try { return ProfileOk(p!); } catch { return false; } }).ToList();
        var goodL = listings.Where(l => { try { return ListingOk(l!); } catch { return false; } }).ToList();
        Console.WriteLine($"Profil {goodP.Count}/{profiles.Count}, ilan {goodL.Count}/{listings.Count} geçerli.");

        var outP = new JsonArray(baseProfiles.Select(x => x!.DeepClone()).Concat(goodP.Select(x => x!.DeepClone())).ToArray());
        var outL = new JsonArray(baseListings.Select(x => x!.DeepClone()).Concat(goodL.Select(x => x!.DeepClone())).ToArray());
        var opts = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        File.WriteAllText(Path.Combine(dir, "profiller.json"), outP.ToJsonString(opts), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(dir, "ilanlar.json"), outL.ToJsonString(opts), new UTF8Encoding(false));
        Console.WriteLine($"Yazıldı: veri_genis/ ({outP.Count} profil, {outL.Count} ilan)");
    }

    /// <summary>sonuc/yz_etiketler.csv: profil,ilan,y1..yN (Labels.Load bunları etiketleyici sütunu olarak okur).</summary>
    /// <summary>
    /// Bir dil modeline elle (ör. Claude alt ajanı) verilecek etiketleme girdileri: yonerge.txt ve her profil için bir metin.
    /// Gemini'ye giden metnin aynısıdır; motorun puanı ya da kopyaların ne değiştirdiği yazılmaz.
    /// <paramref name="pairsFile"/> verilirse (profil,ilan,...) yalnızca o çiftler; yoksa her profil bütün ilanlarla.
    /// </summary>
    public static void ExportPrompts(string dataDir, string outDir, string name, string? pairsFile, IReadOnlyCollection<string>? onlyProfiles)
    {
        var profiles = JsonNode.Parse(File.ReadAllText(Path.Combine(dataDir, "profiller.json")))!.AsArray();
        var listings = JsonNode.Parse(File.ReadAllText(Path.Combine(dataDir, "ilanlar.json")))!.AsArray().ToDictionary(l => (string)l!["id"]!, l => l!);
        Dictionary<string, List<string>>? pairs = null;
        if (pairsFile is not null)
            pairs = File.ReadAllLines(pairsFile).Skip(1).Where(l => l.Length > 0).Select(l => l.Split(','))
                .GroupBy(c => c[0]).ToDictionary(g => g.Key, g => g.Select(c => c[1]).ToList());
        var dir = Path.Combine(outDir, name + "_girdi");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "yonerge.txt"), Guide, new UTF8Encoding(false));
        var n = 0;
        foreach (var p in profiles)
        {
            var pid = (string)p!["id"]!;
            if (onlyProfiles is not null && !onlyProfiles.Contains(pid)) continue;
            var ids = pairs is null ? listings.Keys.ToList() : pairs.GetValueOrDefault(pid) ?? [];
            if (ids.Count == 0) continue;
            var rng = new Random(1000 + int.Parse(pid[1..]));
            var order = ids.OrderBy(_ => rng.Next()).Select(id => listings[id]).ToList();
            var user = new StringBuilder("ÖĞRENCİ PROFİLİ\n").Append(ProfileText(p)).Append("\n\nİLANLAR\n");
            foreach (var l in order) user.Append("\n[").Append((string)l["id"]!).Append("]\n").Append(ListingText(l)).Append('\n');
            File.WriteAllText(Path.Combine(dir, pid + ".txt"), user.ToString(), new UTF8Encoding(false));
            n += order.Count;
        }
        Console.WriteLine($"Yazıldı: {dir} ({n} çift)");
    }

    public static void WriteCsv(string outDir, string model, int repeats, string name = "yz")
    {
        var map = new Dictionary<(string P, string L), int?[]>();
        foreach (var line in File.ReadAllLines(Path.Combine(outDir, $"{name}_ham.jsonl")).Where(l => l.Length > 0))
        {
            var o = JsonNode.Parse(line)!;
            if ((string)o["model"]! != model) continue;
            var r = (int)o["tekrar"]!;
            if (r > repeats) continue;
            foreach (var s in o["puanlar"]!.AsArray())
            {
                var key = ((string)o["profil"]!, (string)s!["ilan"]!);
                if (!map.TryGetValue(key, out var arr)) map[key] = arr = new int?[repeats];
                arr[r - 1] = (int)s["puan"]!;
            }
        }
        var sb = new StringBuilder("profil,ilan," + string.Join(",", Enumerable.Range(1, repeats).Select(i => $"e{i}")) + "\n");
        foreach (var ((p, l), v) in map.OrderBy(x => x.Key.P).ThenBy(x => x.Key.L))
            sb.Append($"{p},{l},{string.Join(",", v.Select(x => x?.ToString(CultureInfo.InvariantCulture) ?? ""))}\n");
        File.WriteAllText(Path.Combine(outDir, $"{name}_etiketler.csv"), sb.ToString(), new UTF8Encoding(false));
        Console.WriteLine($"Yazıldı: sonuc/{name}_etiketler.csv ({map.Count} çift)");
    }

    private static string Short(string s) => s.Length <= 300 ? s : s[..300] + "…";

    // ---- Metinler: etiketleme_excel.py ile aynı biçim (insanların gördüğü metin)

    private static readonly Dictionary<string, string> Stage = new() { ["Associate"] = "Ön lisans", ["Undergraduate"] = "Lisans", ["Masters"] = "Yüksek lisans", ["PhD"] = "Doktora" };
    private static readonly Dictionary<string, string> Status = new() { ["Student"] = "öğrencisi", ["Graduate"] = "mezunu" };
    private static readonly Dictionary<string, string> Mode = new() { ["Remote"] = "Uzaktan", ["Hybrid"] = "Hibrit", ["OnSite"] = "Yerinde" };
    private static readonly Dictionary<string, string> Imp = new() { ["Required"] = "Gerekli", ["Preferred"] = "Tercih edilen" };
    private static readonly Dictionary<string, string> Edu = new() { ["Associate"] = "Ön lisans", ["Bachelor"] = "Lisans", ["Master"] = "Yüksek lisans", ["PhD"] = "Doktora", ["Other"] = "Diğer" };

    private static string S(JsonNode? n) => n?.ToString() ?? "";

    private static string Period(JsonNode e)
    {
        var a = e["startMonth"] is { } sm && S(sm) is not ("" or "0") ? $"{S(sm)}/{S(e["startYear"])}" : S(e["startYear"]);
        string b;
        if (e["current"]?.GetValue<bool>() == true) b = "halen";
        else if (e["endYear"] is { } ey && S(ey) is not ("" or "0")) b = e["endMonth"] is { } em && S(em) is not ("" or "0") ? $"{S(em)}/{S(ey)}" : S(ey);
        else b = "";
        return $"{a} – {b}";
    }

    private static string ProfileText(JsonNode p)
    {
        var lines = new List<string>
        {
            $"{S(p["fullName"])} — {Stage[S(p["stage"])]} {Status[S(p["status"])]}, {S(p["department"])} ({S(p["university"])})",
            $"Şehir: {S(p["city"])}{(p["canRelocate"]?.GetValue<bool>() == true ? " (taşınmaya açık)" : "")} · Haftada {S(p["hoursPerWeek"])} saat · Çalışma şekli: {string.Join(", ", p["acceptedModes"]!.AsArray().Select(m => Mode[S(m)]))}",
            $"Beceriler: {string.Join(", ", p["skills"]!.AsArray().Select(S))}",
            $"Diller: {string.Join(", ", p["languages"]!.AsArray().Select(l => $"{S(l!["name"])} {S(l["level"])}"))}",
            $"Hedef: {S(p["goal"])}",
        };
        if (!string.IsNullOrWhiteSpace(S(p["bio"]))) lines.Add($"Tanıtım: {S(p["bio"])}");
        foreach (var e in p["education"]!.AsArray())
        {
            var t = $"Eğitim: {Edu[S(e!["level"])]}, {S(e["field"])}, {S(e["institution"])} ({S(e["startYear"])} – {(e["ongoing"]?.GetValue<bool>() == true ? "devam" : S(e["endYear"]))})";
            if (!string.IsNullOrWhiteSpace(S(e["thesis"]))) t += $"; tez: {S(e["thesis"])}";
            lines.Add(t);
        }
        foreach (var e in p["experience"]!.AsArray()) lines.Add($"Deneyim: {S(e!["title"])}, {S(e["organization"])} ({Period(e)}): {S(e["summary"])}");
        foreach (var pr in p["projects"]!.AsArray()) lines.Add($"Proje: {S(pr!["title"])} ({S(pr["year"])}): {S(pr["summary"])}");
        foreach (var c in p["certifications"]!.AsArray()) lines.Add($"Sertifika: {S(c!["name"])}, {S(c["issuer"])} ({S(c["year"])})");
        return string.Join("\n", lines);
    }

    private static string ListingText(JsonNode l)
    {
        var locs = string.Join(", ", l["locations"]!.AsArray().Select(x => S(x!["city"]) + (string.IsNullOrWhiteSpace(S(x["district"])) ? "" : $" ({S(x["district"])})")));
        var levels = l["candidateLevels"]!.AsArray().Select(k => { var parts = S(k).Split(':'); return $"{Stage[parts[0]]} {Status[parts[1]]}"; });
        var depts = l["departments"]!.AsArray().Select(S).ToList();
        return string.Join("\n",
            S(l["title"]),
            $"Çalışma şekli: {Mode[S(l["workMode"])]}{(locs.Length > 0 ? " · Konum: " + locs : "")} · Haftada {S(l["hoursPerWeek"])} saat · {S(l["durationWeeks"])} hafta",
            $"Aday düzeyi: {string.Join(", ", levels)}",
            $"Bölümler: {(depts.Count > 0 ? string.Join(", ", depts) : "Tüm bölümler")}",
            "Gereksinimler: " + string.Join("; ", l["requirements"]!.AsArray().Select(r => $"{S(r!["skill"])} ({Imp[S(r["importance"])]})")),
            $"Açıklama: {S(l["description"])}");
    }
}
