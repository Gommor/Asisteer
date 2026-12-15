using System.Text.RegularExpressions;
using Asisteer.Data;

namespace Asisteer.Services;

/// <summary>
/// CV metnindeki ve köprülerindeki iletişim adreslerini ayırır. Model bu adresleri görmez; maskelenmeden önce buradan alınır.
/// </summary>
public static partial class CvLinks
{
    public sealed record Pick(string GithubUrl, IReadOnlyList<string> OtherLinks)
    {
        public string ContactEmail { get; init; } = "";
    }

    public static Pick From(string? text, IEnumerable<string>? extraLinks = null)
    {
        var extras = (extraLinks ?? []).Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
        var email = ExtractEmail(text, extras);

        var github = "";
        var others = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void ConsiderUrl(string raw)
        {
            var cleaned = raw.Trim().TrimEnd('.', ',', ';', ':', '!', '?', ')', ']', '>', '"', '\'');
            if (cleaned.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)) return;
            if (cleaned.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                cleaned = "https://" + cleaned[7..];
            if (!TextUtil.TryHttpsUrl(cleaned, out var url)) return;
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return;
            if (IsBareSocialRoot(uri)) return;
            // Yayın bağlantıları (DOI) kişinin profil adresi değildir.
            if (uri.Host.EndsWith("doi.org", StringComparison.OrdinalIgnoreCase)) return;
            if (!seen.Add(url)) return;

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

        // Metindeki adresler önce, PDF/DOCX köprüleri ardından eklenir.
        if (!string.IsNullOrWhiteSpace(text))
        {
            foreach (Match match in LinkRegex().Matches(text))
            {
                if (match.Index > 0 && text[match.Index - 1] == '@') continue;
                ConsiderUrl(match.Value);
            }
        }
        foreach (var link in extras)
            ConsiderUrl(link);

        return new Pick(github, others) { ContactEmail = email };
    }

    /// <summary>
    /// Özgeçmişte yalnızca kimlik numarası olarak yazılmış akademik profiller adrese çevrilir:
    /// "ORCID: 0000-0002-…", "Google Scholar: Dg6R6ooAAAAJ", "Scopus ID: 57949386400".
    /// </summary>
    public static IReadOnlyList<string> AcademicIdLinks(string? text)
    {
        var links = new List<string>();
        if (string.IsNullOrWhiteSpace(text)) return links;
        var orcid = OrcidIdRegex().Match(text);
        if (orcid.Success) links.Add("https://orcid.org/" + orcid.Groups[1].Value.ToUpperInvariant());
        var scholar = ScholarIdRegex().Match(text);
        if (scholar.Success) links.Add("https://scholar.google.com/citations?user=" + scholar.Groups[1].Value);
        var scopus = ScopusIdRegex().Match(text);
        if (scopus.Success) links.Add("https://www.scopus.com/authid/detail.uri?authorId=" + scopus.Groups[1].Value);
        return links;
    }

    [GeneratedRegex(@"orcid(?:\s*id)?\s*[:#]?\s*(?:https?://orcid\.org/)?(\d{4}-\d{4}-\d{4}-\d{3}[\dXx])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex OrcidIdRegex();

    [GeneratedRegex(@"google\s+scholar(?:\s*id)?\s*:\s*([A-Za-z0-9_-]{12})\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ScholarIdRegex();

    [GeneratedRegex(@"scopus(?:\s*author)?\s*id\s*:\s*(\d{8,12})\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ScopusIdRegex();

    private static string ExtractEmail(string? text, IReadOnlyList<string> extras)
    {
        foreach (var link in extras)
        {
            if (!link.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)) continue;
            var candidate = link[7..].Split('?', 2)[0].Trim();
            if (AuthService.IsValidEmail(candidate))
                return User.NormalizeEmail(candidate);
        }

        if (!string.IsNullOrWhiteSpace(text))
        {
            foreach (Match match in EmailRegex().Matches(text))
            {
                var candidate = match.Value.Trim().TrimEnd('.', ',', ';', ':', ')', ']', '>');
                if (AuthService.IsValidEmail(candidate))
                    return User.NormalizeEmail(candidate);
            }
        }
        return "";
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

    private static bool IsBareSocialRoot(Uri uri)
    {
        var host = uri.Host.ToLowerInvariant();
        if (host.StartsWith("www.", StringComparison.Ordinal)) host = host[4..];
        if (host is "github.com" or "linkedin.com" or "gitlab.com" or "kaggle.com" or "medium.com"
            or "twitter.com" or "x.com" or "instagram.com" or "behance.net" or "huggingface.co")
        {
            return uri.AbsolutePath.Trim('/').Length == 0;
        }
        return false;
    }

    [GeneratedRegex(@"(?:https?://|www\.)[^\s<>""')\]]+|\b(?:linkedin|github|gitlab|twitter|instagram|facebook|medium|kaggle|behance|orcid|researchgate|scholar\.google|huggingface|stackoverflow|leetcode|hackerrank)\.[a-z.]{2,}/[^\s<>""')\]]*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex LinkRegex();

    [GeneratedRegex(@"\b[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex EmailRegex();
}
