using System.Text.RegularExpressions;

namespace Asisteer.Services;

/// <summary>
/// CV metnindeki adresleri iletişim alanlarına ayırır. Model bu adresleri görmez; maskelenmeden önce buradan alınır.
/// </summary>
public static partial class CvLinks
{
    public sealed record Pick(string GithubUrl, IReadOnlyList<string> OtherLinks);

    public static Pick From(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return new Pick("", []);

        var github = "";
        var others = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (Match match in LinkRegex().Matches(text))
        {
            var raw = match.Value.Trim().TrimEnd('.', ',', ';', ':', '!', '?', ')', ']', '>', '"', '\'');
            if (!TextUtil.TryHttpsUrl(raw, out var url)) continue;
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) continue;
            if (!seen.Add(url)) continue;

            if (IsGithubProfile(uri))
            {
                if (github.Length == 0) github = url;
                else AddOther(others, url);
            }
            else
            {
                AddOther(others, url);
            }
        }

        return new Pick(github, others);
    }

    private static void AddOther(List<string> others, string url)
    {
        if (others.Count >= 5) return;
        if (string.Join('\n', others.Append(url)).Length > 1000) return;
        others.Add(url);
    }

    private static bool IsGithubProfile(Uri uri)
        => uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase)
           || uri.Host.Equals("www.github.com", StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"(?:https?://|www\.)[^\s<>""')\]]+|\b(?:linkedin|github|gitlab|twitter|instagram|facebook|medium|kaggle|behance|orcid|researchgate|scholar\.google)\.[a-z.]{2,}/[^\s<>""')\]]*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex LinkRegex();
}
