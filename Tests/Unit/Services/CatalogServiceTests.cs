using MyVocaList.Domain.UnitOfWork;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

public class CatalogServiceTests
{
    private readonly Mock<ICatalogRepository> _catalogRepoMock = new();
    private readonly Mock<IArtistRepository> _artistRepoMock = new();
    private readonly Mock<ILogger<CatalogService>> _loggerMock = new();

    // The service now takes IUnitOfWork; PassthroughUnitOfWork runs each wrapped body inline
    // against this same mock, so every existing assertion keeps its original meaning
    // (`plan.md` Task 4.1).
    private CatalogService CreateSut() => new(
        _catalogRepoMock.Object,
        PassthroughUnitOfWork.Over(_catalogRepoMock, _artistRepoMock),
        _loggerMock.Object);

    private void GivenArtist(string name = "Queen")
        => _artistRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
                          .ReturnsAsync(new Artist { Id = 1, Name = name });

    // ── RemoveSongsFromCatalogAsync ───────────────────────────────────────

    [Fact]
    public async Task RemoveSongsFromCatalogAsync_EmptyList_ReturnsNoSongsSelectedWithoutUnitOfWork()
    {
        // [AC] REQ-CATPROP-07: an empty id list returns "No songs selected." (checked outside the unit of work)
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var sut = new CatalogService(_catalogRepoMock.Object, uow.Object, _loggerMock.Object);

        var result = await sut.RemoveSongsFromCatalogAsync(1, Array.Empty<int>());

        Assert.Equal((false, "No songs selected.", 0, 0), result);
    }

    [Fact]
    public async Task RemoveSongsFromCatalogAsync_UnknownArtist_ReturnsArtistNotFound()
    {
        // [AC] REQ-CATPROP-07: an unknown artist returns "Artist not found."
        _artistRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync((Artist)null);

        var result = await CreateSut().RemoveSongsFromCatalogAsync(1, [10]);

        Assert.Equal((false, "Artist not found.", 0, 0), result);
        _catalogRepoMock.Verify(r => r.RemoveCoversAsync(It.IsAny<int>(), It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(0, 0, false, "Nothing to remove from the catalog.")]
    [InlineData(0, 1, false, "Queen wrote this song, so it stays in their catalog.")]
    [InlineData(0, 3, false, "Queen wrote these songs, so they stay in their catalog.")]
    [InlineData(1, 0, true, "Removed 1 song from the catalog.")]
    [InlineData(2, 0, true, "Removed 2 songs from the catalog.")]
    [InlineData(2, 1, true, "Removed 2 songs from the catalog. 1 kept: Queen wrote it.")]
    [InlineData(2, 3, true, "Removed 2 songs from the catalog. 3 kept: Queen wrote them.")]
    public async Task RemoveSongsFromCatalogAsync_Counts_ProduceExactMessage(int removed, int kept, bool expectedSuccess, string expectedMessage)
    {
        // [AC] REQ-CATPROP-07: success is removed > 0 and the message follows the specified table
        GivenArtist();
        _catalogRepoMock.Setup(r => r.RemoveCoversAsync(1, It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
                        .ReturnsAsync((removed, kept));

        var result = await CreateSut().RemoveSongsFromCatalogAsync(1, [10, 11, 12]);

        Assert.Equal((expectedSuccess, expectedMessage, removed, kept), result);
    }
}
