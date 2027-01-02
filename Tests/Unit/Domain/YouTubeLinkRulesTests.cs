using MyVocaList.Domain.Rules;

namespace MyVocaList.Tests.Unit.Domain;

public class YouTubeLinkRulesTests
{
    private const string Id = "dQw4w9WgXcQ";

    // [AC] REQ-MSRC-06: the 11-character id is extracted from youtu.be, watch (with extra parameters), shorts, embed, m. and music. hosts and surrounding text; ids may contain '-' and '_'
    [Theory]
    [InlineData("https://youtu.be/dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ&t=42s&list=PL123", "dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/shorts/dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/embed/dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    [InlineData("https://m.youtube.com/watch?v=dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    [InlineData("https://music.youtube.com/watch?v=dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    [InlineData("  Check this https://youtu.be/dQw4w9WgXcQ?si=abc  ", "dQw4w9WgXcQ")]
    [InlineData("https://youtu.be/abc-DEF_123", "abc-DEF_123")]
    [InlineData("https://www.youtube.com/watch?v=_-_-_-_-_-_", "_-_-_-_-_-_")]
    public void TryExtractVideoId_AcceptedLinkShapes_ReturnsId(string url, string expectedId)
    {
        Assert.True(YouTubeLinkRules.TryExtractVideoId(url, out var id));
        Assert.Equal(expectedId, id);
    }

    // [AC] REQ-MSRC-06: playlist-only links, non-YouTube hosts and empty input are rejected
    [Theory]
    [InlineData("https://www.youtube.com/playlist?list=PLabcdefghijk")]
    [InlineData("https://vimeo.com/dQw4w9WgXcQ")]
    [InlineData("https://evil.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("")]
    [InlineData(null)]
    public void TryExtractVideoId_RejectedInput_ReturnsFalse(string? text)
    {
        Assert.False(YouTubeLinkRules.TryExtractVideoId(text, out _));
    }
}
