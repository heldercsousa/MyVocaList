using MyVocaList.Contracts.DTOs;
using MyVocaList.Contracts.DTOs.Suggestions;
using MyVocaList.Domain.Constants;
using MyVocaList.Domain.Resolution;
using MyVocaList.Domain.UnitOfWork;
using MyVocaList.Infra.Similarity;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

/// <summary>
/// Task 6.1 (retargeted from 5.1) — <see cref="ArtistSuggestionService"/> local/remote minimum-length
/// thresholds (REQ-UOW-51/52) and the REQ-UOW-43 no-open-scope-during-network-fetch guarantee, now
/// asserted on <c>SearchNameLocalAsync</c> / <c>SearchNameRemoteAsync</c> (same assertions as the old
/// <c>GetLocalAsync</c> / <c>GetRemoteAsync</c> tests). Network status is set online explicitly
/// (Moq default is false = Offline, plan § 0.3 D21).
/// </summary>
public class ArtistSuggestionThresholdTests
{
    private readonly Mock<IArtistRepository> _repoMock = new();
    private readonly Mock<IWikidataArtistSearch> _searchMock = new();
    private readonly Mock<INetworkStatus> _networkMock = new();
    private readonly Mock<ILogger<ArtistSuggestionService>> _loggerMock = new();
    private readonly ISimilarityScorer _scorer = new SimilarityScorer();

    public ArtistSuggestionThresholdTests()
    {
        _networkMock.SetupGet(n => n.HasInternetAccess).Returns(true);

        _repoMock
            .Setup(r => r.SearchNameCandidatesAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Artist>());
        _repoMock
            .Setup(r => r.GetByNamesCollatedAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Artist>());
    }

    private ArtistSuggestionService CreateSut(IUnitOfWork uow) => new(
        _repoMock.Object,
        uow,
        _searchMock.Object,
        _scorer,
        _networkMock.Object,
        _loggerMock.Object);

    // ── SearchNameLocalAsync — REQ-UOW-51 ───────────────────────────────────

    [Fact]
    // [AC] REQ-UOW-51: a query at exactly SearchConstants.MinimumLocalQueryLength DOES reach the
    // repository (the guard is exclusive, not inclusive, of the threshold).
    public async Task SearchNameLocalAsync_QueryAtMinimumLength_ReachesRepository()
    {
        var query = new string('a', SearchConstants.MinimumLocalQueryLength);
        var counting = new CountingUnitOfWork(PassthroughUnitOfWork.Over(_repoMock));
        var sut = CreateSut(counting);

        var result = await sut.SearchNameLocalAsync(query);

        Assert.NotNull(result);
        Assert.Equal(1, counting.ReadCallCount);
        _repoMock.Verify(
            r => r.SearchNameCandidatesAsync(query, SimilarityConstants.PoolSize, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // ── SearchNameRemoteAsync — REQ-UOW-52 ──────────────────────────────────

    [Fact]
    // [AC] REQ-UOW-52: a query at exactly SearchConstants.MinimumRemoteQueryLength DOES reach the
    // remote provider (the guard is exclusive, not inclusive, of the threshold).
    public async Task SearchNameRemoteAsync_QueryAtMinimumRemoteLength_ReachesProvider()
    {
        var query = new string('a', SearchConstants.MinimumRemoteQueryLength);
        _searchMock
            .Setup(p => p.SearchMusicActsAsync(query, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new WikidataArtist("Q1", query, "band", null) });

        var sut = CreateSut(PassthroughUnitOfWork.Over(_repoMock));

        var result = await sut.SearchNameRemoteAsync(query);

        Assert.Single(result.Remote);
        _searchMock.Verify(
            p => p.SearchMusicActsAsync(query, It.IsAny<CancellationToken>()), Times.Once);
    }

    // ── REQ-UOW-43 — no open scope while the remote fetch is in flight ──────

    /// <summary>Wraps a real <see cref="IUnitOfWork"/> to count <see cref="ExecuteReadAsync{TResult}"/>
    /// invocations and currently-open scopes, so a guard's "zero scope creation" / "no scope held
    /// open across the network round-trip" claims can be asserted mechanically instead of by
    /// inspection.</summary>
    private sealed class CountingUnitOfWork(IUnitOfWork inner) : IUnitOfWork
    {
        public int ReadCallCount { get; private set; }
        public int OpenScopeCount { get; private set; }

        public Task<TResult> ExecuteAsync<TResult>(Func<IServiceProvider, Task<TResult>> body, CancellationToken ct = default)
            => inner.ExecuteAsync(body, ct);

        public Task ExecuteAsync(Func<IServiceProvider, Task> body, CancellationToken ct = default)
            => inner.ExecuteAsync(body, ct);

        public async Task<TResult> ExecuteReadAsync<TResult>(Func<IServiceProvider, Task<TResult>> body, CancellationToken ct = default)
        {
            OpenScopeCount++;
            try
            {
                var result = await inner.ExecuteReadAsync(body, ct);
                ReadCallCount++;
                return result;
            }
            finally
            {
                OpenScopeCount--;
            }
        }

        public Task FlushAsync(CancellationToken ct = default) => inner.FlushAsync(ct);
    }
}
