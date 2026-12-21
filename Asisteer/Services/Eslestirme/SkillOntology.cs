using Asisteer.Data;

namespace Asisteer.Services;

/// <summary>
/// Beceri ağacı (<see cref="SkillTree"/>) üzerinde Wu–Palmer benzerliği:
/// WP(a, b) = 2 · derinlik(LCS) / (derinlik(a) + derinlik(b)), kök (alan) derinliği 1.
/// Ağaç çok ebeveynli olabildiği için her beceri için kökten gelen tüm yollar tutulur ve en yüksek değer alınır.
/// Bir becerinin daha genel bir becerinin altında tanımı varsa (Keras → Derin öğrenme) grubun doğrudan altındaki
/// yol kullanılmaz; böylece aynı gruptaki ama farklı dallardaki beceriler (React, ASP.NET Core) yalnızca ortak
/// grupları kadar benzer sayılır. Katalogda olmayan beceri için 0 döner (anlamsal katmana kalır).
/// </summary>
public static class SkillOntology
{
    private sealed record Node(string Name, List<string[]> Paths, bool ExactOnly);

    private static readonly Lazy<Dictionary<string, Node>> Nodes = new(Build);

    /// <summary>Wu–Palmer benzerliği, 0–1. Aynı beceri 1; ortak kökü olmayanlar ya da bilinmeyen beceri 0.</summary>
    public static double WuPalmer(string a, string b)
    {
        var ka = SkillMatch.CanonicalKey(a);
        var kb = SkillMatch.CanonicalKey(b);
        if (ka.Length == 0 || kb.Length == 0) return 0;
        if (ka == kb) return 1;
        if (!Nodes.Value.TryGetValue(ka, out var na) || !Nodes.Value.TryGetValue(kb, out var nb)) return 0;
        if (na.ExactOnly || nb.ExactOnly) return 0;

        double best = 0;
        foreach (var pa in na.Paths)
            foreach (var pb in nb.Paths)
            {
                var common = 0;
                while (common < pa.Length && common < pb.Length && pa[common] == pb[common]) common++;
                if (common == 0) continue;
                best = Math.Max(best, 2.0 * common / (pa.Length + pb.Length));
            }
        return best;
    }

    /// <summary>İki beceri arasındaki en yakın ortak üst kavramın adı (açıklama için). Yoksa null.</summary>
    public static string? CommonParent(string a, string b)
    {
        var ka = SkillMatch.CanonicalKey(a);
        var kb = SkillMatch.CanonicalKey(b);
        if (!Nodes.Value.TryGetValue(ka, out var na) || !Nodes.Value.TryGetValue(kb, out var nb)) return null;
        (double Score, string? Name) best = (0, null);
        foreach (var pa in na.Paths)
            foreach (var pb in nb.Paths)
            {
                var common = 0;
                while (common < pa.Length && common < pb.Length && pa[common] == pb[common]) common++;
                if (common == 0) continue;
                var s = 2.0 * common / (pa.Length + pb.Length);
                if (s > best.Score) best = (s, pa[common - 1]);
            }
        return best.Name is { } n && n.StartsWith("grup:", StringComparison.Ordinal)
            ? SkillCatalog.Groups.First(g => g.Key == n[5..]).Name
            : best.Name;
    }

    /// <summary>a, b'nin alt kavramı mı (Keras, Derin öğrenme'nin). Açıklama cümlesi için.</summary>
    public static bool IsNarrowerThan(string a, string b)
    {
        var ka = SkillMatch.CanonicalKey(a);
        var kb = SkillMatch.CanonicalKey(b);
        if (!Nodes.Value.TryGetValue(ka, out var na) || !Nodes.Value.TryGetValue(kb, out var nb)) return false;
        var bName = nb.Name;
        return na.Paths.Any(p => p.Length > 1 && p[..^1].Contains(bName));
    }

    /// <summary>
    /// Genel becerinin (broad) istenen becerinin (narrow) kaç kademe üstünde olduğu: Derin öğrenme → PyTorch 1,
    /// Yapay zeka → Görüntü işleme 2. Alt kavramı değilse 0.
    /// </summary>
    public static int StepsBelow(string narrow, string broad)
    {
        var kn = SkillMatch.CanonicalKey(narrow);
        var kb = SkillMatch.CanonicalKey(broad);
        if (!Nodes.Value.TryGetValue(kn, out var nn) || !Nodes.Value.TryGetValue(kb, out var nb)) return 0;
        var best = 0;
        foreach (var p in nn.Paths)
        {
            var i = Array.LastIndexOf(p, nb.Name, p.Length - 2);
            if (i < 0) continue;
            // Katalogda görünmeyen ara kavramlar ("Matematiksel programlama") kademe sayılmaz (2.6.1):
            // Optimizasyon → Doğrusal programlama bir kademedir.
            var steps = 1 + p.Skip(i + 1).Take(p.Length - 2 - i).Count(x => CatalogKeys.Value.Contains(SkillMatch.CanonicalKey(x)));
            if (best == 0 || steps < best) best = steps;
        }
        return best;
    }

    private static readonly Lazy<HashSet<string>> CatalogKeys = new(() =>
        SkillCatalog.Groups.SelectMany(g => g.Skills).Select(SkillMatch.CanonicalKey).ToHashSet(StringComparer.Ordinal));

    private static readonly Lazy<HashSet<string>> ToolKeys = new(() =>
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var x in SkillTree.Tools)
        {
            var k = SkillMatch.CanonicalKey(x);
            if (!Nodes.Value.ContainsKey(k)) throw new InvalidOperationException($"Araç listesinde katalogda olmayan beceri: {x}");
            keys.Add(k);
        }
        return keys;
    });

    /// <summary>
    /// Beceri bir araç, dil ya da ürün adı mı (PyTorch, SolidWorks, SQL); kavram değil (Görüntü işleme, Sonlu elemanlar analizi).
    /// Katalogdaki beceriler için <see cref="SkillTree.Tools"/> listesi esastır. Katalog dışı adlarda (akademisyenin yazdığı "FastAPI")
    /// ad biçimine bakılır: Türkçe harf içeren ya da ikinci sözcüğü küçük harfle başlayan adlar kavramdır; rakam ya da . # + / içeren,
    /// iç büyük harfli (FastAPI) ya da 5+ harf büyük harfli (CATIA) adlar araçtır; kısa kısaltmalar (IoT, NLP) kavram sayılır.
    /// </summary>
    public static bool IsNamedTool(string skill)
    {
        var s = skill.Trim();
        if (s.Length == 0) return false;
        var key = SkillMatch.CanonicalKey(s);
        if (Nodes.Value.ContainsKey(key)) return ToolKeys.Value.Contains(key);
        if (s.Length < 2 || s.IndexOfAny("çğıöşüÇĞİÖŞÜâîû".ToCharArray()) >= 0) return false;
        var words = s.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Skip(1).Any(x => char.IsLower(x[0]))) return false;   // "Veri modelleme"
        if (s.IndexOfAny(".#+/0123456789".ToCharArray()) >= 0) return true;
        if (words.Length > 1) return true;                                // "Spring Security"
        var w0 = words[0];
        if (w0.Count(char.IsLetter) <= 4) return false;                   // IoT, NLP
        return w0.All(ch => !char.IsLetter(ch) || char.IsUpper(ch)) || w0.Skip(1).Any(char.IsUpper);
    }

    /// <summary>Ağaçta tanımlı mı.</summary>
    public static bool Knows(string skill) => Nodes.Value.ContainsKey(SkillMatch.CanonicalKey(skill));

    /// <summary>
    /// Açıklamada gösterilecek ad: katalogdaki yazımı ("python" → "Python", "react.js - frontend" → "React").
    /// Parçalardan birden çoğu katalogdaysa ya da hiçbiri değilse öğrencinin yazdığı gibi kalır (2.7).
    /// </summary>
    public static string DisplayName(string skill)
    {
        var raw = skill.Trim();
        if (Nodes.Value.TryGetValue(SkillMatch.CanonicalKey(raw), out var n)) return n.Name;
        var hits = SkillMatch.AlternativesOf(raw).Skip(1).Select(SkillMatch.CanonicalKey).Where(Nodes.Value.ContainsKey).Distinct().ToList();
        if (hits.Count == 1) return Nodes.Value[hits[0]].Name;
        // Katalog dışı ve tamamen küçük harfli ad (ilan sihirbazı küçük harfle saklar): ilk harf büyük ("yapı dinamiği" → "Yapı dinamiği").
        return raw.Length > 0 && !raw.Any(char.IsUpper) && char.IsLetter(raw[0])
            ? raw[..1].ToUpper(System.Globalization.CultureInfo.GetCultureInfo("tr-TR")) + raw[1..]
            : raw;
    }

    private static Dictionary<string, Node> Build()
    {
        // Becerinin grupları (katalog) ve daha genel ebeveynleri (Refinements).
        var groupsOf = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var display = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var g in SkillCatalog.Groups)
            foreach (var s in g.Skills)
            {
                var k = SkillMatch.CanonicalKey(s);
                display.TryAdd(k, s);
                if (!groupsOf.TryGetValue(k, out var list)) groupsOf[k] = list = [];
                if (!list.Contains(g.Key)) list.Add(g.Key);
            }
        foreach (var (concept, group) in SkillTree.ConceptGroups)
        {
            var k = SkillMatch.CanonicalKey(concept);
            display.TryAdd(k, concept);
            if (!groupsOf.TryGetValue(k, out var list)) groupsOf[k] = list = [];
            if (!list.Contains(group)) list.Add(group);
        }

        var parentsOf = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var (child, parent) in SkillTree.Refinements)
        {
            var kc = SkillMatch.CanonicalKey(child);
            var kp = SkillMatch.CanonicalKey(parent);
            if (!groupsOf.ContainsKey(kp))
                throw new InvalidOperationException($"Beceri ağacında ebeveyn tanımsız: {parent}");
            if (!groupsOf.ContainsKey(kc))
                throw new InvalidOperationException($"Beceri ağacında alt beceri katalogda yok: {child}");
            if (!parentsOf.TryGetValue(kc, out var list)) parentsOf[kc] = list = [];
            if (!list.Contains(kp)) list.Add(kp);
        }

        var paths = new Dictionary<string, List<string[]>>(StringComparer.Ordinal);
        var visiting = new HashSet<string>(StringComparer.Ordinal);

        List<string[]> PathsOf(string key)
        {
            if (paths.TryGetValue(key, out var done)) return done;
            if (!visiting.Add(key)) throw new InvalidOperationException($"Beceri ağacında döngü: {display[key]}");
            var result = new List<string[]>();
            var name = display[key];
            if (parentsOf.TryGetValue(key, out var parents))
            {
                foreach (var p in parents)
                    foreach (var pp in PathsOf(p))
                        result.Add([.. pp, name]);
            }
            else
            {
                foreach (var g in groupsOf[key])
                {
                    var domain = SkillTree.DomainOfGroup.TryGetValue(g, out var d)
                        ? d : throw new InvalidOperationException($"Grubun alanı tanımsız: {g}");
                    result.Add([domain, "grup:" + g, name]);
                }
            }
            visiting.Remove(key);
            paths[key] = result;
            return result;
        }

        var nodes = new Dictionary<string, Node>(StringComparer.Ordinal);
        foreach (var key in groupsOf.Keys)
        {
            var exactOnly = groupsOf[key].All(SkillTree.ExactOnlyGroups.Contains);
            nodes[key] = new Node(display[key], PathsOf(key), exactOnly);
        }
        return nodes;
    }
}
