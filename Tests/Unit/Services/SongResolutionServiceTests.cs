using MyVocaList.Domain.ReadModels;
using MyVocaList.Domain.Resolution;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

public class SongResolutionServiceTests
{
    private readonly Mock<ISongRepository> _songRepoMock = new();
    private readonly Mock<IArtistResolutionService> _artistResolutionMock = new();
    private readonly Mock<ISongService> _songServiceMock = new();
    private readonly Mock<ISimilarityScorer> _scorerMock = new();
    private readonly Mock<ILogger<SongResolutionService>> _loggerMock = new();

    // The service now takes IUnitOfWork; PassthroughUnitOfWork runs each wrapped body inline
    // against these same mocks, so every existing assertion holds unchanged (plan.md § Task 1.4).
    private SongResolutionService CreateSut() => new(
        _songRepoMock.Object,
        _artistResolutionMock.Object,
        _songServiceMock.Object,
        _scorerMock.Object,
        PassthroughUnitOfWork.Over(_songRepoMock, _artistResolutionMock, _songServiceMock),
        _loggerMock.Object);

    // ── Helper defaults ────────────────────────────────────────────────────

    private static ArtistResolution ArtistExactLocal(int id) =>
        new(ResolutionKind.ExactLocalMatch, id, []);

    private static ArtistResolution ArtistNoMatch() =>
        new(ResolutionKind.NoMatch, null, []);

    private SongCandidate MakeCandidate(
        string title = "Bohemian Rhapsody",
        string? externalProvider = null,
        string? externalId = null,
        string? lyrics = null) =>
        new(title, lyrics,
            new ArtistCandidate("Queen", null, null),
            externalProvider, externalId);

    // ── ResolveAsync — artist first (INV-1) ───────────────────────────────

    [Fact]
    // [AC] AC-2.5: artist resolved FIRST before song matching.
    public async Task ResolveAsync_ArtistUnresolved_ReturnsNoMatchWithoutSongLookup()
    {
        _artistResolutionMock
            .Setup(a => a.ResolveAsync(It.IsAny<ArtistCandidate>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArtistNoMatch());

        var candidate = MakeCandidate();
        var sut = CreateSut();

        var result = await sut.ResolveAsync(candidate);

        Assert.Equal(ResolutionKind.NoMatch, result.Kind);
        // No song repo calls when artist is unresolved (except external-id check)
        _songRepoMock.Verify(
            r => r.FindIdByTitleForArtistAsync(
                It.IsAny<int>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // ── ResolveAsync — external id match ──────────────────────────────────

    [Fact]
    // [AC] AC-2.1: API result with matching (ExternalProvider, ExternalId) → ExactExternalMatch.
    public async Task ResolveAsync_ExternalIdHit_ReturnsExactExternalMatch()
    {
        _artistResolutionMock
            .Setup(a => a.ResolveAsync(It.IsAny<ArtistCandidate>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArtistExactLocal(10));

        var existingSong = new Song
        {
            Id = 42,
            Title = "Bohemian Rhapsody"
        };
        _songRepoMock
            .Setup(r => r.GetByExternalIdAsync("dz-99", "Deezer", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingSong);

        var candidate = MakeCandidate(externalProvider: "Deezer", externalId: "dz-99");
        var sut = CreateSut();

        var result = await sut.ResolveAsync(candidate);

        Assert.Equal(ResolutionKind.ExactExternalMatch, result.Kind);
        Assert.Equal(42, result.ExactMatchSongId);
    }

    // ── ResolveAsync — exact local match ──────────────────────────────────

    [Fact]
    // [AC] AC-2.2: No external match but exact (ArtistId, Title) local match.
    public async Task ResolveAsync_ExactLocalHit_ReturnsExactLocalMatch()
    {
        _artistResolutionMock
            .Setup(a => a.ResolveAsync(It.IsAny<ArtistCandidate>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArtistExactLocal(10));

        _songRepoMock
            .Setup(r => r.GetByExternalIdAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Song)null);

        _songRepoMock
            .Setup(r => r.FindIdByTitleForArtistAsync(10, "Bohemian Rhapsody", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(5);

        var candidate = MakeCandidate();
        var sut = CreateSut();

        var result = await sut.ResolveAsync(candidate);

        Assert.Equal(ResolutionKind.ExactLocalMatch, result.Kind);
        Assert.Equal(5, result.ExactMatchSongId);
    }

    // ── ResolveAsync — fuzzy pool is the same-artist trigram query (BUG-085) ──

    [Theory]
    // [AC] REQ-SFT-23: a candidate scored at or above the unchanged 0.82 threshold is kept (>= comparison); below it is dropped.
    // [BUG] BUG-085
    [InlineData("Patience Lost", -0.01, ResolutionKind.NoMatch, 0)]
    [InlineData("Patience", 0.0, ResolutionKind.FuzzyCandidates, 1)]
    public async Task ResolveAsync_FuzzyScoreAroundThreshold_KeepsOnlyAtOrAbove(
        string hitTitle, double offset, ResolutionKind expectedKind, int keptCount)
    {
        _artistResolutionMock
            .Setup(a => a.ResolveAsync(It.IsAny<ArtistCandidate>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArtistExactLocal(10));
        _songRepoMock
            .Setup(r => r.GetByExternalIdAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Song)null);
        _songRepoMock
            .Setup(r => r.FindIdByTitleForArtistAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int?)null);
        _songRepoMock
            .Setup(r => r.SearchTitleCandidatesForArtistAsync(10, "Patiencee", SimilarityConstants.PoolSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SongSearchHit> { new(3, hitTitle, 10, "Queen", null, null) });
        _scorerMock
            .Setup(s => s.Score("Patiencee", hitTitle))
            .Returns(SimilarityConstants.DefaultThreshold + offset);

        var result = await CreateSut().ResolveAsync(MakeCandidate(title: "Patiencee"));

        Assert.Equal(expectedKind, result.Kind);
        Assert.Equal(keptCount, result.FuzzyCandidates.Count);
    }
}
