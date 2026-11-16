using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace Asisteer.Services;

public class GeminiOptions
{
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "gemini-3.5-flash-lite";
    public bool Enabled => !string.IsNullOrWhiteSpace(ApiKey);
}

public enum GeminiFailure
{
    RateLimit,
    BadKey,
    Unavailable,
}

public sealed class GeminiException(GeminiFailure failure) : Exception
{
    public GeminiFailure Failure { get; } = failure;
}

public sealed record CvSuggestion(string FullName, string University, string Department, IReadOnlyList<string> Skills, string Goal);
public sealed record RankedItem(Guid Id, string Reason);
public sealed record StudentBrief(string Level, string University, string Department, string Skills, string Goal);

/// <summary>Google AI Studio Gemini API. Anahtar user-secrets içindedir.</summary>
public class GeminiClient(HttpClient http, IOptions<GeminiOptions> options, ILogger<GeminiClient> log)
{
    public bool Enabled => options.Value.Enabled;

    public async Task<CvSuggestion> ReadCvAsync(byte[]? pdf, string? text, CancellationToken ct = default)
    {
        var instruction = """
            Aşağıdaki özgeçmişten yalnızca belgede yazan bilgileri çıkar.
            JSON dön: {"fullName":"","university":"","department":"","skills":["..."],"goal":"..."}
            fullName: belgedeki kişinin ad soyadı. Yoksa boş.
            university: belgede yazan üniversite adı. Birden fazla okul varsa en güncel eğitim. Yoksa boş.
            department: belgede yazan bölüm adı. Yoksa boş.
            skills: en fazla 15 kısa beceri etiketi. Her etiket 2-40 karakter. Belgede olmayan beceri ekleme.
            goal: Türkçe, 20-800 karakter. Kişinin deneyimini ve hangi konularda çalışabileceğini belgedeki ifadelerle özetle. Belgede olmayan iş, okul veya beceri yazma.
            Belgede olmayan ad, okul veya bölüm yazma.
            """;
        var parts = new JsonArray(new JsonObject { ["text"] = instruction });
        if (pdf is { Length: > 0 })
        {
            parts.Add(new JsonObject
            {
                ["inlineData"] = new JsonObject
                {
                    ["mimeType"] = "application/pdf",
                    ["data"] = Convert.ToBase64String(pdf),
                },
            });
        }
        else
        {
            parts.Add(new JsonObject { ["text"] = "ÖZGEÇMİŞ METNİ:\n" + text });
        }

        var raw = await GenerateAsync(parts, ct);
        return ParseCv(raw);
    }

    public async Task<IReadOnlyList<RankedItem>> RankAsync(string skills, string goal, IReadOnlyList<(Guid Id, string Title, string Description, string Skills)> listings, CancellationToken ct = default)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Öğrencinin becerileri: " + skills);
        sb.AppendLine("Öğrencinin metni: " + Trim(goal, 1500));
        sb.AppendLine("İlanlar:");
        foreach (var l in listings)
        {
            sb.AppendLine("---");
            sb.AppendLine("id: " + l.Id.ToString("D"));
            sb.AppendLine("başlık: " + Trim(l.Title, 200));
            sb.AppendLine("beceriler: " + Trim(l.Skills, 300));
            sb.AppendLine("metin: " + Trim(l.Description, 700));
        }
        var instruction = """
            Verilen ilanlar öğrencinin düzey, bölüm, şehir ve çalışma biçimi elemesinden geçmiştir. Bu elemeyi yeniden yapma.
            İlanları en uygun olandan daha az uygun olana sırala.
            Her ilan için tek Türkçe cümle yaz. Cümle yalnızca öğrencinin becerilerinden, öğrencinin metninden ve ilan metninden kurulsun. Yeni beceri veya deneyim uydurma.
            JSON dön: {"items":[{"id":"...","reason":"..."}]}
            Verilen her id tam bir kez geçsin.
            """ + "\n" + sb;

        var raw = await GenerateAsync(new JsonArray(new JsonObject { ["text"] = instruction }), ct, temperature: 0);
        return ParseRank(raw);
    }

    public async Task<string> SummarizeListingAsync(byte[]? pdf, StudentBrief student, string title, string description, string skills, bool forMentor = false, CancellationToken ct = default)
    {
        var instruction = forMentor
            ? """
            Akademisyene, bu adayın ilanla uyumunu Türkçe yaz.
            JSON dön: {"summary":"..."}
            summary: üç kısa paragraf, toplam 400-1600 karakter.
            İlk paragraf ilanın ne istediğini yalnızca ilan metninden anlatır.
            Sonraki paragraflar adayın profilinde ve özgeçmişinde bu istekle örtüşen noktaları, sonra da metinlerde görünen eksiği söyler.
            İlanda, profilde veya özgeçmişte yazmayan beceri, okul, iş, yayın veya sonuç yazma.
            Adayın adını yazma. "Aday" de.
            Kabul veya red önerme.
            Özgeçmiş yoksa yalnızca profili kullan.
            """
            : """
            Aşağıdaki ilanı, öğrencinin profiline ve varsa ekteki özgeçmişe göre Türkçe özetle.
            JSON dön: {"summary":"..."}
            summary: üç kısa paragraf, toplam 400-1600 karakter.
            İlk paragraf projenin ne üzerine olduğunu ve ne istendiğini yalnızca ilan metninden anlatır.
            Sonraki paragraflar öğrencinin profilindeki ve özgeçmişindeki hangi beceri ve deneyimin bu işle örtüştüğünü söyler.
            İlanda, profilde veya özgeçmişte yazmayan beceri, okul, iş, yayın veya sonuç yazma.
            Öğrencinin adını yazma.
            Özgeçmiş yoksa yalnızca profili kullan.
            """;
        var body = $"""
            ÖĞRENCİ
            düzey: {Trim(student.Level, 80)}
            üniversite: {Trim(student.University, 160)}
            bölüm: {Trim(student.Department, 120)}
            beceriler: {Trim(student.Skills, 500)}
            metin: {Trim(student.Goal, 1500)}

            İLAN
            başlık: {Trim(title, 200)}
            aranan beceriler: {Trim(skills, 400)}
            metin: {Trim(description, 4000)}
            """;
        var parts = new JsonArray(new JsonObject { ["text"] = instruction + "\n" + body });
        if (pdf is { Length: > 0 })
        {
            parts.Add(new JsonObject
            {
                ["inlineData"] = new JsonObject
                {
                    ["mimeType"] = "application/pdf",
                    ["data"] = Convert.ToBase64String(pdf),
                },
            });
        }

        var raw = await GenerateAsync(parts, ct);
        using var doc = JsonDocument.Parse(ExtractJson(raw));
        var summary = doc.RootElement.TryGetProperty("summary", out var el) ? el.GetString()?.Trim() ?? "" : "";
        if (summary.Length < 40) throw new GeminiException(GeminiFailure.Unavailable);
        return summary.Length <= 2000 ? summary : summary[..2000].Trim();
    }

    private async Task<string> GenerateAsync(JsonArray parts, CancellationToken ct, double temperature = 0.2)
    {
        var opt = options.Value;
        if (!opt.Enabled) throw new GeminiException(GeminiFailure.BadKey);
        var model = string.IsNullOrWhiteSpace(opt.Model) ? "gemini-3.5-flash-lite" : opt.Model.Trim();
        var url = "https://generativelanguage.googleapis.com/v1beta/models/" + Uri.EscapeDataString(model) + ":generateContent";
        var body = new JsonObject
        {
            ["contents"] = new JsonArray(new JsonObject { ["parts"] = parts }),
            ["generationConfig"] = new JsonObject
            {
                ["temperature"] = temperature,
                ["maxOutputTokens"] = 2048,
                ["responseMimeType"] = "application/json",
            },
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        req.Headers.TryAddWithoutValidation("x-goog-api-key", opt.ApiKey.Trim());
        req.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");

        HttpResponseMessage res;
        try
        {
            res = await http.SendAsync(req, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            log.LogWarning("Gemini çağrısı ulaşmadı.");
            throw new GeminiException(GeminiFailure.Unavailable);
        }

        using (res)
        {
            if (res.StatusCode == HttpStatusCode.TooManyRequests)
            {
                log.LogWarning("Gemini kotası doldu.");
                throw new GeminiException(GeminiFailure.RateLimit);
            }
            if (res.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                log.LogWarning("Gemini anahtarı reddedildi.");
                throw new GeminiException(GeminiFailure.BadKey);
            }
            if (!res.IsSuccessStatusCode)
            {
                log.LogWarning("Gemini çağrısı başarısız: {Status}", (int)res.StatusCode);
                throw new GeminiException(GeminiFailure.Unavailable);
            }

            await using var stream = await res.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var text = ReadCandidateText(doc.RootElement);
            if (string.IsNullOrWhiteSpace(text)) throw new GeminiException(GeminiFailure.Unavailable);
            return text;
        }
    }

    private static string? ReadCandidateText(JsonElement root)
    {
        if (!root.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0) return null;
        if (!candidates[0].TryGetProperty("content", out var content)) return null;
        if (!content.TryGetProperty("parts", out var parts)) return null;
        var sb = new StringBuilder();
        foreach (var part in parts.EnumerateArray())
            if (part.TryGetProperty("text", out var text))
                sb.Append(text.GetString());
        return sb.ToString();
    }

    private static CvSuggestion ParseCv(string raw)
    {
        using var doc = JsonDocument.Parse(ExtractJson(raw));
        var root = doc.RootElement;
        var skills = new List<string>();
        if (root.TryGetProperty("skills", out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in arr.EnumerateArray())
            {
                var s = item.GetString()?.Trim();
                if (!string.IsNullOrWhiteSpace(s)) skills.Add(s);
            }
        }
        var goal = root.TryGetProperty("goal", out var g) ? g.GetString()?.Trim() ?? "" : "";
        if (goal.Length > 2000) goal = goal[..2000];
        return new CvSuggestion(Field(root, "fullName", 100), Field(root, "university", 160), Field(root, "department", 120), skills, goal);
    }

    private static IReadOnlyList<RankedItem> ParseRank(string raw)
    {
        using var doc = JsonDocument.Parse(ExtractJson(raw));
        var root = doc.RootElement;
        if (!root.TryGetProperty("items", out var arr) || arr.ValueKind != JsonValueKind.Array)
            return [];
        var list = new List<RankedItem>();
        foreach (var item in arr.EnumerateArray())
        {
            var idText = item.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;
            var reason = item.TryGetProperty("reason", out var reasonEl) ? reasonEl.GetString()?.Trim() ?? "" : "";
            if (!Guid.TryParse(idText, out var id)) continue;
            if (reason.Length > 300) reason = reason[..300].Trim();
            list.Add(new RankedItem(id, reason));
        }
        return list;
    }

    private static string Field(JsonElement root, string name, int max)
    {
        var value = root.TryGetProperty(name, out var el) ? el.GetString()?.Trim() ?? "" : "";
        return value.Length <= max ? value : value[..max].Trim();
    }

    private static string ExtractJson(string raw)
    {
        var start = raw.IndexOf('{');
        var end = raw.LastIndexOf('}');
        if (start < 0 || end <= start) throw new GeminiException(GeminiFailure.Unavailable);
        return raw[start..(end + 1)];
    }

    private static string Trim(string? value, int max)
    {
        var t = (value ?? "").Trim();
        return t.Length <= max ? t : t[..max];
    }
}
