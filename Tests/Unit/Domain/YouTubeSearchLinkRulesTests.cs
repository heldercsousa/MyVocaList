using MyVocaList.Domain.Rules;

namespace MyVocaList.Tests.Unit.Domain;

public class YouTubeSearchLinkRulesTests
{
    // [AC] REQ-MSRC-05: "Search on YouTube" opens youtube.com/results?search_query=<title> <artist> karaoke; values are trimmed and URL-encoded
    // [AC] REQ-YTS-01: only the title and/or artist that are set are used; with neither, "karaoke" alone
    [Theory]
    [InlineData("Bohemian Rhapsody", "Queen", "Bohemian%20Rhapsody%20Queen%20karaoke")]
    [InlineData("  Rock & Roll ", " AC/DC ", "Rock%20%26%20Roll%20AC%2FDC%20karaoke")]
    [InlineData("Africa", null, "Africa%20karaoke")]
    [InlineData("Africa", "  ", "Africa%20karaoke")]
    [InlineData(null, "Toto", "Toto%20karaoke")]
    [InlineData("", "Toto", "Toto%20karaoke")]
    [InlineData(null, null, "karaoke")]
    [InlineData(" ", "", "karaoke")]
    public void BuildResultsUrl_BuildsResultsUrlWithKaraokeSuffix(string? title, string? artist, string query)
    {
        var url = YouTubeSearchLinkRules.BuildResultsUrl(title, artist);

        Assert.Equal("https://www.youtube.com/results?search_query=" + query, url);
    }
}
