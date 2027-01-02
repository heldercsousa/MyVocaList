using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

public class SongServiceTests
{
    private readonly Mock<ISongRepository> _songRepoMock = new();
    private readonly Mock<ICatalogRepository> _catalogRepoMock = new();
    private readonly Mock<IArtistRepository> _artistRepoMock = new();
    private readonly Mock<ISongKaraokeUrlRepository> _urlRepoMock = new();
    private readonly Mock<ISongKaraokeUrlService> _urlServiceMock = new();
    private readonly Mock<ILogger<SongService>> _loggerMock = new();

    // The service now takes IUnitOfWork; PassthroughUnitOfWork runs each wrapped body inline
    // against these same mocks, so every existing assertion keeps its original meaning
    // (`plan.md` Task 2.2 Step 1).
    private SongService CreateSut() => new(
        _songRepoMock.Object,
        _artistRepoMock.Object,
        _urlRepoMock.Object,
        _urlServiceMock.Object,
        PassthroughUnitOfWork.Over(
            _songRepoMock, _artistRepoMock, _urlRepoMock, _urlServiceMock, _catalogRepoMock.Object),
        _loggerMock.Object);

    // ── ValidateTitleInput ────────────────────────────────────────────────

    public static TheoryData<string, bool, string?> TitleBoundaries => new()
    {
        { string.Empty, false, null },
        { "   ", false, null },
        { "Bohemian Rhapsody", true, null },
        { new string('x', 250), true, null },
        { new string('x', 251), false, "Title is too long. Maximum 250 characters." },
    };

    [Theory]
    // [AC] AC-STL-01: blank titles are rejected; 250 chars is valid; 251 chars is rejected with the 250 message
    [MemberData(nameof(TitleBoundaries))]
    public void ValidateTitleInput_Boundaries(string title, bool expectedValid, string? expectedMessage)
    {
        var sut = CreateSut();

        var (isValid, message) = sut.ValidateTitleInput(title);

        Assert.Equal(expectedValid, isValid);
        if (!expectedValid) Assert.NotEmpty(message);
        if (expectedMessage is not null) Assert.Equal(expectedMessage, message);
    }

    // ── GetCharacterCounterInfo ───────────────────────────────────────────

    [Theory]
    // [AC] AC-STL-02 / Counter threshold alignment: the counter reports an error only where ValidateTitleInput rejects the length
    [InlineData(250, "250/250", false)]
    [InlineData(251, null, true)]
    public void GetCharacterCounterInfo_Boundaries(int length, string? expectedText, bool expectedError)
    {
        var sut = CreateSut();

        var (text, _, isError) = sut.GetCharacterCounterInfo(length);

        if (expectedText is not null) Assert.Equal(expectedText, text);
        Assert.Equal(expectedError, isError);
    }

    // ── UpdateSongAsync ───────────────────────────────────────────────────

    [Fact]
    public async Task UpdateSongAsync_SongNotFound_ReturnsFalse()
    {
        _songRepoMock.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
                     .ReturnsAsync((Song)null);
        var sut = CreateSut();

        var (success, message) = await sut.UpdateSongAsync(99, "New Title", null);

        Assert.False(success);
        Assert.NotEmpty(message);
    }

    // ── UpdateSongAsync — identity-aware uniqueness, external identity (SFT 3.2a) ──

    private void SetupStoredSong(Song song)
    {
        _songRepoMock.Setup(r => r.GetByIdAsync(song.Id, It.IsAny<CancellationToken>()))
                     .ReturnsAsync(song);
        _songRepoMock.Setup(r => r.UpdateAsync(It.IsAny<Song>(), It.IsAny<CancellationToken>()))
                     .Returns(Task.CompletedTask);
    }

    [Fact]
    // [AC] REQ-RMV-06: a case-only rename of the song's own title is not a duplicate; the identity lookup excludes
    // the song itself, so the stored row never collides with itself.
    public async Task UpdateSongAsync_CaseOnlyRenameOfOwnTitle_SucceedsBecauseTheSongIsExcluded()
    {
        var song = new Song { Id = 1, ArtistId = 1, Title = "Creep" };
        SetupStoredSong(song);
        _songRepoMock.Setup(r => r.FindIdByTitleForArtistAsync(1, "CREEP", 1, It.IsAny<CancellationToken>()))
                     .ReturnsAsync((int?)null);
        var sut = CreateSut();

        var (success, message) = await sut.UpdateSongAsync(1, "CREEP", null);

        Assert.True(success, message);
        Assert.Equal("CREEP", song.Title);
        _songRepoMock.Verify(r => r.FindIdByTitleForArtistAsync(1, "CREEP", 1, It.IsAny<CancellationToken>()), Times.Once);
    }

    private SongService CreateSutWithArtistService(Mock<IArtistService> artistServiceMock) => new(
        _songRepoMock.Object,
        _artistRepoMock.Object,
        _urlRepoMock.Object,
        _urlServiceMock.Object,
        PassthroughUnitOfWork.Over(
            _songRepoMock, _artistRepoMock, _urlRepoMock, _urlServiceMock, _catalogRepoMock.Object, artistServiceMock),
        _loggerMock.Object);

    [Fact]
    // [AC] REQ-SFT-28: a failed artist creation (e.g. the REQ-SFT-52 collated-duplicate refusal)
    // returns its message and the song is not written.
    public async Task UpdateSongAsync_NewArtistCreationFails_ReturnsMessageAndDoesNotWrite()
    {
        var song = new Song { Id = 1, ArtistId = 1, Title = "Creep" };
        SetupStoredSong(song);
        var artistService = new Mock<IArtistService>();
        artistService.Setup(s => s.CreateArtistAsync("Dup", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                     .ReturnsAsync((false, "Artist already exists", (Artist?)null));
        var sut = CreateSutWithArtistService(artistService);

        var (success, message) = await sut.UpdateSongAsync(
            1, "Creep", null, newArtistName: "Dup");

        Assert.False(success);
        Assert.Equal("Artist already exists", message);
        Assert.Equal(1, song.ArtistId);
        _songRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Song>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── GetPagedSongsForListAsync ─────────────────────────────────────────

    [Fact]
    // [AC] REQ-TRIM-01/03: query whitespace (leading/trailing/internal runs) is normalized
    // before being forwarded to the repository.
    public async Task GetPagedSongsForListAsync_QueryWithExtraWhitespace_NormalizesBeforeRepositoryCall()
    {
        var items = new List<SongListItemDto>
        {
            new(1, "Bohemian Rhapsody", 1, "Queen", null, null)
        };
        _songRepoMock.Setup(r => r.GetPagedAsync(1, 20, "my song", It.IsAny<CancellationToken>()))
                     .ReturnsAsync((items.AsEnumerable(), 1));
        var sut = CreateSut();

        var (result, totalCount) = await sut.GetPagedSongsForListAsync(1, 20, " my  song ");

        Assert.Single(result);
        Assert.Equal(1, totalCount);
        _songRepoMock.Verify(r => r.GetPagedAsync(1, 20, "my song", It.IsAny<CancellationToken>()), Times.Once);
    }

    // ── UpdateSongAsync — artist re-link (BUG-067) ────────────────────────

    [Fact]
    // [AC] REQ-ACREATE-16: an unknown artist id is rejected with a message and no write.
    public async Task UpdateSongAsync_UnknownArtistId_ReturnsFalseAndDoesNotWrite()
    {
        var song = new Song { Id = 1, ArtistId = 7, Title = "Title" };
        _songRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
                     .ReturnsAsync(song);
        _artistRepoMock.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
                       .ReturnsAsync((Artist?)null);
        var sut = CreateSut();

        var (success, message) = await sut.UpdateSongAsync(1, "Title", null, artistId: 99);

        Assert.False(success);
        Assert.NotEmpty(message);
        Assert.Equal(7, song.ArtistId);
        _songRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Song>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── GetSongByIdAsync (BUG-024) ────────────────────────────────────────

    [Fact]
    // [AC] BUG-024: edit-mode hydration needs the full entity — GetSongByIdAsync must return
    // the song with its Lyrics and identity intact.
    public async Task GetSongByIdAsync_ExistingId_ReturnsSongWithAllFields()
    {
        var song = new Song
        {
            Id = 1,
            ArtistId = 1,
            Title = "Title",
            Lyrics = "Some lyrics"
        };
        _songRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
                     .ReturnsAsync(song);
        var sut = CreateSut();

        var result = await sut.GetSongByIdAsync(1);

        Assert.NotNull(result);
        Assert.Equal("Some lyrics", result.Lyrics);
    }

    // ── CreateSongWithUrlsAsync (N3 atomic save, AC-6.1/6.2) ─────────────

    private void SetupArtistAndDuplicateCheck(int artistId, bool duplicate = false)
    {
        _artistRepoMock.Setup(r => r.GetByIdAsync(artistId, It.IsAny<CancellationToken>()))
                       .ReturnsAsync(new Artist { Id = artistId, Name = "Artist" });
        _songRepoMock.Setup(r => r.ExistsByTitleForArtistAsync(
                         artistId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                     .ReturnsAsync(duplicate);
        _songRepoMock.Setup(r => r.AddAsync(It.IsAny<Song>(), It.IsAny<CancellationToken>()))
                     .Returns(Task.CompletedTask);
        _urlRepoMock.Setup(r => r.AddAsync(It.IsAny<SongKaraokeUrl>(), It.IsAny<CancellationToken>()))
                    .Returns(Task.CompletedTask);
        _urlServiceMock.Setup(s => s.ExtractVideoId(It.IsAny<string>()))
                       .Returns((string url) => url.Contains("youtube") ? "vid-" + url.GetHashCode().ToString("x") : null);
    }

    [Fact]
    // [AC] AC-6.1: CreateSongWithUrlsAsync creates song and persists all provided URLs
    public async Task CreateSongWithUrlsAsync_ValidSongAndUrls_PersistsBoth()
    {
        SetupArtistAndDuplicateCheck(1);
        var sut = CreateSut();

        var (success, _, song) = await sut.CreateSongWithUrlsAsync(
            1, null, "Bohemian Rhapsody", null, null, null,
            ["https://youtube.com/watch?v=abc12345678", "https://youtube.com/watch?v=def12345678"]);

        Assert.True(success);
        Assert.NotNull(song);
        // Both URLs staged via url repo
        _urlRepoMock.Verify(r => r.AddAsync(It.IsAny<SongKaraokeUrl>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        // [AC] REQ-UOW-10: ISongKaraokeUrlRepository.SaveChangesAsync is retired outright (Phase 4.3)
        // - the single atomic commit moved to IUnitOfWork, and is asserted against a real context by
        // Bug068RegressionTests.CreateSongWithUrls_UrlAddFaults_PersistsNoSongRow.
    }
}
