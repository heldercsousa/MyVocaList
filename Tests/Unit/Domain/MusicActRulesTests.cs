using MyVocaList.Contracts.DTOs;
using MyVocaList.Domain.Rules;

namespace MyVocaList.Tests.Unit.Domain;

public class MusicActRulesTests
{
    private static WikidataArtist Candidate(
        string id, string label, string? description = "British rock band", string? matchedAlias = null)
        => new(id, label, description, matchedAlias);

    // [AC] REQ-WIKI-04: Remote artist suggestions are music acts, recognised by their description; a release or track is not; the words match whole words only; no description is not a music act.
    [Theory]
    [InlineData("British rock band", true)]
    [InlineData("American singer", true)]
    [InlineData("Brazilian musician", true)]
    [InlineData("South Korean boy group", true)]
    [InlineData("French electronic music duo", true)]
    [InlineData("American jazz trio", true)]
    [InlineData("Swedish pop quartet", true)]
    [InlineData("American rapper", true)]
    [InlineData("Canadian songwriter", true)]
    [InlineData("German composer", true)]
    [InlineData("Austrian orchestra", true)]
    [InlineData("early music ensemble", true)]
    [InlineData("American Singer-Songwriter", true)]
    [InlineData("album by the band X", false)]
    [InlineData("discography of an American singer", false)]
    [InlineData("song by a British band", false)]
    [InlineData("Single by the rapper Y", false)]
    [InlineData("groupie", false)]
    [InlineData("bandit", false)]
    [InlineData("husband of a queen", false)]
    [InlineData(null, false)]
    [InlineData("", false)]
    public void IsMusicAct_ByWholeWordDescription(string? description, bool expected)
    {
        Assert.Equal(expected, MusicActRules.IsMusicAct(description));
    }

    // [AC] REQ-WIKI-09: The automatic match is the first music act whose label equals the name ignoring case.
    [Fact]
    public void AutomaticMatch_LabelIgnoringCase_ReturnsFirstInOrder()
    {
        WikidataArtist[] candidates = [Candidate("Q1", "Queens"), Candidate("Q2", "QUEEN"), Candidate("Q3", "Queen")];

        var match = MusicActRules.AutomaticMatch("queen", candidates);

        Assert.Equal("Q2", match?.Id);
    }

    // [AC] REQ-WIKI-09: A matched alias equal to the name also matches.
    [Fact]
    public void AutomaticMatch_MatchedAlias_Returns()
    {
        WikidataArtist[] candidates = [Candidate("Q1", "Madonna Louise Ciccone", matchedAlias: "Madonna")];

        var match = MusicActRules.AutomaticMatch("madonna", candidates);

        Assert.Equal("Q1", match?.Id);
    }

    // [AC] REQ-WIKI-09: Only music acts can be the automatic match.
    [Fact]
    public void AutomaticMatch_SkipsNonMusicAct()
    {
        WikidataArtist[] candidates =
        [
            Candidate("Q1", "Queen", "female monarch"),
            Candidate("Q2", "Queen", "British rock band"),
        ];

        var match = MusicActRules.AutomaticMatch("Queen", candidates);

        Assert.Equal("Q2", match?.Id);
    }
}
