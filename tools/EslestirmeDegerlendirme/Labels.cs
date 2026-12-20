using System.Globalization;

namespace EslestirmeDegerlendirme;

/// <summary>Etiket CSV'si: profil,ilan,e1,e2,e3[,yz]. Boş hücre eksik etikettir. Doğru cevap insanların ortalaması.</summary>
public sealed class Labels
{
    public sealed record Row(string Profile, string Listing, double?[] Humans, double? Judge)
    {
        public double? Mean => Humans.Any(h => h.HasValue) ? Humans.Where(h => h.HasValue).Average(h => h!.Value) : null;
    }

    private readonly Dictionary<(string, string), Row> rows = [];

    public IReadOnlyCollection<Row> All => rows.Values;
    public int Count => rows.Count;
    public int Raters { get; private set; }
    public bool HasJudge { get; private set; }

    public double? Mean((string P, string L) key) => rows.TryGetValue(key, out var r) ? r.Mean : null;
    public double? JudgeOf((string P, string L) key) => rows.TryGetValue(key, out var r) ? r.Judge : null;

    public static Labels Load(string path)
    {
        var result = new Labels();
        var lines = File.ReadAllLines(path);
        var header = lines[0].Split(',');
        var humanCols = header.Select((h, i) => (h, i)).Where(x => x.h.StartsWith('e')).Select(x => x.i).ToArray();
        var judgeCol = Array.IndexOf(header, "yz");
        result.Raters = humanCols.Length;
        result.HasJudge = judgeCol >= 0;
        foreach (var line in lines.Skip(1).Where(l => l.Trim().Length > 0))
        {
            var c = line.Split(',');
            double? Num(int i) => i >= 0 && i < c.Length && double.TryParse(c[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;
            result.rows[(c[0], c[1])] = new Row(c[0], c[1], humanCols.Select(Num).ToArray(), Num(judgeCol));
        }
        return result;
    }
}
