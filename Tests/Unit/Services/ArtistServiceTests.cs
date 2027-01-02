using MyVocaList.Domain.ReadModels;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

public class ArtistServiceTests
{
    private readonly Mock<IArtistRepository> _artistRepoMock = new();
    private readonly Mock<ISongRepository> _songRepoMock = new();
    private readonly Mock<ICatalogRepository> _catalogRepoMock = new();
    private readonly Mock<ILogger<ArtistService>> _loggerMock = new();

    // The service now takes IUnitOfWork; PassthroughUnitOfWork runs each wrapped body inline
    // against these same mocks, so every existing assertion keeps its original meaning
    // (`plan.md` Task 2.1 Step 5).
    private ArtistService CreateSut() => new(
        _artistRepoMock.Object, _songRepoMock.Object,
        PassthroughUnitOfWork.Over(_artistRepoMock, _songRepoMock, _catalogRepoMock),
        _loggerMock.Object);

    // ── ValidateNameInput ─────────────────────────────────────────────────

    public static TheoryData<string, bool> NameBoundaries => new()
    {
        { string.Empty, false },
        { "   ", false },
        { new string('x', 61), false },
        { "The Beatles", true },
    };

    [Theory]
    [MemberData(nameof(NameBoundaries))]
    public void ValidateNameInput_Boundaries(string name, bool expectedValid)
    {
        var sut = CreateSut();
        var (isValid, message) = sut.ValidateNameInput(name);
        Assert.Equal(expectedValid, isValid);
        if (!expectedValid)
        {
            Assert.NotEmpty(message);
        }
    }

    [Fact]
    public void ValidateNameInput_MaxLength60_ReturnsTrue()
    {
        var sut = CreateSut();
        var name = new string('x', 60);
        var (isValid, _) = sut.ValidateNameInput(name);
        Assert.True(isValid);
    }

    // ── GetCharacterCounterInfo ───────────────────────────────────────────

    // [AC] Counter threshold alignment (Form Validation Standard): the counter reports an error only when ValidateNameInput rejects the same length (60 valid, 61 rejected).
    [Theory]
    [InlineData(60, false)]
    [InlineData(61, true)]
    public void GetCharacterCounterInfo_MatchesTheValidatorLimit(int length, bool expectedError)
    {
        var sut = CreateSut();

        var (_, _, isError) = sut.GetCharacterCounterInfo(length);

        Assert.Equal(expectedError, isError);
    }

    // ── CreateArtistAsync ─────────────────────────────────────────────────

    [Fact]
    public async Task CreateArtistAsync_NameTooLong_ReturnsFalse()
    {
        var sut = CreateSut();
        var name = new string('x', 61);

        var (success, message, artist) = await sut.CreateArtistAsync(name);

        Assert.False(success);
        Assert.NotEmpty(message);
        Assert.Null(artist);
        _artistRepoMock.Verify(r => r.AddAsync(It.IsAny<Artist>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    // [AC] REQ-FORMUX-07: creating an artist with a remote suggestion pick persists ExternalId/ExternalProvider.
    public async Task CreateArtistAsync_WithExternalIdentity_PersistsBothFields()
    {
        _artistRepoMock.Setup(r => r.ExistsByNameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                       .ReturnsAsync(false);
        Artist captured = null;
        _artistRepoMock.Setup(r => r.AddAsync(It.IsAny<Artist>(), It.IsAny<CancellationToken>()))
                       .Callback<Artist, CancellationToken>((a, _) => captured = a)
                       .Returns(Task.CompletedTask);
        var sut = CreateSut();

        var (success, _, _) = await sut.CreateArtistAsync("Black Sabbath", "mbid-123", "MusicBrainz");

        Assert.True(success);
        Assert.NotNull(captured);
        Assert.Equal("mbid-123", captured.ExternalId);
        Assert.Equal("MusicBrainz", captured.ExternalProvider);
    }

    // ── UpdateArtistAsync ─────────────────────────────────────────────────

    [Fact]
    public async Task UpdateArtistAsync_ArtistNotFound_ReturnsFalse()
    {
        _artistRepoMock.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
                       .ReturnsAsync((Artist)null);
        var sut = CreateSut();

        var (success, message) = await sut.UpdateArtistAsync(99, "New Name");

        Assert.False(success);
        Assert.NotEmpty(message);
    }

    [Fact]
    public async Task UpdateArtistAsync_DuplicateNameExcludingSelf_ReturnsFalse()
    {
        var existing = new Artist { Id = 1, Name = "Artist" };
        _artistRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
                       .ReturnsAsync(existing);
        _artistRepoMock.Setup(r => r.ExistsByNameAsync(It.IsAny<string>(), 1, It.IsAny<CancellationToken>()))
                       .ReturnsAsync(true);
        var sut = CreateSut();

        var (success, message) = await sut.UpdateArtistAsync(1, "Existing Other Artist");

        Assert.False(success);
        Assert.NotEmpty(message);
    }

    // [AC] REQ-WIKI-05: renaming keeps the stored Wikidata ID and the removed-photo mark.
    [Fact]
    public async Task UpdateArtist_Rename_KeepsWikidataIdAndDecline()
    {
        var artist = new Artist
        {
            Id = 1, Name = "Old Name", ExternalId = "Q1299", ExternalProvider = "Wikidata", PhotoDeclined = true
        };
        _artistRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(artist);

        var (success, _) = await CreateSut().UpdateArtistAsync(1, "New Name");

        Assert.True(success);
        _artistRepoMock.Verify(r => r.UpdateAsync(
            It.Is<Artist>(a => a.ExternalId == "Q1299" && a.ExternalProvider == "Wikidata" && a.PhotoDeclined),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // ── SetArtistImageAsync (photo credit) ────────────────────────────────

    private Artist SetupArtistWithPicture(string imageUrl, string photoCredit = null)
    {
        var artist = new Artist
        {
            Id = 1,
            Name = "Artist",
            ImageUrl = imageUrl,
            PhotoCredit = photoCredit,
            PhotoLicenseUrl = photoCredit is null ? null : "https://creativecommons.org/licenses/by-sa/4.0/"
        };
        _artistRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(artist);
        return artist;
    }

    // [AC] REQ-WIKI-08: an upload over an automatic photo clears the stored author, licence and link.
    [Fact]
    public async Task SetArtistImage_Upload_ClearsCredit()
    {
        var artist = SetupArtistWithPicture("https://example.org/photo.jpg", "Jane Doe, CC BY-SA 4.0");

        var (success, _) = await CreateSut().SetArtistImageAsync(1, "https://example.org/upload.jpg");

        Assert.True(success);
        Assert.Equal("https://example.org/upload.jpg", artist.ImageUrl);
        Assert.Null(artist.PhotoCredit);
        Assert.Null(artist.PhotoLicenseUrl);
        Assert.False(artist.PhotoDeclined);
    }

    // [AC] REQ-WIKI-10: removing an automatic photo marks the artist so it is not fetched again.
    [Fact]
    public async Task SetArtistImage_RemoveAutomaticPhoto_ClearsCreditAndDeclines()
    {
        var artist = SetupArtistWithPicture("https://example.org/photo.jpg", "Jane Doe, CC BY-SA 4.0");

        var (success, _) = await CreateSut().SetArtistImageAsync(1, null);

        Assert.True(success);
        Assert.Null(artist.ImageUrl);
        Assert.Null(artist.PhotoCredit);
        Assert.Null(artist.PhotoLicenseUrl);
        Assert.True(artist.PhotoDeclined);
    }

    // [AC] REQ-WIKI-10: removing a picture without credit (an upload) does not decline the automatic photo.
    [Fact]
    public async Task SetArtistImage_RemoveUpload_NotDeclined()
    {
        var artist = SetupArtistWithPicture("https://example.org/upload.jpg");

        await CreateSut().SetArtistImageAsync(1, null);

        Assert.Null(artist.ImageUrl);
        Assert.False(artist.PhotoDeclined);
    }

    // [AC] REQ-WIKI-08: saving the unchanged picture keeps its credit.
    [Fact]
    public async Task SetArtistImage_SameReference_KeepsCredit()
    {
        var artist = SetupArtistWithPicture("https://example.org/photo.jpg", "Jane Doe, CC BY-SA 4.0");

        await CreateSut().SetArtistImageAsync(1, "https://example.org/photo.jpg");

        Assert.Equal("Jane Doe, CC BY-SA 4.0", artist.PhotoCredit);
        Assert.Equal("https://creativecommons.org/licenses/by-sa/4.0/", artist.PhotoLicenseUrl);
        Assert.False(artist.PhotoDeclined);
    }

    // ── Search normalization (REQ-TRIM-01/03) ──────────────────────────────

    [Fact]
    // [AC] REQ-TRIM-01/03: whitespace-polluted query reaches the repository fully normalized
    // (edge-trimmed + internal whitespace runs collapsed), not just edge-trimmed.
    public async Task SearchArtistsByNameAsync_ExtraInternalWhitespace_ForwardsNormalizedTermToRepository()
    {
        _artistRepoMock.Setup(r => r.SearchByNameAsync("ac dc", It.IsAny<int>(), It.IsAny<CancellationToken>()))
                       .ReturnsAsync([])
                       .Verifiable();
        var sut = CreateSut();

        await sut.SearchArtistsByNameAsync(" ac  dc ");

        _artistRepoMock.Verify();
    }

    [Fact]
    // [AC] REQ-TRIM-01/03: paged list query reaches the repository fully normalized.
    public async Task GetPagedArtistsForListAsync_ExtraInternalWhitespace_ForwardsNormalizedQueryToRepository()
    {
        _artistRepoMock.Setup(r => r.GetPagedAsync(
                1, 20, "ac dc", It.IsAny<ArtistRoleFilter>(), It.IsAny<CancellationToken>()))
                       .ReturnsAsync((Enumerable.Empty<ArtistListItem>(), 0))
                       .Verifiable();
        var sut = CreateSut();

        await sut.GetPagedArtistsForListAsync(1, 20, " ac  dc ");

        _artistRepoMock.Verify();
    }

    // ── DeleteArtistsAsync ────────────────────────────────────────────────

    // [AC] REQ-CATPROP-10: when several selected artists own songs, the message names the first in selection order.
    [Fact]
    public async Task Delete_TwoOwners_NamesFirstInSelectionOrder()
    {
        _artistRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
                       .ReturnsAsync(new Artist { Id = 1, Name = "First" });
        _artistRepoMock.Setup(r => r.GetByIdAsync(2, It.IsAny<CancellationToken>()))
                       .ReturnsAsync(new Artist { Id = 2, Name = "Second" });
        _songRepoMock.Setup(r => r.CountByArtistAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _songRepoMock.Setup(r => r.CountByArtistAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(4);
        var sut = CreateSut();

        var (success, message) = await sut.DeleteArtistsAsync([2, 1]);

        Assert.False(success);
        Assert.Equal("Cannot delete — Second owns 4 song(s). Delete their songs first.", message);
        _artistRepoMock.Verify(r => r.DeleteAsync(It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
