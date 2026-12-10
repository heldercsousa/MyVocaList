using MyVocaList.Contracts.DTOs;
using MyVocaList.Domain.Rules;

namespace MyVocaList.Tests.Unit.Domain;

public class MusicActRulesTests
{
    private static WikidataArtist Candidate(
        string id, string label, string? description = "British rock band", string? matchedAlias = null)
        => new(id, label, description, matchedAlias);

    // [AC] REQ-WIKI-04: Remote artist suggestions are music acts, recognised by their description.
    [Theory]
    [InlineData("British rock band")]
    [InlineData("American singer")]
    [InlineData("Brazilian musician")]
    [InlineData("South Korean boy group")]
    [InlineData("French electronic music duo")]
    [InlineData("American jazz trio")]
    [InlineData("Swedish pop quartet")]
    [InlineData("American rapper")]
    [InlineData("Canadian songwriter")]
    [InlineData("German composer")]
    [InlineData("Austrian orchestra")]
    [InlineData("early music ensemble")]
    [InlineData("American Singer-Songwriter")]
    public void IsMusicAct_MusicWord_True(string description)
    {
        Assert.True(MusicActRules.IsMusicAct(description));
    }

    // [AC] REQ-WIKI-04: A description naming a release or a track is not a music act.
    [Theory]
    [InlineData("album by the band X")]
    [InlineData("discography of an American singer")]
    [InlineData("song by a British band")]
    [InlineData("Single by the rapper Y")]
    public void IsMusicAct_ExcludedWord_False(string description)
    {
        Assert.False(MusicActRules.IsMusicAct(description));
    }

    // [AC] REQ-WIKI-04: The music act words match whole words only.
    [Theory]
    [InlineData("groupie")]
    [InlineData("bandit")]
    [InlineData("husband of a queen")]
    public void IsMusicAct_PartOfWord_False(string description)
    {
        Assert.False(MusicActRules.IsMusicAct(description));
    }

    // [AC] REQ-WIKI-04: A result without a description is not a music act.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void IsMusicAct_NullOrEmpty_False(string? description)
    {
        Assert.False(MusicActRules.IsMusicAct(description));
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

    // [AC] REQ-WIKI-09: No candidate with an equal label or alias means no match.
    [Fact]
    public void AutomaticMatch_NoEqualName_Null()
    {
        WikidataArtist[] candidates = [Candidate("Q1", "Queens", matchedAlias: "Queen B")];

        Assert.Null(MusicActRules.AutomaticMatch("Queen", candidates));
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
