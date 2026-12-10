using System.Text.RegularExpressions;
using MyVocaList.Contracts.DTOs;

namespace MyVocaList.Domain.Rules;

/// <summary>Which Wikidata search results are music acts, and which one matches an artist name (REQ-WIKI-04, 09).</summary>
public static partial class MusicActRules
{
    /// <summary>True when the English description has a music act word and no release or track word (whole words).</summary>
    public static bool IsMusicAct(string? description)
        => !string.IsNullOrEmpty(description)
           && MusicActWords().IsMatch(description)
           && !ExcludedWords().IsMatch(description);

    /// <summary>The first music act, in the given order, whose label or matched alias equals the name ignoring case.</summary>
    public static WikidataArtist? AutomaticMatch(string name, IReadOnlyList<WikidataArtist> candidates)
        => candidates.FirstOrDefault(candidate =>
            IsMusicAct(candidate.Description)
            && (string.Equals(candidate.Label, name, StringComparison.OrdinalIgnoreCase)
                || string.Equals(candidate.MatchedAlias, name, StringComparison.OrdinalIgnoreCase)));

    [GeneratedRegex(@"\b(band|singer|musician|group|duo|trio|quartet|rapper|songwriter|composer|orchestra|ensemble)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MusicActWords();

    [GeneratedRegex(@"\b(album|discography|song|single)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ExcludedWords();
}
