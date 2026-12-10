namespace MyVocaList.Domain.Rules;

/// <summary>
/// Builds the "Search on YouTube" link (REQ-MSRC-05, REQ-YTS-01) and decides which links may not leave the
/// "Find videos" page (REQ-YTS-08). The app never calls the YouTube Data API.
/// </summary>
public static class YouTubeSearchLinkRules
{
    private const string ResultsBase = "https://www.youtube.com/results?search_query=";
    private const string KaraokeSuffix = "karaoke";

    // Schemes a web page uses inside itself; every other scheme hands the link to another app.
    private static readonly string[] InPageSchemes = ["http", "https", "about", "data", "blob"];

    /// <summary>
    /// Returns the results-page URL for <see cref="BuildSearchText"/>, URL-encoded.
    /// </summary>
    public static string BuildResultsUrl(string? title, string? artist)
        => BuildResultsUrlForText(BuildSearchText(title, artist));

    /// <summary>
    /// Returns <c>"&lt;title&gt; &lt;artist&gt; karaoke"</c>; a missing title and/or artist is left out (REQ-YTS-01).
    /// </summary>
    public static string BuildSearchText(string? title, string? artist)
    {
        string?[] parts = [title, artist, KaraokeSuffix];
        return string.Join(' ', parts.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!.Trim()));
    }

    /// <summary>Returns the results-page URL for a ready search text; a blank text searches <c>karaoke</c>.</summary>
    public static string BuildResultsUrlForText(string? searchText)
    {
        var query = string.IsNullOrWhiteSpace(searchText) ? KaraokeSuffix : searchText.Trim();
        return ResultsBase + Uri.EscapeDataString(query);
    }

    /// <summary>True for links such as <c>intent:</c> or <c>vnd.youtube:</c> that open another app.</summary>
    public static bool IsLeavingAppLink(string? url)
        => Uri.TryCreate(url, UriKind.Absolute, out var uri)
           && !InPageSchemes.Contains(uri.Scheme, StringComparer.OrdinalIgnoreCase);
}
