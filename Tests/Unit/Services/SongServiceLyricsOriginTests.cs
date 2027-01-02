using MyVocaList.Contracts.DTOs;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Resolution;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

/// <summary>
/// Where stored lyrics came from (REQ-SLD-18, 26, 27): the origin is decided by the service on Save, in add mode
/// from the held pick's lookup and in edit mode from the lyrics stored at that moment. Same fixture as
/// <c>SongServiceSaveFromFormTests</c>: Moq repositories, <c>PassthroughUnitOfWork.Over</c>, no database.
/// </summary>
public class SongServiceLyricsOriginTests
{
    private readonly Mock<ISongRepository> _songRepoMock = new();
    private readonly Mock<ICatalogRepository> _catalogRepoMock = new();
    private readonly Mock<IArtistRepository> _artistRepoMock = new();
    private readonly Mock<ISongKaraokeUrlRepository> _urlRepoMock = new();
    private readonly Mock<ISongKaraokeUrlService> _urlServiceMock = new();
    private readonly Mock<IArtistService> _artistServiceMock = new();
    private readonly Mock<IArtistResolutionService> _artistResolutionMock = new();
    private readonly Mock<ISongResolutionService> _songResolutionMock = new();
    private readonly Mock<ILogger<SongService>> _loggerMock = new();

    private const int StoredArtistId = 7;
    private const int StoredSongId = 50;
    private const int SavedSongIdValue = 99;


    public SongServiceLyricsOriginTests()
    {
        _artistServiceMock
            .Setup(a => a.ValidateNameInput(It.IsAny<string>()))
            .Returns((true, string.Empty));
        _artistServiceMock
            .Setup(a => a.CreateArtistAsync(
                It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string name, string? _, string? __, CancellationToken ___) =>
                (true, string.Empty, (Artist?)new Artist { Id = 12, Name = name }));

        _artistResolutionMock
            .Setup(r => r.ResolveAsync(It.IsAny<ArtistCandidate>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArtistResolution(ResolutionKind.NoMatch, null, []));
        _songResolutionMock
            .Setup(r => r.ResolveAsync(It.IsAny<SongCandidate>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SongResolution(ResolutionKind.NoMatch, null, []));

        _artistRepoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => new Artist { Id = id, Name = $"Stored artist {id}" });

        _songRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Song>(), It.IsAny<CancellationToken>()))
            .Callback<Song, CancellationToken>((song, _) =>
            {
                song.Id = SavedSongIdValue;
                AddedSong = song;
            })
            .Returns(Task.CompletedTask);
    }

    private Song? AddedSong { get; set; }

    private SongService CreateSut() => new(
        _songRepoMock.Object,
        _artistRepoMock.Object,
        _urlRepoMock.Object,
        _urlServiceMock.Object,
        PassthroughUnitOfWork.Over(
            _songRepoMock, _artistRepoMock, _urlRepoMock, _urlServiceMock, _catalogRepoMock.Object, _artistServiceMock,
            _artistResolutionMock.Object, _songResolutionMock),
        _loggerMock.Object);

    private static SongFormSaveRequest Request(
        int? songId = null,
        int? artistId = StoredArtistId,
        string? lyrics = null,
        LyricsLookupResult? pickLookup = null)
        => new(
            songId, "Don't Cry", Lyrics: lyrics,
            artistId, "Guns N' Roses", null, null,
            PendingUrls: [],
            new ArtistDecision.None(),
            SongDecision.None,
            PickLyricsLookup: pickLookup);

    // The song the edit form opens: stored with its lyrics and origin; not a Deezer song unless asked.
    private Song SetupStoredSong(string? lyrics, LyricsOrigin? origin = null)
    {
        var stored = new Song
        {
            Id = StoredSongId,
            ArtistId = StoredArtistId,
            Title = "Old title",
            Lyrics = lyrics,
            LyricsOrigin = origin,

            OriginalArtist = new Artist { Id = StoredArtistId, Name = "Stored artist 7" }
        };
        _songRepoMock
            .Setup(r => r.GetByIdAsync(StoredSongId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(stored);
        return stored;
    }

    [Fact]
    // [AC] REQ-SLD-26: add mode, saved lyrics equal to the Found text of the held pick's lookup give origin lyrics source.
    public async Task SaveFromForm_AddLyricsEqualThePickLookup_OriginLyricsSource()
    {
        var outcome = await CreateSut().SaveFromFormAsync(
            Request(lyrics: "La la la", pickLookup: LyricsLookupResult.Found("La la la")));

        Assert.Equal(SongFormSaveKind.Saved, outcome.Kind);
        Assert.Equal("La la la", AddedSong!.Lyrics);
        Assert.Equal(LyricsOrigin.LyricsSource, AddedSong!.LyricsOrigin);
    }

    [Fact]
    // [AC] REQ-SLD-27: edit mode, saved lyrics differ from the stored ones give origin user.
    public async Task SaveFromForm_EditLyricsChanged_OriginUser()
    {
        var stored = SetupStoredSong("Old lyrics", LyricsOrigin.LyricsSource);

        var outcome = await CreateSut().SaveFromFormAsync(Request(songId: StoredSongId, lyrics: "New lyrics"));

        Assert.Equal(SongFormSaveKind.Saved, outcome.Kind);
        Assert.Equal("New lyrics", stored.Lyrics);
        Assert.Equal(LyricsOrigin.User, stored.LyricsOrigin);
    }
}
