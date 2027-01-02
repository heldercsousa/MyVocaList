using MyVocaList.Contracts.DTOs;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Rules;

namespace MyVocaList.Tests.Unit.Domain;

public class LyricsOriginRulesTests
{
    public static TheoryData<string?, LyricsLookupResult?, LyricsOrigin?> CreateOriginCases()
        => new()
        {
            { "A", LyricsLookupResult.Found("A"), LyricsOrigin.LyricsSource },
            { "B", LyricsLookupResult.Found("A"), LyricsOrigin.User },
            { "B", null, LyricsOrigin.User },
            { "B", LyricsLookupResult.NoMatch, LyricsOrigin.User },
            { "  ", LyricsLookupResult.NoMatch, LyricsOrigin.NoneFound },
            { null, LyricsLookupResult.NoAnswer, null },
            { null, null, null },
        };

    public static TheoryData<string?, string?, LyricsOrigin?> UnchangedLyricsCases()
    {
        var data = new TheoryData<string?, string?, LyricsOrigin?>();
        var pairs = new (string? Stored, string? Saved)[]
        {
            ("A", "A"), ("A", " A "), (null, ""), ("", " "), (" ", null),
        };
        foreach (var (stored, saved) in pairs)
        {
            foreach (var origin in new LyricsOrigin?[] { null, LyricsOrigin.LyricsSource, LyricsOrigin.User, LyricsOrigin.NoneFound })
            {
                data.Add(stored, saved, origin);
            }
        }
        return data;
    }

    public static TheoryData<string?, LyricsOrigin?> ChangedOrEmptiedLyricsCases()
    {
        var data = new TheoryData<string?, LyricsOrigin?>();
        foreach (var origin in new LyricsOrigin?[] { null, LyricsOrigin.LyricsSource, LyricsOrigin.User, LyricsOrigin.NoneFound })
        {
            data.Add("B", origin);
        }
        data.Add("", LyricsOrigin.LyricsSource);
        return data;
    }

    // [AC] REQ-SLD-26: Lyrics decide the origin against the pick lookup: equal to its Found text is lyrics source; otherwise non-blank is user; blank with a definite no match is none found; blank with no answer or no lookup is not recorded.
    [Theory]
    [MemberData(nameof(CreateOriginCases))]
    public void OnCreate_ResolvesOriginFromLyricsAndPickLookup(string? lyrics, LyricsLookupResult? pickLookup, LyricsOrigin? expected)
    {
        var origin = LyricsOriginRules.OnCreate(lyrics, pickLookup);

        Assert.Equal(expected, origin);
    }

    // [AC] REQ-SLD-27: Changed or emptied lyrics give the origin user, whatever the stored origin was.
    [Theory]
    [MemberData(nameof(ChangedOrEmptiedLyricsCases))]
    public void OnUpdate_ChangedOrEmptiedLyrics_User(string? saved, LyricsOrigin? storedOrigin)
    {
        var origin = LyricsOriginRules.OnUpdate("A", storedOrigin, saved);

        Assert.Equal(LyricsOrigin.User, origin);
    }

    // [AC] REQ-SLD-27: Unchanged lyrics (blank equals blank, trimmed compare) keep the stored origin.
    [Theory]
    [MemberData(nameof(UnchangedLyricsCases))]
    public void OnUpdate_LyricsUnchanged_KeepsOrigin(string? stored, string? saved, LyricsOrigin? storedOrigin)
    {
        var origin = LyricsOriginRules.OnUpdate(stored, storedOrigin, saved);

        Assert.Equal(storedOrigin, origin);
    }

    // [AC] REQ-SLD-24: A lookup on open is needed only for a Deezer song with blank lyrics and no recorded origin (REQ-SLD-19); a local-only song, a song with lyrics, or a song with an origin needs none.
    [Theory]
    [InlineData("Deezer", "123", "  ", null, true)]
    [InlineData(null, null, null, null, false)]
    [InlineData("Deezer", "123", "Some lyrics", null, false)]
    [InlineData("Deezer", "123", null, LyricsOrigin.User, false)]
    [InlineData("Deezer", "123", "", LyricsOrigin.NoneFound, false)]
    [InlineData("Deezer", "123", " ", LyricsOrigin.LyricsSource, false)]
    public void NeedsLookupOnOpen_ByProviderLyricsAndOrigin(
        string? provider, string? id, string? lyrics, LyricsOrigin? origin, bool expected)
    {
        var needs = LyricsOriginRules.NeedsLookupOnOpen(provider, id, lyrics, origin);

        Assert.Equal(expected, needs);
    }
}
