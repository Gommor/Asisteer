using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Asisteer.Services;
using Microsoft.Extensions.Configuration;

namespace EslestirmeDegerlendirme;

/// <summary>
/// Google'ın bulut gömme modeli (ör. gemini-embedding-2), YALNIZCA değerlendirmede karşılaştırma için.
/// Site turkish-e5 ile kalır (kullanıcı kararı 17.12): profil metinleri her eşleşmede dışarı gönderilmez.
/// Her vektör diske önbelleklenir (sonuc/google_gomme_onbellek.jsonl); ayar komutu aynı metni yüzlerce kez
/// istese de Google'a her metin için yalnızca bir kez gidilir. Anahtar user-secrets'tan okunur, yazdırılmaz.
/// Eşikler modele özgüdür: önce "kalibre" ile bulunur, sonra --g-esik ile verilir.
/// </summary>
public sealed class GoogleGomme : IEmbeddingProvider
{
    private const string SecretsId = "64cf72e3-c214-4389-a1ad-31fa13f73da6";
    private readonly string model;
    private readonly string cachePath;
    private readonly Dictionary<string, float[]> cache = new();
    private readonly HttpClient http;
    private bool useTaskType = true;
    public int Calls { get; private set; }

    public GoogleGomme(string model, string outDir, ModelThresholds? thresholds)
    {
        this.model = model;
        Thresholds = thresholds;
        cachePath = Path.Combine(outDir, "google_gomme_onbellek.jsonl");
        if (File.Exists(cachePath))
            foreach (var line in File.ReadLines(cachePath).Where(l => l.Length > 0))
            {
                var o = JsonNode.Parse(line)!;
                cache[(string)o["k"]!] = o["v"]!.AsArray().Select(x => (float)x!).ToArray();
            }
        var config = new ConfigurationBuilder().AddUserSecrets(SecretsId).AddEnvironmentVariables().Build();
        var key = (config["Gemini:ApiKey"] ?? "").Trim();
        if (key.Length == 0) throw new InvalidOperationException("Gemini:ApiKey user-secrets kaydında yok.");
        http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        http.DefaultRequestHeaders.Add("x-goog-api-key", key);
    }

    public string ModelId => "google/" + model;

    public ModelThresholds? Thresholds { get; }

    private string KeyOf(string text, EmbedRole role)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{model}|{role}|{text}")));

    public IReadOnlyList<float[]> Embed(IReadOnlyList<string> texts, EmbedRole role)
    {
        var result = new float[texts.Count][];
        for (var i = 0; i < texts.Count; i++)
        {
            var k = KeyOf(texts[i], role);
            if (!cache.TryGetValue(k, out var v))
            {
                v = Fetch(texts[i], role);
                cache[k] = v;
                File.AppendAllText(cachePath, new JsonObject { ["k"] = k, ["v"] = new JsonArray(v.Select(x => (JsonNode)x).ToArray()) }.ToJsonString() + "\n");
            }
            result[i] = v;
        }
        return result;
    }

    private float[] Fetch(string text, EmbedRole role)
    {
        for (var attempt = 0; ; attempt++)
        {
            var body = new JsonObject { ["content"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = text }) } };
            if (useTaskType) body["taskType"] = role == EmbedRole.Query ? "RETRIEVAL_QUERY" : "RETRIEVAL_DOCUMENT";
            using var resp = http.PostAsync($"https://generativelanguage.googleapis.com/v1beta/models/{model}:embedContent",
                new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json")).GetAwaiter().GetResult();
            var json = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            Calls++;
            if (resp.IsSuccessStatusCode)
            {
                var v = JsonNode.Parse(json)!["embedding"]!["values"]!.AsArray().Select(x => (float)x!).ToArray();
                EmbeddingMath.Normalize(v);
                return v;
            }
            if ((int)resp.StatusCode == 400 && useTaskType && json.Contains("task", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Model taskType kabul etmiyor; onsuz sürüyor.");
                useTaskType = false;
                continue;
            }
            if (((int)resp.StatusCode == 429 || (int)resp.StatusCode >= 500) && attempt < 6)
            {
                Thread.Sleep(2000 * (attempt + 1));
                continue;
            }
            throw new InvalidOperationException($"Google gömme çağrısı başarısız: HTTP {(int)resp.StatusCode}");
        }
    }
}
