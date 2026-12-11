using MyVocaList.Contracts.DTOs;
using MyVocaList.Domain.Constants;
using MyVocaList.Domain.Resolution;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

/// <summary>
/// Level A tests for REQ-WIKI-07: a successful song Save that creates an artist or gives a song its artist
/// enqueues the artist photo lookup, which never fails the Save.
/// </summary>
public class SongServiceSaveFromFormArtistProfileTests
{
    private const int NewArtistId = 12;
    private const int StoredArtistId = 5;
    private const int OtherArtistId = 7;
    private const int StoredSongId = 99;

    private readonly Mock<ISongRepository> _songRepoMock = new();
    private readonly Mock<ICatalogRepository> _catalogRepoMock = new();
    private readonly Mock<IArtistRepository> _artistRepoMock = new();
    private readonly Mock<ISongKaraokeUrlRepository> _urlRepoMock = new();
    private readonly Mock<ISongKaraokeUrlService> _urlServiceMock = new();
    private readonly Mock<IArtistService> _artistServiceMock = new();
    private readonly Mock<IArtistResolutionService> _artistResolutionMock = new();
    private readonly Mock<ISongResolutionService> _songResolutionMock = new();
    private readonly FakeArtistPhotoLookupQueue _queue = new();
    private readonly Mock<ILogger<SongService>> _loggerMock = new();

    private string? CreatedExternalId { get; set; }
    private string? CreatedExternalProvider { get; set; }
    private ArtistCandidate? ResolvedCandidate { get; set; }

    public SongServiceSaveFromFormArtistProfileTests()
    {
        _artistServiceMock.Setup(a => a.ValidateNameInput(It.IsAny<string>())).Returns((true, string.Empty));
        _artistServiceMock
            .Setup(a => a.CreateArtistAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string name, string? externalId, string? provider, CancellationToken _) =>
            {
                CreatedExternalId = externalId;
                CreatedExternalProvider = provider;
                return (true, string.Empty, (Artist?)new Artist { Id = NewArtistId, Name = name, ExternalId = externalId, ExternalProvider = provider });
            });

        _artistResolutionMock
            .Setup(r => r.ResolveAsync(It.IsAny<ArtistCandidate>(), It.IsAny<CancellationToken>()))
            .Callback<ArtistCandidate, CancellationToken>((c, _) => ResolvedCandidate = c)
            .ReturnsAsync(new ArtistResolution(ResolutionKind.NoMatch, null, []));
        _songResolutionMock
            .Setup(r => r.ResolveAsync(It.IsAny<SongCandidate>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SongResolution(ResolutionKind.NoMatch, null, []));

        _artistRepoMock.Setup(r => r.GetByIdAsync(StoredArtistId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Artist { Id = StoredArtistId, Name = "Queen" });

        _songRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Song>(), It.IsAny<CancellationToken>()))
            .Callback<Song, CancellationToken>((song, _) => song.Id = 99)
            .Returns(Task.CompletedTask);
    }

    private SongService CreateSut(IArtistPhotoLookupQueue? queue = null) => new(
        _songRepoMock.Object, _artistRepoMock.Object, _urlRepoMock.Object, _urlServiceMock.Object,
        PassthroughUnitOfWork.Over(
            _songRepoMock, _artistRepoMock, _urlRepoMock, _urlServiceMock, _catalogRepoMock.Object, _artistServiceMock,
            _artistResolutionMock.Object, _songResolutionMock, queue ?? _queue),
        _loggerMock.Object);

    private static SongFormSaveRequest PickRequest()
        => new(
            SongId: null, "Bohemian Rhapsody", Lyrics: null,
            ArtistId: null, ArtistText: "Queen", ExternalProvider: ProviderNames.MusicBrainz, ExternalId: "rec-1",
            PendingUrls: [], new ArtistDecision.None(), SongDecision.None);

    // [AC] REQ-WIKI-01: an artist created by a song Save is resolved by name only and stored with no external identity
    [Fact]
    public async Task SaveFromForm_NewArtistFromPick_CreatesArtistWithoutExternalId()
    {
        var outcome = await CreateSut().SaveFromFormAsync(PickRequest());

        Assert.Equal(SongFormSaveKind.Saved, outcome.Kind);
        Assert.Null(ResolvedCandidate!.ExternalId);
        Assert.Null(ResolvedCandidate.ExternalProvider);
        Assert.Null(CreatedExternalId);
        Assert.Null(CreatedExternalProvider);
    }

    // [AC] REQ-WIKI-07: a Save that creates the artist enqueues its photo lookup
    [Fact]
    public async Task SaveFromForm_NewArtist_Enqueues()
    {
        var outcome = await CreateSut().SaveFromFormAsync(PickRequest());

        Assert.Equal(SongFormSaveKind.Saved, outcome.Kind);
        Assert.Equal([NewArtistId], _queue.ArtistIds);
    }

    // [AC] REQ-WIKI-07: a Save that gives a new song an existing artist enqueues that artist
    [Fact]
    public async Task SaveFromForm_ExistingArtistOnNewSong_Enqueues()
    {
        var outcome = await CreateSut().SaveFromFormAsync(PickRequest() with { ArtistId = StoredArtistId });

        Assert.Equal(SongFormSaveKind.Saved, outcome.Kind);
        Assert.Equal([StoredArtistId], _queue.ArtistIds);
    }

    // [AC] REQ-WIKI-07: an edit that gives the song another artist enqueues that artist
    [Fact]
    public async Task SaveFromForm_EditChangesArtist_Enqueues()
    {
        SetupStoredSong();

        var outcome = await CreateSut().SaveFromFormAsync(EditRequest(OtherArtistId));

        Assert.Equal(SongFormSaveKind.Saved, outcome.Kind);
        Assert.Equal([OtherArtistId], _queue.ArtistIds);
    }

    // [AC] REQ-WIKI-07: an edit that creates the artist enqueues the created artist
    [Fact]
    public async Task SaveFromForm_EditCreatesArtist_Enqueues()
    {
        SetupStoredSong();

        var outcome = await CreateSut().SaveFromFormAsync(EditRequest(artistId: null));

        Assert.Equal(SongFormSaveKind.Saved, outcome.Kind);
        Assert.Equal([NewArtistId], _queue.ArtistIds);
    }

    // [AC] REQ-WIKI-07: an edit that keeps the artist enqueues nothing
    [Fact]
    public async Task SaveFromForm_EditSameArtist_DoesNotEnqueue()
    {
        SetupStoredSong();

        var outcome = await CreateSut().SaveFromFormAsync(EditRequest(StoredArtistId));

        Assert.Equal(SongFormSaveKind.Saved, outcome.Kind);
        Assert.Empty(_queue.ArtistIds);
    }

    // [AC] REQ-WIKI-07: a refused Save (add or edit) enqueues nothing
    [Theory]
    [InlineData(null)]
    [InlineData(StoredSongId)]
    public async Task SaveFromForm_Failed_DoesNotEnqueue(int? songId)
    {
        SetupStoredSong();
        _songRepoMock
            .Setup(r => r.FindIdByTitleForArtistAsync(OtherArtistId, It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _songRepoMock
            .Setup(r => r.ExistsByTitleForArtistAsync(OtherArtistId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var outcome = await CreateSut().SaveFromFormAsync(
            EditRequest(OtherArtistId) with { SongId = songId, SongDecision = SongDecision.SaveAsNewSong });

        Assert.Equal(SongFormSaveKind.Failed, outcome.Kind);
        Assert.Empty(_queue.ArtistIds);
    }

    // [AC] REQ-WIKI-07: a failure to enqueue never blocks the Save
    [Fact]
    public async Task SaveFromForm_EnqueueThrows_StillSaved()
    {
        var queue = new Mock<IArtistPhotoLookupQueue>();
        queue.Setup(q => q.Enqueue(It.IsAny<int>())).Throws(new InvalidOperationException("boom"));

        var outcome = await CreateSut(queue.Object).SaveFromFormAsync(PickRequest());

        Assert.Equal(SongFormSaveKind.Saved, outcome.Kind);
        queue.Verify(q => q.Enqueue(NewArtistId), Times.Once);
    }

    private static SongFormSaveRequest EditRequest(int? artistId)
        => PickRequest() with { SongId = StoredSongId, ArtistId = artistId };

    private void SetupStoredSong()
    {
        _songRepoMock.Setup(r => r.GetByIdAsync(StoredSongId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new Song { Id = StoredSongId, ArtistId = StoredArtistId, Title = "Bohemian Rhapsody" });
        _artistRepoMock.Setup(r => r.GetByIdAsync(OtherArtistId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Artist { Id = OtherArtistId, Name = "Queen II" });
    }
}
