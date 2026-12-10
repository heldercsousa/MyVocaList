using MyVocaList.Contracts.DTOs;
using MyVocaList.Contracts.DTOs.Suggestions;
using MyVocaList.Domain.Entity;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.Resolution;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Infra.Similarity;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

/// <summary>
/// T4 — image field of <see cref="ArtistSuggestionService"/> (plan § T4, design § 3.4, REQ-ART-24).
/// Same mocks and <c>CreateSut</c> pattern as <see cref="ArtistSuggestionServiceTests"/>.
/// </summary>
public class ArtistSuggestionServiceImageTests
{
    private readonly Mock<IArtistRepository> _repoMock = new();
    private readonly Mock<IWikidataArtistSearch> _searchMock = new();
    private readonly Mock<INetworkStatus> _networkMock = new();
    private readonly Mock<ILogger<ArtistSuggestionService>> _loggerMock = new();
    private readonly ISimilarityScorer _scorer = new SimilarityScorer();

    public ArtistSuggestionServiceImageTests()
    {
        _networkMock.SetupGet(n => n.HasInternetAccess).Returns(true);

        _repoMock
            .Setup(r => r.SearchNameCandidatesAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Artist>());
        _repoMock
            .Setup(r => r.GetByNamesCollatedAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Artist>());
    }

    // PassthroughUnitOfWork runs each wrapped body inline against the same repo mock (REQ-UOW-38).
    private ArtistSuggestionService CreateSut() => new(
        _repoMock.Object,
        PassthroughUnitOfWork.Over(_repoMock),
        _searchMock.Object,
        _scorer,
        _networkMock.Object,
        _loggerMock.Object);

    [Fact]
    public async Task SearchNameRemoteAsync_RemoteArtistSuggestion_HasNoImage()
    {
        // [AC] REQ-WIKI-04: a Wikidata suggestion row carries no picture (replaces the remote part of REQ-ART-24)
        _searchMock
            .Setup(p => p.SearchMusicActsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new WikidataArtist("Q15920", "Metallica", "American metal band", null)]);
        var sut = CreateSut();

        var result = await sut.SearchNameRemoteAsync("metallica");

        var remote = Assert.Single(result.Remote);
        Assert.True(remote.IsRemote);
        Assert.Null(remote.ImageUrl);
    }

    [Fact]
    public async Task SearchNameLocalAsync_StoredArtistWithImage_LocalSuggestionCarriesTheImage()
    {
        // [AC] REQ-PIC-34: a local artist suggestion carries the stored artist picture (replaces REQ-ART-24's null)
        _repoMock
            .Setup(r => r.SearchNameCandidatesAsync("metallica", SimilarityConstants.PoolSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Artist> { new() { Id = 2, Name = "Metallica", ImageUrl = "https://stored/artist.jpg" } });
        var sut = CreateSut();

        var result = await sut.SearchNameLocalAsync("metallica");

        var local = Assert.Single(result);
        Assert.Equal(2, local.LocalId);
        Assert.Equal("https://stored/artist.jpg", local.ImageUrl);
    }
}
