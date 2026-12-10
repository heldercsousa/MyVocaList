using MyVocaList.Contracts.DTOs.Suggestions;

namespace MyVocaList.Tests.Unit.Services;

/// <summary>Song image priority: song picture, artist picture, placeholder (REQ-WIKI-11).</summary>
public class SongImageResolverTests
{
    [Theory]
    [InlineData("song", "artist", "song")]
    [InlineData(null, "artist", "artist")]
    [InlineData(null, null, null)]
    public void Resolve_SongThenArtistThenNull(string? song, string? artist, string? expected)
    {
        // [AC] REQ-WIKI-11: a song shows its uploaded picture, else its artist's picture, else the placeholder
        Assert.Equal(expected, SongImageResolver.Resolve(song, artist));
    }
}
