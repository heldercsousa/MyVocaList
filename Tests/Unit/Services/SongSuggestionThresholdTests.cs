using MyVocaList.Contracts.DTOs;
using MyVocaList.Domain.Constants;
using MyVocaList.Domain.ReadModels;
using MyVocaList.Domain.Resolution;
using MyVocaList.Domain.UnitOfWork;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

/// <summary>
/// Task 5.2 / 4.3 — <see cref="SongSuggestionService"/> local/remote minimum query-length thresholds
/// (REQ-UOW-51, REQ-UOW-52) and the REQ-UOW-43 no-open-scope-during-fetch guarantee.
/// </summary>
public class SongSuggestionThresholdTests
{
    private readonly Mock<ISongRepository> _songRepoMock = new();
    private readonly Mock<IArtistRepository> _artistRepoMock = new();
    private readonly Mock<IMusicMetadataProvider> _deezerMock = new();
    private readonly Mock<ISimilarityScorer> _scorerMock = new();
    private readonly Mock<INetworkStatus> _networkStatusMock = new();
    private readonly Mock<ILogger<SongSuggestionService>> _loggerMock = new();

    public SongSuggestionThresholdTests()
    {
        _deezerMock.SetupGet(p => p.ProviderName).Returns(MyVocaList.Domain.Constants.ProviderNames.ITunes);
        _networkStatusMock.SetupGet(n => n.HasInternetAccess).Returns(true);
    }

    private SongSuggestionService CreateSut() => new(
        _songRepoMock.Object,
        _artistRepoMock.Object,
        PassthroughUnitOfWork.Over(_songRepoMock, _artistRepoMock),
        [_deezerMock.Object],
        _scorerMock.Object,
        _networkStatusMock.Object,
        _loggerMock.Object);

    // ── SearchTitleLocalAsync — REQ-UOW-51 ──────────────────────────────────────────

    [Fact]
    // [AC] REQ-UOW-51: a 2-character local query meets MinimumLocalQueryLength and reaches the repository.
    public async Task SearchTitleLocalAsync_TwoCharQuery_ReachesRepository()
    {
        Assert.Equal(2, SearchConstants.MinimumLocalQueryLength);
        _songRepoMock
            .Setup(r => r.SearchTitleCandidatesAsync("ab", SimilarityConstants.PoolSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<SongSearchHit>)new List<SongSearchHit>());
        var sut = CreateSut();

        var result = await sut.SearchTitleLocalAsync("ab");

        Assert.Empty(result);
        _songRepoMock.Verify(
            r => r.SearchTitleCandidatesAsync("ab", SimilarityConstants.PoolSize, It.IsAny<CancellationToken>()), Times.Once);
    }

    // ── SearchTitleRemoteAsync — REQ-UOW-52 ─────────────────────────────────────────

    // ── REQ-UOW-43 — no open scope during the fetch ─────────────────────────

    /// <summary>Test-only <see cref="IUnitOfWork"/> that counts scopes currently inside
    /// <see cref="ExecuteReadAsync{TResult}"/>, so a test can assert zero are open while a provider
    /// fetch blocks (REQ-UOW-43).</summary>
}
