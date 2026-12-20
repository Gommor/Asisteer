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

    /// <summary>Ağaçta tanımlı mı.</summary>
    public static bool Knows(string skill) => Nodes.Value.ContainsKey(SkillMatch.CanonicalKey(skill));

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
