using MyVocaList.Domain.Rules;

namespace MyVocaList.Tests.Unit.Domain;

public class ImageReferenceRulesTests
{
    private const string SongName = "0123456789abcdef0123456789abcdef";
    private const string SongRef = "local:songs/" + SongName;
    private const string ArtistRef = "local:artists/" + SongName;
    private const string VenueRef = "local:venues/" + SongName;
    private const string DeezerUrl = "https://cdn-images.dzcdn.net/images/cover/abc123/250x250-000000-80-0-0.jpg";
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "images-root");

    [Theory]
    // [AC] REQ-IMGH-02: an image larger than the box is downscaled to fit it, keeping the aspect ratio; never enlarged.
    [InlineData(4000, 3000, 512, 384)]
    [InlineData(1080, 1920, 288, 512)]
    [InlineData(2048, 2048, 512, 512)]
    [InlineData(513, 100, 512, 100)]
    [InlineData(300, 200, 300, 200)]
    [InlineData(10000, 5, 512, 1)]
    public void FitWithin_KeepsTheAspectRatioInsideTheBox(int width, int height, int expectedWidth, int expectedHeight)
        => Assert.Equal((expectedWidth, expectedHeight), ImageReferenceRules.FitWithin(width, height, 512));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https://e.com/a.jpg")]
    [InlineData("local:")]
    [InlineData("local:songs")]
    [InlineData("local:songs/")]
    [InlineData("local:songs/../../x")]
    [InlineData("local:songs/..\\..\\x")]
    [InlineData("local:../songs/0123456789abcdef0123456789abcdef")]
    [InlineData("local:/songs/0123456789abcdef0123456789abcdef")]
    [InlineData("local:songs/0123456789abcdef0123456789abcde")]
    [InlineData("local:songs/0123456789abcdef0123456789abcdef0")]
    [InlineData("local:songs/0123456789ABCDEF0123456789ABCDEF")]
    [InlineData("local:songs/0123456789abcdef0123456789abcdeg")]
    [InlineData("local:covers/0123456789abcdef0123456789abcdef")]
    [InlineData("local:songs/sub/0123456789abcdef0123456789abcdef")]
    [InlineData("LOCAL:songs/0123456789abcdef0123456789abcdef")]
    [InlineData("local:Songs/0123456789abcdef0123456789abcdef")]
    // [AC] REQ-PIC-02: anything not exactly local:<folder>/<32 lowercase hex> is not a local reference.
    public void IsLocal_Malformed_ReturnsFalse(string? reference)
        => Assert.False(ImageReferenceRules.IsLocal(reference));

    [Theory]
    [InlineData(SongRef, SongRef)]
    [InlineData(ArtistRef, ArtistRef)]
    [InlineData(VenueRef, VenueRef)]
    [InlineData("  " + DeezerUrl + " ", DeezerUrl)]
    [InlineData("local:songs/../../x", null)]
    [InlineData("local:songs/short", null)]
    [InlineData("http://e.com/a.jpg", null)]
    [InlineData("local:venues/../../x", null)]
    [InlineData("local:venues/0123456789ABCDEF0123456789ABCDEF", null)]
    [InlineData("local:venues/0123456789abcdef0123456789abcde", null)]
    [InlineData("local:venues/0123456789abcdef0123456789abcdef0", null)]
    [InlineData("local:people/0123456789abcdef0123456789abcdef", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    // [AC] REQ-PIC-02: a well-formed local reference or image URL is kept (URL trimmed); anything else is stored as null.
    public void Normalize_KeepsValidReferenceOrUrl_AndNullsTheRest(string? value, string? expected)
        => Assert.Equal(expected, ImageReferenceRules.Normalize(value));

    [Theory]
    [InlineData(ImageOwnerKind.Song, "songs")]
    [InlineData(ImageOwnerKind.Artist, "artists")]
    [InlineData(ImageOwnerKind.Venue, "venues")]
    // [AC] REQ-PIC-09: a reference is local:<owner folder>/<id:N>, and the result is a well-formed local reference.
    public void CreateLocal_UsesOwnerFolderAndLowercaseHex(ImageOwnerKind kind, string folder)
    {
        var id = Guid.NewGuid();
        var reference = ImageReferenceRules.CreateLocal(kind, id);

        Assert.Equal("local:" + folder + "/" + id.ToString("N"), reference);
        Assert.True(ImageReferenceRules.IsLocal(reference));
    }

    [Theory]
    [InlineData(SongRef, ImageSize.Thumbnail, "songs", "_t.jpg")]
    [InlineData(ArtistRef, ImageSize.Large, "artists", "_l.jpg")]
    [InlineData(VenueRef, ImageSize.Thumbnail, "venues", "_t.jpg")]
    [InlineData(VenueRef, ImageSize.Large, "venues", "_l.jpg")]
    // [AC] REQ-PIC-03: a local reference shows the thumbnail or large file in the folder of its owner.
    public void ToDisplaySource_LocalReference_IsFileInOwnerFolder(string reference, ImageSize size, string folder, string suffix)
        => Assert.Equal(
            Path.Combine(Root, folder, SongName + suffix),
            ImageReferenceRules.ToDisplaySource(reference, size, Root));

    [Theory]
    [InlineData(ImageSize.Thumbnail)]
    [InlineData(ImageSize.Large)]
    // [AC] REQ-PIC-03: any other image URL is unchanged for both sizes.
    public void ToDisplaySource_OtherUrl_IsUnchanged(ImageSize size)
        => Assert.Equal("https://e.com/pic.jpg", ImageReferenceRules.ToDisplaySource("https://e.com/pic.jpg", size, Root));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("local:songs/../../x")]
    [InlineData("local:songs/short")]
    [InlineData("http://e.com/a.jpg")]
    // [AC] REQ-PIC-03: null or invalid gives null.
    public void ToDisplaySource_NullOrInvalid_ReturnsNull(string? reference)
        => Assert.Null(ImageReferenceRules.ToDisplaySource(reference, ImageSize.Large, Root));

    [Theory]
    [InlineData(SongRef, "songs")]
    [InlineData(VenueRef, "venues")]
    // [AC] REQ-PIC-03: both file paths of a local reference are derived from the images root, in the folder of its owner.
    public void TryGetLocalFiles_WellFormed_ReturnsBothPaths(string reference, string folder)
    {
        var ok = ImageReferenceRules.TryGetLocalFiles(reference, Root, out var thumbnail, out var large);

        Assert.True(ok);
        Assert.Equal(Path.Combine(Root, folder, SongName + "_t.jpg"), thumbnail);
        Assert.Equal(Path.Combine(Root, folder, SongName + "_l.jpg"), large);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("https://e.com/a.jpg")]
    [InlineData("local:songs/../../x")]
    [InlineData("local:covers/0123456789abcdef0123456789abcdef")]
    // [AC] REQ-PIC-02: no path is produced for anything but a well-formed local reference (no path traversal).
    public void TryGetLocalFiles_NotLocal_ReturnsFalseAndEmptyPaths(string? reference)
    {
        var ok = ImageReferenceRules.TryGetLocalFiles(reference, Root, out var thumbnail, out var large);

        Assert.False(ok);
        Assert.Equal(string.Empty, thumbnail);
        Assert.Equal(string.Empty, large);
    }

    [Fact]
    // [AC] REQ-VEN-03: the image store can read the list of valid folders (songs, artists, venues).
    public void Folders_ContainsSongsArtistsAndVenues()
        => Assert.Equal(new[] { "songs", "artists", "venues" }, ImageReferenceRules.Folders);
}
