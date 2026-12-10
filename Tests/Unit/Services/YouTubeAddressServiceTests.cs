using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Services;

namespace MyVocaList.Tests.Unit.Services;

public class YouTubeAddressServiceTests
{
    private const string Id = "dQw4w9WgXcQ";
    private const string OtherId = "9bZkp7q19f0";

    private static YouTubeAddressService CreateSut() => new();

    // [AC] REQ-YTS-04: a video that is not yet linked or pending can be added; only "v" identifies it
    [Theory]
    [InlineData("https://m.youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://m.youtube.com/watch?pp=ygUHa2FyYW9rZQ%3D%3D&v=dQw4w9WgXcQ&list=RD123#x")]
    [InlineData("https://www.youtube.com/shorts/dQw4w9WgXcQ")]
    [InlineData("https://youtu.be/dQw4w9WgXcQ?si=abc")]
    public void Evaluate_VideoPageNotAdded_ReturnsCanAddWithId(string address)
    {
        var result = CreateSut().Evaluate(address, [OtherId]);

        Assert.Equal(new YouTubeAddressEvaluation(YouTubeAddressStatus.CanAdd, Id), result);
    }

    // [AC] REQ-YTS-04: a video already linked or pending shows "Added"
    [Fact]
    public void Evaluate_VideoAlreadyAdded_ReturnsAlreadyAddedWithId()
    {
        var result = CreateSut().Evaluate($"https://m.youtube.com/watch?v={Id}&t=10s", [OtherId, Id]);

        Assert.Equal(new YouTubeAddressEvaluation(YouTubeAddressStatus.AlreadyAdded, Id), result);
    }

    // [AC] REQ-YTS-04: video ids are case-sensitive, even if the caller's set ignores case
    [Fact]
    public void Evaluate_AddedIdDiffersOnlyInCase_ReturnsCanAdd()
    {
        var added = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Id.ToUpperInvariant() };

        var result = CreateSut().Evaluate($"https://m.youtube.com/watch?v={Id}", added);

        Assert.Equal(YouTubeAddressStatus.CanAdd, result.Status);
    }

    // [AC] REQ-YTS-04: no video is offered unless a normal page address holds one (never intent: links)
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https://m.youtube.com/")]
    [InlineData("https://m.youtube.com/results?search_query=karaoke")]
    [InlineData("https://m.youtube.com/watch?v=short")]
    [InlineData("https://example.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("intent://www.youtube.com/watch?v=dQw4w9WgXcQ#Intent;scheme=http;package=com.google.android.youtube;end")]
    [InlineData("vnd.youtube:dQw4w9WgXcQ")]
    [InlineData("vnd.youtube://www.youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("intent://x#Intent;S.browser_fallback_url=https://youtu.be/dQw4w9WgXcQ;end")]
    [InlineData("look https://youtu.be/dQw4w9WgXcQ")]
    public void Evaluate_NoVideoInPageAddress_ReturnsNoVideo(string? address)
    {
        var result = CreateSut().Evaluate(address, []);

        Assert.Equal(new YouTubeAddressEvaluation(YouTubeAddressStatus.NoVideo, null), result);
    }

    // [AC] REQ-YTS-04: the answer always belongs to the address just given, so an earlier video cannot override it
    [Fact]
    public void Evaluate_NewerAddressAfterPrevious_ReflectsOnlyTheNewerOne()
    {
        var sut = CreateSut();

        sut.Evaluate($"https://m.youtube.com/watch?v={Id}", [Id]);
        var newer = sut.Evaluate($"https://m.youtube.com/watch?v={OtherId}", [Id]);
        var repeated = sut.Evaluate($"https://m.youtube.com/watch?v={OtherId}", [Id]);

        Assert.Equal(new YouTubeAddressEvaluation(YouTubeAddressStatus.CanAdd, OtherId), newer);
        Assert.Equal(newer, repeated);
    }
}
