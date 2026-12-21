using System.Text.Json;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using Microsoft.ML.Tokenizers;

namespace Asisteer.Services;

/// <summary>
/// Yerel SBERT: ONNX biçimindeki cümle gömme modelini sunucuda çalıştırır; metin dışarı gitmez.
/// Model klasöründe: model.onnx, sözlük (vocab.txt ya da sentencepiece.bpe.model) ve asisteer_model.json:
/// <code>{ "id": "…", "tokenizer": "wordpiece" | "sentencepiece", "lowercase": false, "maxTokens": 256,
///   "queryPrefix": "", "passagePrefix": "", "spmOffset": 1 }</code>
/// Havuzlama: dikkat maskesiyle ortalama (mean pooling), ardından L2 normalleştirme [14, 15].
/// Model çıktısında hazır "sentence_embedding" varsa o kullanılır.
/// </summary>
public sealed class OnnxEmbeddingProvider : IEmbeddingProvider, IDisposable
{
    public sealed record ModelConfig
    {
        public string Id { get; init; } = "";
        public string Tokenizer { get; init; } = "wordpiece";
        public bool Lowercase { get; init; }
        public int MaxTokens { get; init; } = 256;
        public string QueryPrefix { get; init; } = "";
        public string PassagePrefix { get; init; } = "";
        /// <summary>XLM-R ailesinde sentencepiece kimliklerine eklenen kayma (fairseq düzeni).</summary>
        public int SpmOffset { get; init; } = 1;
        public string ModelFile { get; init; } = "model.onnx";
        /// <summary>Modele özgü eşikler (isteğe bağlı); bkz. <see cref="ModelThresholds"/>.</summary>
        public double? SemanticLow { get; init; }
        public double? SemanticHigh { get; init; }
        public double? TopicLow { get; init; }
        public double? TopicHigh { get; init; }
        public double? ProfileLow { get; init; }
        public double? ProfileHigh { get; init; }
    }

    private readonly InferenceSession session;
    private readonly ModelConfig config;
    private readonly Func<string, int, IReadOnlyList<int>> encode;
    private readonly bool hasTokenTypes;
    private readonly string? sentenceOutput;
    private readonly object gate = new();

    public string ModelId => config.Id;

    public ModelThresholds? Thresholds => new(config.SemanticLow, config.SemanticHigh, config.TopicLow, config.TopicHigh, config.ProfileLow, config.ProfileHigh);

    private OnnxEmbeddingProvider(InferenceSession session, ModelConfig config, Func<string, int, IReadOnlyList<int>> encode)
    {
        this.session = session;
        this.config = config;
        this.encode = encode;
        hasTokenTypes = session.InputMetadata.ContainsKey("token_type_ids");
        sentenceOutput = session.OutputMetadata.Keys.FirstOrDefault(k => k == "sentence_embedding");
    }

    public static OnnxEmbeddingProvider Load(string dir, int threads = 0)
    {
        var cfgPath = Path.Combine(dir, "asisteer_model.json");
        var config = File.Exists(cfgPath)
            ? JsonSerializer.Deserialize<ModelConfig>(File.ReadAllText(cfgPath), new JsonSerializerOptions(JsonSerializerDefaults.Web))!
            : new ModelConfig { Id = Path.GetFileName(dir.TrimEnd('/', '\\')) };

        var options = new Microsoft.ML.OnnxRuntime.SessionOptions
        {
            GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL,
            // 0: çekirdeklerin yarısı (en fazla 8). Büyük model tek iş parçacığında metin başına 2-3 sn sürüyordu.
            IntraOpNumThreads = threads > 0 ? threads : Math.Clamp(Environment.ProcessorCount / 2, 1, 8),
            InterOpNumThreads = 1,
            EnableMemoryPattern = false,
        };
        var session = new InferenceSession(Path.Combine(dir, config.ModelFile), options);

        Func<string, int, IReadOnlyList<int>> encode;
        if (config.Tokenizer == "sentencepiece")
        {
            using var stream = File.OpenRead(Path.Combine(dir, "sentencepiece.bpe.model"));
            var spm = SentencePieceTokenizer.Create(stream, false, false, null);
            var offset = config.SpmOffset;
            encode = (text, max) =>
            {
                var ids = spm.EncodeToIds(text, max - 2, out _, out _, true, true);
                var result = new List<int>(ids.Count + 2) { 0 };              // <s>
                foreach (var id in ids) result.Add(id == 0 ? 3 : id + offset); // spm <unk> → 3
                result.Add(2);                                                  // </s>
                return result;
            };
        }
        else
        {
            var bert = BertTokenizer.Create(Path.Combine(dir, "vocab.txt"), new BertOptions
            {
                LowerCaseBeforeTokenization = config.Lowercase,
                RemoveNonSpacingMarks = config.Lowercase,
            });
            encode = (text, max) => bert.EncodeToIds(text, max, true, out _, out _, true, true);
        }
        return new OnnxEmbeddingProvider(session, config, encode);
    }

    public IReadOnlyList<float[]> Embed(IReadOnlyList<string> texts, EmbedRole role)
    {
        var prefix = role == EmbedRole.Query ? config.QueryPrefix : config.PassagePrefix;
        var result = new float[texts.Count][];
        const int batch = 16;
        // Paket en uzun metne kadar doldurulur; kısa beceri adı uzun ilan metniyle aynı pakete düşmesin diye metinler
        // uzunluğa göre sıralanıp paketlenir (maske dolguyu zaten dışarıda bıraktığı için vektörler değişmez).
        var encoded = texts.Select(t => encode(prefix + (t ?? ""), config.MaxTokens)).ToList();
        var order = Enumerable.Range(0, texts.Count).OrderBy(i => encoded[i].Count).ToList();
        for (var start = 0; start < order.Count; start += batch)
        {
            var idx = order.Skip(start).Take(batch).ToList();
            var vectors = Run(idx.Select(i => encoded[i]).ToList());
            for (var k = 0; k < idx.Count; k++) result[idx[k]] = vectors[k];
        }
        return result;
    }

    private List<float[]> Run(List<IReadOnlyList<int>> encoded)
    {
        var n = encoded.Count;
        var len = encoded.Max(e => e.Count);
        var ids = new DenseTensor<long>([n, len]);
        var mask = new DenseTensor<long>([n, len]);
        var types = new DenseTensor<long>([n, len]);
        var padId = config.Tokenizer == "sentencepiece" ? 1 : 0;
        for (var i = 0; i < n; i++)
            for (var j = 0; j < len; j++)
            {
                var has = j < encoded[i].Count;
                ids[i, j] = has ? encoded[i][j] : padId;
                mask[i, j] = has ? 1 : 0;
            }
        var inputs = new List<NamedOnnxValue>
        {
            NamedOnnxValue.CreateFromTensor("input_ids", ids),
            NamedOnnxValue.CreateFromTensor("attention_mask", mask),
        };
        if (hasTokenTypes) inputs.Add(NamedOnnxValue.CreateFromTensor("token_type_ids", types));

        List<float[]> output;
        lock (gate)
        {
            using var results = session.Run(inputs);
            if (sentenceOutput is not null)
            {
                var t = results.First(r => r.Name == sentenceOutput).AsTensor<float>();
                var dim = t.Dimensions[1];
                output = Enumerable.Range(0, n).Select(i => Enumerable.Range(0, dim).Select(d => t[i, d]).ToArray()).ToList();
            }
            else
            {
                var hidden = results.First().AsTensor<float>(); // [n, len, dim]
                var dim = hidden.Dimensions[2];
                output = new List<float[]>(n);
                for (var i = 0; i < n; i++)
                {
                    var v = new float[dim];
                    var count = 0;
                    for (var j = 0; j < len; j++)
                    {
                        if (mask[i, j] == 0) continue;
                        count++;
                        for (var d = 0; d < dim; d++) v[d] += hidden[i, j, d];
                    }
                    if (count > 0) for (var d = 0; d < dim; d++) v[d] /= count;
                    output.Add(v);
                }
            }
        }
        foreach (var v in output) EmbeddingMath.Normalize(v);
        return output;
    }

    public void Dispose() => session.Dispose();
}
