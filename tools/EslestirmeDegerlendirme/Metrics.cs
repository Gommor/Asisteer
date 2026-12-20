namespace EslestirmeDegerlendirme;

/// <summary>Sıralama ve uyum ölçütleri. Kaynaklar: NDCG Järvelin ve Kekäläinen [50]; Krippendorff alfa (aralık ölçeği).</summary>
public static class Metrics
{
    /// <summary>
    /// NDCG@k. <paramref name="ranked"/>: motorun sırasıyla gerçek etiketler (ondalıklı, 0–3). Kazanç doğrusal: rel / log2(i+1).
    /// İdeal sıra etiketlerin büyükten küçüğe dizilişidir. Etiketlerin hepsi 0 ise tanımsızdır (null).
    /// </summary>
    public static double? Ndcg(IReadOnlyList<double> ranked, int k)
    {
        double Dcg(IEnumerable<double> rels) => rels.Take(k).Select((r, i) => r / Math.Log2(i + 2)).Sum();
        var ideal = Dcg(ranked.OrderByDescending(x => x));
        return ideal <= 0 ? null : Dcg(ranked) / ideal;
    }

    /// <summary>Spearman sıra korelasyonu (eşit değerlere ortalama sıra). Varyans yoksa null.</summary>
    public static double? Spearman(IReadOnlyList<double> x, IReadOnlyList<double> y)
    {
        var rx = Ranks(x);
        var ry = Ranks(y);
        return Pearson(rx, ry);
    }

    public static double? Pearson(IReadOnlyList<double> x, IReadOnlyList<double> y)
    {
        var n = x.Count;
        if (n < 2) return null;
        var mx = x.Average();
        var my = y.Average();
        double sxy = 0, sxx = 0, syy = 0;
        for (var i = 0; i < n; i++)
        {
            sxy += (x[i] - mx) * (y[i] - my);
            sxx += (x[i] - mx) * (x[i] - mx);
            syy += (y[i] - my) * (y[i] - my);
        }
        return sxx == 0 || syy == 0 ? null : sxy / Math.Sqrt(sxx * syy);
    }

    private static double[] Ranks(IReadOnlyList<double> v)
    {
        var idx = Enumerable.Range(0, v.Count).OrderBy(i => v[i]).ToArray();
        var ranks = new double[v.Count];
        var i0 = 0;
        while (i0 < idx.Length)
        {
            var i1 = i0;
            while (i1 + 1 < idx.Length && v[idx[i1 + 1]] == v[idx[i0]]) i1++;
            var avg = (i0 + i1) / 2.0 + 1;
            for (var j = i0; j <= i1; j++) ranks[idx[j]] = avg;
            i0 = i1 + 1;
        }
        return ranks;
    }

    /// <summary>
    /// Ortalamanın yüzdelik bootstrap güven aralığı (profiller yeniden örneklenir). Sabit tohum: sonuç tekrarlanabilir.
    /// </summary>
    public static (double Low, double High) BootstrapCi(IReadOnlyList<double> values, int rounds = 5000, double level = 0.95, int seed = 2026)
    {
        if (values.Count == 0) return (double.NaN, double.NaN);
        var rng = new Random(seed);
        var means = new double[rounds];
        for (var r = 0; r < rounds; r++)
        {
            double s = 0;
            for (var i = 0; i < values.Count; i++) s += values[rng.Next(values.Count)];
            means[r] = s / values.Count;
        }
        Array.Sort(means);
        var a = (1 - level) / 2;
        return (means[(int)(a * rounds)], means[Math.Min(rounds - 1, (int)((1 - a) * rounds))]);
    }

    /// <summary>
    /// Krippendorff alfa, aralık ölçeği. <paramref name="units"/>: her birim (çift) için etiketleyicilerin değerleri
    /// (eksik değer null). En az iki değeri olan birimler kullanılır.
    /// </summary>
    public static double? KrippendorffInterval(IReadOnlyList<double?[]> units)
    {
        var usable = units.Select(u => u.Where(x => x.HasValue).Select(x => x!.Value).ToArray()).Where(u => u.Length >= 2).ToList();
        var n = usable.Sum(u => u.Length);
        if (n < 2) return null;
        double dObs = 0;
        foreach (var u in usable)
        {
            double s = 0;
            for (var i = 0; i < u.Length; i++)
                for (var j = 0; j < u.Length; j++)
                    if (i != j) s += (u[i] - u[j]) * (u[i] - u[j]);
            dObs += s / (u.Length - 1);
        }
        dObs /= n;
        var all = usable.SelectMany(u => u).ToArray();
        double dExp = 0;
        for (var i = 0; i < all.Length; i++)
            for (var j = 0; j < all.Length; j++)
                if (i != j) dExp += (all[i] - all[j]) * (all[i] - all[j]);
        dExp /= n * (n - 1.0);
        return dExp == 0 ? null : 1 - dObs / dExp;
    }

    /// <summary>İki etiketleyici arasında karesel ağırlıklı Cohen kappa (0–3 tam sayı).</summary>
    public static double? QuadraticKappa(IReadOnlyList<int> a, IReadOnlyList<int> b, int categories = 4)
    {
        var n = a.Count;
        if (n == 0) return null;
        var obs = new double[categories, categories];
        var ha = new double[categories];
        var hb = new double[categories];
        for (var i = 0; i < n; i++) { obs[a[i], b[i]]++; ha[a[i]]++; hb[b[i]]++; }
        double num = 0, den = 0;
        for (var i = 0; i < categories; i++)
            for (var j = 0; j < categories; j++)
            {
                var wgt = (i - j) * (i - j) / (double)((categories - 1) * (categories - 1));
                num += wgt * obs[i, j];
                den += wgt * ha[i] * hb[j] / n;
            }
        return den == 0 ? null : 1 - num / den;
    }
}
