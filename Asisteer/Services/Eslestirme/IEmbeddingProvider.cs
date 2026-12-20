using System.Collections.Concurrent;

namespace Asisteer.Services;

/// <summary>Metnin gömmedeki rolü. Bazı modeller (E5) sorgu ve belge için farklı önek ister.</summary>
public enum EmbedRole { Query, Passage }

/// <summary>
/// Metni vektöre çeviren model (yerel SBERT). Dönen vektör L2 normalleştirilmiştir; kosinüs = iç çarpım.
/// Eşleştirmede dış servis yoktur; değerlendirme aracı karşılaştırma için başka sağlayıcı takabilir.
/// </summary>
public interface IEmbeddingProvider
{
    /// <summary>Model kimliği; saklanan vektörler bununla anahtarlanır.</summary>
    string ModelId { get; }

    IReadOnlyList<float[]> Embed(IReadOnlyList<string> texts, EmbedRole role);

    /// <summary>Modele özgü benzerlik eşikleri; modeller kosinüsü farklı aralıklarda dağıtır. Yoksa varsayılanlar.</summary>
    ModelThresholds? Thresholds => null;
}

/// <summary>
/// Kosinüsün 0–1 ölçeğine çevrildiği aralıklar (τ_alt, τ_üst). Her model için test kümesindeki
/// ilgisiz ve ilgili çiftlerin kosinüs dağılımından seçilir; boş olan alan varsayılanı korur.
/// </summary>
public sealed record ModelThresholds(double? SemanticLow = null, double? SemanticHigh = null, double? TopicLow = null, double? TopicHigh = null,
    double? ProfileLow = null, double? ProfileHigh = null);

public static class EmbeddingMath
{
    public static double Cosine(float[] a, float[] b)
    {
        double dot = 0;
        for (var i = 0; i < a.Length; i++) dot += a[i] * b[i];
        return dot;
    }

    public static void Normalize(float[] v)
    {
        double sum = 0;
        foreach (var x in v) sum += x * x;
        var n = Math.Sqrt(sum);
        if (n == 0) return;
        for (var i = 0; i < v.Length; i++) v[i] = (float)(v[i] / n);
    }
}

/// <summary>Aynı metni ikinci kez gömmemek için süreç içi önbellek. İş parçacığı güvenli.</summary>
public sealed class CachedEmbedder(IEmbeddingProvider inner, int maxEntries = 50_000)
{
    private readonly ConcurrentDictionary<(string, EmbedRole), float[]> cache = new();

    public string ModelId => inner.ModelId;

    public ModelThresholds? Thresholds => inner.Thresholds;

    public float[] Embed(string text, EmbedRole role) => EmbedMany([text], role)[0];

    public IReadOnlyList<float[]> EmbedMany(IReadOnlyList<string> texts, EmbedRole role)
    {
        var result = new float[texts.Count][];
        var missing = new List<int>();
        for (var i = 0; i < texts.Count; i++)
            if (cache.TryGetValue((texts[i], role), out var v)) result[i] = v;
            else missing.Add(i);
        if (missing.Count > 0)
        {
            var distinct = missing.Select(i => texts[i]).Distinct().ToList();
            var vectors = inner.Embed(distinct, role);
            if (cache.Count + distinct.Count > maxEntries) cache.Clear();
            for (var j = 0; j < distinct.Count; j++) cache[(distinct[j], role)] = vectors[j];
            foreach (var i in missing) result[i] = cache[(texts[i], role)];
        }
        return result;
    }
}
