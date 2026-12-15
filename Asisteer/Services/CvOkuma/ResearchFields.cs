using Asisteer.Data;

namespace Asisteer.Services;

/// <summary>
/// Özgeçmişte "araştırma alanları" başlığı yoksa tanıtım metninden bilinen araştırma alanlarını bulur.
/// İngilizce ve Türkçe yazımlar aynı Türkçe etikete gider ("medical imaging" → "tıbbi görüntüleme"); metindeki sırayla döner.
/// </summary>
public static class ResearchFields
{
    private static readonly (string[] Phrases, string Label)[] Vocabulary =
    [
        (["artificial intelligence", "yapay zeka", "yapay zekâ"], "yapay zeka"),
        (["machine learning", "makine ogrenmesi", "makine öğrenmesi", "makine ogrenimi"], "makine öğrenmesi"),
        (["deep learning", "deep-learning", "derin ogrenme", "derin öğrenme"], "derin öğrenme"),
        (["medical imaging", "medical image", "tibbi goruntuleme", "tıbbi görüntüleme", "tibbi goruntu"], "tıbbi görüntüleme"),
        (["clinical decision support", "klinik karar destek"], "klinik karar destek sistemleri"),
        (["computer-aided diagnosis", "computer aided diagnosis", "bilgisayar destekli tani", "bilgisayar destekli tanı"], "bilgisayar destekli tanı"),
        (["computer vision", "bilgisayarla goru", "bilgisayarla görü", "bilgisayarli goru"], "bilgisayarla görü"),
        (["image processing", "image analysis", "goruntu isleme", "görüntü işleme"], "görüntü işleme"),
        (["natural language processing", "dogal dil isleme", "doğal dil işleme"], "doğal dil işleme"),
        (["optimization", "optimisation", "optimizasyon"], "optimizasyon"),
        (["metaheuristic", "meta-heuristic", "metasezgisel"], "metasezgisel algoritmalar"),
        (["bioinformatics", "biyoinformatik"], "biyoinformatik"),
        (["data science", "veri bilimi"], "veri bilimi"),
        (["data mining", "veri madenciligi", "veri madenciliği"], "veri madenciliği"),
        (["big data", "buyuk veri", "büyük veri"], "büyük veri"),
        (["health informatics", "healthcare ai", "ai in healthcare", "ai-in-healthcare", "saglik bilisimi", "sağlık bilişimi"], "sağlıkta yapay zeka"),
        (["signal processing", "sinyal isleme", "sinyal işleme"], "sinyal işleme"),
        (["robotics", "robotik"], "robotik"),
        (["control systems", "control theory", "kontrol sistemleri"], "kontrol sistemleri"),
        (["internet of things", "nesnelerin interneti"], "nesnelerin interneti"),
        (["cyber security", "cybersecurity", "siber guvenlik", "siber güvenlik"], "siber güvenlik"),
        (["virtual reality", "augmented reality", "sanal gerceklik", "artirilmis gerceklik"], "sanal ve artırılmış gerçeklik"),
        (["software engineering", "yazilim muhendisligi", "yazılım mühendisliği"], "yazılım mühendisliği"),
        (["distributed systems", "dagitik sistemler"], "dağıtık sistemler"),
        (["cloud computing", "bulut bilisim"], "bulut bilişim"),
        (["human-computer interaction", "human computer interaction", "insan bilgisayar etkilesimi"], "insan-bilgisayar etkileşimi"),
        (["educational technology", "egitim teknolojileri"], "eğitim teknolojileri"),
        (["renewable energy", "yenilenebilir enerji"], "yenilenebilir enerji"),
        (["power systems", "guc sistemleri"], "güç sistemleri"),
        (["wireless communication", "kablosuz haberlesme"], "kablosuz haberleşme"),
        (["materials science", "malzeme bilimi"], "malzeme bilimi"),
        (["nanotechnology", "nanoteknoloji"], "nanoteknoloji"),
        (["genetics", "genetik"], "genetik"),
        (["molecular biology", "molekuler biyoloji"], "moleküler biyoloji"),
        (["epidemiology", "epidemiyoloji"], "epidemiyoloji"),
        (["public health", "halk sagligi"], "halk sağlığı"),
        (["econometrics", "ekonometri"], "ekonometri"),
        (["finance", "finans"], "finans"),
        (["supply chain", "tedarik zinciri"], "tedarik zinciri"),
        (["entrepreneurship", "girisimcilik"], "girişimcilik"),
    ];

    public static List<string> Find(string? text, int max)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];
        var plain = " " + Catalog.FoldPlain(text) + " ";
        var hits = new List<(int Index, string Label)>();
        foreach (var (phrases, label) in Vocabulary)
        {
            var best = -1;
            foreach (var p in phrases)
            {
                var i = plain.IndexOf(" " + Catalog.FoldPlain(p) + " ", StringComparison.Ordinal);
                if (i < 0) i = plain.IndexOf(" " + Catalog.FoldPlain(p), StringComparison.Ordinal) is var j && j >= 0 && p.Length >= 8 ? j : -1;
                if (i >= 0 && (best < 0 || i < best)) best = i;
            }
            if (best >= 0) hits.Add((best, label));
        }
        return hits.OrderBy(h => h.Index).Select(h => h.Label).Distinct().Take(max).ToList();
    }
}
