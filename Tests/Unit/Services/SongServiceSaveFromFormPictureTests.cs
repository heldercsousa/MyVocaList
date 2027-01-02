using MyVocaList.Domain.Resolution;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

/// <summary>
/// Level A tests for the add-mode song picture reference of <c>ISongService.SaveFromFormAsync</c> (REQ-PIC-02, 21).
/// Same Moq harness as the other SaveFromForm unit files; the real-stack file covers the rest.
/// </summary>
public class SongServiceSaveFromFormPictureTests
{
    private const string LocalSongImage = "local:songs/0123456789abcdef0123456789abcdef";
    private const int NewArtistId = 12;

    private readonly Mock<ISongRepository> _songRepoMock = new();
    private readonly Mock<ICatalogRepository> _catalogRepoMock = new();
    private readonly Mock<IArtistRepository> _artistRepoMock = new();
    private readonly Mock<ISongKaraokeUrlRepository> _urlRepoMock = new();
    private readonly Mock<ISongKaraokeUrlService> _urlServiceMock = new();
    private readonly Mock<IArtistService> _artistServiceMock = new();
    private readonly Mock<IArtistResolutionService> _artistResolutionMock = new();
    private readonly Mock<ISongResolutionService> _songResolutionMock = new();
    private readonly Mock<ILogger<SongService>> _loggerMock = new();

    private Song? AddedSong { get; set; }

    public SongServiceSaveFromFormPictureTests()
    {
        _artistServiceMock
            .Setup(a => a.ValidateNameInput(It.IsAny<string>()))
            .Returns((true, string.Empty));
        _artistServiceMock
            .Setup(a => a.CreateArtistAsync(
                It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string name, string? _, string? __, CancellationToken ___) =>
                (true, string.Empty, (Artist?)new Artist { Id = NewArtistId, Name = name }));

        _artistResolutionMock
            .Setup(r => r.ResolveAsync(It.IsAny<ArtistCandidate>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArtistResolution(ResolutionKind.NoMatch, null, []));
        _songResolutionMock
            .Setup(r => r.ResolveAsync(It.IsAny<SongCandidate>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SongResolution(ResolutionKind.NoMatch, null, []));

        _songRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Song>(), It.IsAny<CancellationToken>()))
            .Callback<Song, CancellationToken>((song, _) =>
            {
                song.Id = 99;
                AddedSong = song;
            })
            .Returns(Task.CompletedTask);
    }

    private SongService CreateSut() => new(
        _songRepoMock.Object,
        _artistRepoMock.Object,
        _urlRepoMock.Object,
        _urlServiceMock.Object,
        PassthroughUnitOfWork.Over(
            _songRepoMock, _artistRepoMock, _urlRepoMock, _urlServiceMock, _catalogRepoMock.Object, _artistServiceMock,
            _artistResolutionMock.Object, _songResolutionMock),
        _loggerMock.Object);

    private static SongFormSaveRequest NewRequest(string? imageUrl)
        => new(
            null, "Don't Cry", Lyrics: null,
            null, "Guns N' Roses", ExternalProvider: null, ExternalId: null,
            PendingUrls: [],
            new ArtistDecision.None(),
            SongDecision.None,
            imageUrl,
            null,
            false);

    [Theory]
    // [AC] REQ-PIC-21: add mode stores a well-formed local song reference as given; REQ-PIC-02: a malformed one is stored as null
    [InlineData(LocalSongImage, LocalSongImage)]
    [InlineData("local:songs/../../x", null)]
    [InlineData("local:songs/0123456789ABCDEF0123456789ABCDEF", null)]
    [InlineData("local:videos/0123456789abcdef0123456789abcdef", null)]
    [InlineData("file:///data/x.jpg", null)]
    public async Task SaveFromForm_AddLocalSongReference_StoredAsGivenOrNull(string reference, string? expected)
    {
        var outcome = await CreateSut().SaveFromFormAsync(NewRequest(reference));

        Assert.Equal(SongFormSaveKind.Saved, outcome.Kind);
        Assert.Equal(expected, AddedSong!.ImageUrl);
    }
}
