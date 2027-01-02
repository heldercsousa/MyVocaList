using Microsoft.Extensions.Logging.Abstractions;
using MyVocaList.Domain.Rules;

namespace MyVocaList.Tests.Unit.Services;

public class ImageStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "ImageStoreTests-" + Guid.NewGuid().ToString("N"));
    private readonly FakeProcessor _processor = new();

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    private ImageStore CreateSut() => new(new ImageStoreOptions(_root), _processor, NullLogger<ImageStore>.Instance);

    private static MemoryStream Photo(int bytes = 1000) => new(new byte[bytes]);

    private string FilePath(string folder, string name, string suffix) => Path.Combine(_root, folder, name + suffix);

    private string Touch(string folder, string name, string suffix, TimeSpan age)
    {
        var path = FilePath(folder, name, suffix);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, [1, 2, 3]);
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow - age);
        return path;
    }

    private static string NameOf(string reference) => reference[(reference.LastIndexOf('/') + 1)..];

    [Theory]
    // [AC] REQ-PIC-09, REQ-VEN-02: each owner's picture is two files in its own folder, referenced as a well-formed local reference.
    [InlineData(ImageOwnerKind.Song, "songs")]
    [InlineData(ImageOwnerKind.Artist, "artists")]
    [InlineData(ImageOwnerKind.Venue, "venues")]
    public async Task ImportAsync_WritesBothFilesInOwnerFolder(ImageOwnerKind kind, string folder)
    {
        var (success, message, reference) = await CreateSut().ImportAsync(Photo(), kind);

        Assert.True(success);
        Assert.Equal(string.Empty, message);
        Assert.NotNull(reference);
        Assert.Matches($"^local:{folder}/[0-9a-f]{{32}}$", reference);
        Assert.True(ImageReferenceRules.IsLocal(reference));
        Assert.True(File.Exists(FilePath(folder, NameOf(reference), "_t.jpg")));
        Assert.True(File.Exists(FilePath(folder, NameOf(reference), "_l.jpg")));
        Assert.Empty(Directory.EnumerateFiles(Path.Combine(_root, folder), "*.tmp"));
        // [AC] REQ-VEN-02: a venue picture is cropped, never fitted.
        if (kind == ImageOwnerKind.Venue)
            Assert.Empty(_processor.FitSides);
    }

    [Theory]
    // [AC] REQ-IMGH-02: a song or artist picture's large file fits within 512 px with its aspect ratio, not cropped.
    [InlineData(ImageOwnerKind.Song)]
    [InlineData(ImageOwnerKind.Artist)]
    public async Task ImportAsync_SongOrArtist_FitsTheLargeFileInsteadOfCropping(ImageOwnerKind kind)
    {
        await CreateSut().ImportAsync(Photo(), kind);

        Assert.Equal([512], _processor.FitSides);
    }

    [Fact]
    // [AC] REQ-PIC-10: a photo over 25 MB is refused, nothing is written and the processor is never called.
    public async Task ImportAsync_OverLimit_FailsWithMessageAndWritesNothing()
    {
        var (success, message, reference) = await CreateSut().ImportAsync(
            Photo((int)ImageStore.MaxSourceBytes + 1), ImageOwnerKind.Song);

        Assert.False(success);
        Assert.Equal("Could not use this picture.", message);
        Assert.Null(reference);
        Assert.Empty(_processor.Calls);
        Assert.False(Directory.Exists(_root) && Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories).Any());
    }

    [Theory]
    // [AC] REQ-PIC-10, REQ-VEN-02: when the processor cannot decode the photo no file is kept and the failure message is returned.
    [InlineData(ImageOwnerKind.Song)]
    [InlineData(ImageOwnerKind.Venue)]
    public async Task ImportAsync_ProcessorThrows_FailsWithMessageAndLeavesNoFile(ImageOwnerKind kind)
    {
        _processor.ThrowOnCall = true;

        var (success, message, reference) = await CreateSut().ImportAsync(Photo(), kind);

        Assert.False(success);
        Assert.Equal("Could not use this picture.", message);
        Assert.Null(reference);
        Assert.False(Directory.Exists(_root) && Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories).Any());
    }

    [Fact]
    // [AC] REQ-PIC-10: when the second size fails, the file already written for the first is removed.
    public async Task ImportAsync_LargeSizeFails_RemovesEverythingWritten()
    {
        _processor.ThrowOnCallNumber = 2;

        var (success, _, _) = await CreateSut().ImportAsync(Photo(), ImageOwnerKind.Song);

        Assert.False(success);
        Assert.False(Directory.Exists(_root) && Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories).Any());
    }

    [Fact]
    // [AC] REQ-PIC-10: an unreadable source stream is a failure, not an exception.
    public async Task ImportAsync_UnreadableStream_Fails()
    {
        var (success, message, _) = await CreateSut().ImportAsync(new ThrowingStream(), ImageOwnerKind.Song);

        Assert.False(success);
        Assert.Equal("Could not use this picture.", message);
    }

    [Fact]
    // [AC] REQ-PIC-03, REQ-VEN-02: the store resolves display sources against its own root, in each owner's folder.
    public void ResolveDisplaySource_Local_UsesStoreRoot()
    {
        var reference = "local:songs/0123456789abcdef0123456789abcdef";

        Assert.Equal(
            Path.Combine(_root, "songs", "0123456789abcdef0123456789abcdef_l.jpg"),
            CreateSut().ResolveDisplaySource(reference, ImageSize.Large));
        Assert.Null(CreateSut().ResolveDisplaySource(null, ImageSize.Large));

        const string venue = "local:venues/0123456789abcdef0123456789abcdef";
        Assert.Equal(
            Path.Combine(_root, "venues", "0123456789abcdef0123456789abcdef_t.jpg"),
            CreateSut().ResolveDisplaySource(venue, ImageSize.Thumbnail));
        Assert.Equal(
            Path.Combine(_root, "venues", "0123456789abcdef0123456789abcdef_l.jpg"),
            CreateSut().ResolveDisplaySource(venue, ImageSize.Large));
    }

    [Theory]
    // [AC] REQ-PIC-11, REQ-VEN-04: files of a referenced picture are kept, whatever their age.
    [InlineData("artists")]
    [InlineData("venues")]
    public async Task DeleteUnreferencedAsync_LiveReference_KeepsBothFiles(string folder)
    {
        const string name = "0123456789abcdef0123456789abcdef";
        var thumb = Touch(folder, name, "_t.jpg", TimeSpan.FromDays(30));
        var large = Touch(folder, name, "_l.jpg", TimeSpan.FromDays(30));

        var deleted = await CreateSut().DeleteUnreferencedAsync(["local:" + folder + "/" + name], TimeSpan.FromHours(24));

        Assert.Equal(0, deleted);
        Assert.True(File.Exists(thumb));
        Assert.True(File.Exists(large));
    }

    [Theory]
    // [AC] REQ-PIC-11, REQ-VEN-04: an unreferenced file younger than the minimum age is never deleted.
    [InlineData("songs")]
    [InlineData("venues")]
    public async Task DeleteUnreferencedAsync_YoungOrphan_IsKept(string folder)
    {
        var thumb = Touch(folder, "fedcba9876543210fedcba9876543210", "_t.jpg", TimeSpan.FromHours(1));

        var deleted = await CreateSut().DeleteUnreferencedAsync([], TimeSpan.FromHours(24));

        Assert.Equal(0, deleted);
        Assert.True(File.Exists(thumb));
    }

    [Fact]
    // [AC] REQ-PIC-11, REQ-VEN-04: live files survive while orphans next to them are deleted, in every folder.
    public async Task DeleteUnreferencedAsync_MixedFiles_DeletesOnlyOldOrphans()
    {
        const string live = "11111111111111111111111111111111";
        const string orphan = "22222222222222222222222222222222";
        var liveFile = Touch("songs", live, "_t.jpg", TimeSpan.FromDays(3));
        var liveVenue = Touch("venues", live, "_l.jpg", TimeSpan.FromDays(3));
        var orphanSong = Touch("songs", orphan, "_l.jpg", TimeSpan.FromDays(3));
        var orphanArtist = Touch("artists", orphan, "_t.jpg", TimeSpan.FromDays(3));
        var orphanVenue = Touch("venues", orphan, "_t.jpg", TimeSpan.FromDays(3));
        var leftover = Touch("songs", orphan, "_t.jpg.tmp", TimeSpan.FromDays(3));

        var deleted = await CreateSut().DeleteUnreferencedAsync(
            ["local:songs/" + live, "local:venues/" + live, "https://e.com/x.jpg"], TimeSpan.FromHours(24));

        Assert.Equal(4, deleted);
        Assert.True(File.Exists(liveFile));
        Assert.True(File.Exists(liveVenue));
        Assert.False(File.Exists(orphanSong));
        Assert.False(File.Exists(orphanArtist));
        Assert.False(File.Exists(orphanVenue));
        Assert.False(File.Exists(leftover));
    }

    [Fact]
    // [AC] REQ-PIC-11: a missing images folder is not an error.
    public async Task DeleteUnreferencedAsync_MissingFolders_ReturnsZero()
        => Assert.Equal(0, await CreateSut().DeleteUnreferencedAsync([], TimeSpan.FromHours(24)));

    private sealed class FakeProcessor : IImageProcessor
    {
        public List<(int Side, float Quality)> Calls { get; } = [];
        public bool ThrowOnCall { get; set; }
        public int ThrowOnCallNumber { get; set; }

        public List<int> FitSides { get; } = [];

        public byte[] FitJpeg(byte[] source, int maxSidePixels, float quality)
        {
            var result = CropSquareJpeg(source, maxSidePixels, quality);
            FitSides.Add(maxSidePixels);
            return result;
        }

        public byte[] CropSquareJpeg(byte[] source, int maxSidePixels, float quality)
        {
            if (ThrowOnCall || ThrowOnCallNumber == Calls.Count + 1)
                throw new InvalidOperationException("cannot decode");
            Calls.Add((maxSidePixels, quality));
            return [0xFF, 0xD8, 0xFF, (byte)(maxSidePixels / 4)];
        }
    }

    private sealed class ThrowingStream : MemoryStream
    {
        public override int Read(byte[] buffer, int offset, int count) => throw new IOException("boom");
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            => throw new IOException("boom");
    }
}
