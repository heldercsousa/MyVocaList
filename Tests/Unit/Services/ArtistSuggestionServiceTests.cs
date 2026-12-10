using System.Linq;
using Microsoft.EntityFrameworkCore;
using MyVocaList.Contracts.DTOs;
using MyVocaList.Contracts.DTOs.Suggestions;
using MyVocaList.Domain.Constants;
using MyVocaList.Domain.Resolution;
using MyVocaList.Extensions;
using MyVocaList.Infra;
using MyVocaList.Infra.Similarity;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

/// <summary>
/// Task 6.1 — <see cref="ArtistSuggestionService.SearchNameLocalAsync"/> and
/// <see cref="ArtistSuggestionService.SearchNameRemoteAsync"/> (design § 3.3 artist part, § 4.1,
/// REQ-SFT-03/06/08/09/47/48/53; plan § 0.3 D20/D21). Ranking tests use the real (pure)
/// <see cref="SimilarityScorer"/>; the repository, Wikidata search and network status are Moq.
/// <c>Mock&lt;INetworkStatus&gt;</c> defaults to <c>false</c> (= Offline), so the constructor sets it to
/// <c>true</c> explicitly; only the Offline tests set <c>false</c> (plan § 0.3 D21).
/// Constructor order the Builder must implement: (artistRepository, uow, wikidataSearch, scorer,
/// networkStatus, logger). Wikidata is the only remote source (REQ-WIKI-04).
/// </summary>
public class ArtistSuggestionServiceTests
{
    private readonly Mock<IArtistRepository> _repoMock = new();
    private readonly Mock<IWikidataArtistSearch> _searchMock = new();
    private readonly Mock<INetworkStatus> _networkMock = new();
    private readonly Mock<ILogger<ArtistSuggestionService>> _loggerMock = new();
    private readonly ISimilarityScorer _scorer = new SimilarityScorer();

    public ArtistSuggestionServiceTests()
    {
        _networkMock.SetupGet(n => n.HasInternetAccess).Returns(true);

        // Moq returns null for Task<IReadOnlyList<T>> by default; make every lookup explicit-empty.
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

    private static Artist Stored(int id, string name) => new() { Id = id, Name = name };

    private void SetupSearch(params WikidataArtist[] results)
        => _searchMock
            .Setup(p => p.SearchMusicActsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(results);

    private static WikidataArtist Act(string id, string label)
        => new(id, label, "American rock band", null);

    /// <summary>A collated lookup for <paramref name="name"/> finds <paramref name="stored"/>; every other name finds nothing.</summary>
    private void SetupCollatedMatch(string name, Artist stored)
        => _repoMock
            .Setup(r => r.GetByNamesCollatedAsync(
                It.Is<IEnumerable<string>>(names => names.Contains(name)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Artist> { stored });

    private void VerifyLog(LogLevel level, Times times)
        => _loggerMock.Verify(
            l => l.Log(
                level,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            times);

    private void VerifyNoSearchCall()
        => _searchMock.Verify(
            p => p.SearchMusicActsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);

    // ── SearchNameLocalAsync ─────────────────────────────────────────────

    [Theory]
    [InlineData("a")]
    [InlineData(" a ")]
    [InlineData("")]
    public async Task SearchNameLocalAsync_BelowTwoTrimmedChars_ReturnsEmpty(string query)
    {
        // [AC] REQ-SFT-03: a query under 2 trimmed characters returns nothing and never reaches the repository
        var sut = CreateSut();

        var result = await sut.SearchNameLocalAsync(query);

        Assert.Empty(result);
        _repoMock.Verify(
            r => r.SearchNameCandidatesAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SearchNameLocalAsync_UsesFtsCandidatesRankedMaxFive()
    {
        // [AC] REQ-SFT-47: local names come from the FTS candidate pool (PoolSize), ranked by RankScore, at most 5; the collated prefix query is not used
        var pool = new List<Artist>
        {
            Stored(1, "Zzz Qqq"), Stored(2, "Anitta Band"), Stored(3, "Anita"), Stored(4, "Xylophone"),
            Stored(5, "Anitta"), Stored(6, "Anitta Live"), Stored(7, "Quark"),
        };
        _repoMock
            .Setup(r => r.SearchNameCandidatesAsync("Anitta", SimilarityConstants.PoolSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pool);
        var sut = CreateSut();

        var result = await sut.SearchNameLocalAsync("Anitta");

        Assert.Equal(SearchConstants.MaxSearchResults, result.Count);
        Assert.Equal(
            pool.OrderByDescending(a => _scorer.RankScore("Anitta", a.Name)).Take(SearchConstants.MaxSearchResults).Select(a => a.Id),
            result.Select(r => r.LocalId!.Value));
        Assert.Equal("Anitta", result[0].Name);
        Assert.All(result, r => Assert.False(r.IsRemote));
        _repoMock.Verify(
            r => r.SearchNameCandidatesAsync("Anitta", SimilarityConstants.PoolSize, It.IsAny<CancellationToken>()),
            Times.Once);
        _repoMock.Verify(
            r => r.SearchByNameAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SearchNameLocalAsync_Metalica_ReturnsLocalMetallicaFirst()
    {
        // [AC] REQ-SFT-47: typing "metalica" lists the stored "Metallica" as the first local option, even when the DB order puts it last
        _repoMock
            .Setup(r => r.SearchNameCandidatesAsync("metalica", SimilarityConstants.PoolSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Artist> { Stored(1, "Iron Maiden"), Stored(2, "Metallica") });
        var sut = CreateSut();

        var result = await sut.SearchNameLocalAsync("metalica");

        Assert.Equal(2, result[0].LocalId);
        Assert.Equal("Metallica", result[0].Name);
        Assert.False(result[0].IsRemote);
    }

    // ── SearchNameRemoteAsync ────────────────────────────────────────────

    [Fact]
    public async Task SearchNameRemote_Wikidata_ReturnsActsWithIdAndDescription()
    {
        // [AC] REQ-WIKI-04: remote rows are Wikidata music acts with their ID, the "Wikidata" label, a description and no image
        SetupSearch(Act("Q15920", "Metallica"));
        var sut = CreateSut();

        var result = await sut.SearchNameRemoteAsync("metallica");

        Assert.Equal(RemoteSearchStatus.Ok, result.Status);
        var row = Assert.Single(result.Remote);
        Assert.Null(row.LocalId);
        Assert.True(row.IsRemote);
        Assert.Equal("Metallica", row.Name);
        Assert.Equal("Q15920", row.ExternalId);
        Assert.Equal(ProviderNames.Wikidata, row.ExternalProvider);
        Assert.Equal("American rock band", row.Description);
        Assert.Null(row.ImageUrl);
    }

    [Fact]
    public async Task SearchNameRemote_NameInLibrary_NotRepeated()
    {
        // [AC] REQ-WIKI-04: an artist already in the library by name is not repeated
        SetupSearch(Act("Q15920", "Metallica"), Act("Q483810", "Megadeth"));
        SetupCollatedMatch("Metallica", Stored(9, "Metallica"));
        var sut = CreateSut();

        var result = await sut.SearchNameRemoteAsync("metallica");

        Assert.Equal("Megadeth", Assert.Single(result.Remote).Name);
    }

    [Fact]
    public async Task SearchNameRemote_IdInLibrary_NotRepeated()
    {
        // [AC] REQ-WIKI-04: an artist already in the library by Wikidata ID (stored under another name) is not repeated
        SetupSearch(Act("Q15920", "Metallica"), Act("Q483810", "Megadeth"));
        _repoMock
            .Setup(r => r.GetByExternalIdAsync("Q15920", ProviderNames.Wikidata, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Stored(9, "The Four Horsemen"));
        var sut = CreateSut();

        var result = await sut.SearchNameRemoteAsync("metallica");

        Assert.Equal("Megadeth", Assert.Single(result.Remote).Name);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("ab")]
    [InlineData(" ab ")]
    public async Task SearchNameRemoteAsync_BelowThreeTrimmedChars_NoProviderCall(string query)
    {
        // [AC] REQ-SFT-03: a query under 3 trimmed characters never calls Wikidata and is not an error status
        var sut = CreateSut();

        var result = await sut.SearchNameRemoteAsync(query);

        Assert.Empty(result.Remote);
        Assert.Equal(RemoteSearchStatus.Ok, result.Status);
        VerifyNoSearchCall();
    }

    [Fact]
    public async Task SearchNameRemoteAsync_NameCollatedMatchOfLocal_Dropped()
    {
        // [AC] REQ-SFT-48: a remote name that the database collation matches to a local artist (accent/case differences) is dropped; the database decides, not C#
        SetupSearch(Act("Q1", "Beyoncé"), Act("Q2", "Rihanna"));
        SetupCollatedMatch("Beyoncé", Stored(4, "Beyonce"));
        var sut = CreateSut();

        var result = await sut.SearchNameRemoteAsync("beyonc");

        var kept = Assert.Single(result.Remote);
        Assert.Equal("Rihanna", kept.Name);
        _repoMock.Verify(
            r => r.GetByNamesCollatedAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task SearchNameRemote_SearchThrows_Unavailable()
    {
        // [AC] REQ-WIKI-04: a Wikidata failure yields Status Unavailable and a Warning log, not an exception
        _searchMock
            .Setup(p => p.SearchMusicActsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("boom"));
        var sut = CreateSut();

        var result = await sut.SearchNameRemoteAsync("metallica");

        Assert.Equal(RemoteSearchStatus.Unavailable, result.Status);
        Assert.Empty(result.Remote);
        VerifyLog(LogLevel.Warning, Times.AtLeastOnce());
    }

    [Fact]
    public async Task SearchNameRemoteAsync_SearchSlowerThanBound_StatusUnavailable()
    {
        // [AC] REQ-SFT-08: a call not complete within the bound (3,000 ms) ends as Unavailable
        _searchMock
            .Setup(p => p.SearchMusicActsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns<string, CancellationToken>(async (_, ct) =>
            {
                await Task.Delay(Timeout.Infinite, ct);
                return Array.Empty<WikidataArtist>();
            });
        var sut = CreateSut();

        var result = await sut.SearchNameRemoteAsync("metallica");

        Assert.Equal(RemoteSearchStatus.Unavailable, result.Status);
        Assert.Empty(result.Remote);
    }

    [Fact]
    public async Task SearchNameRemoteAsync_CallerCancelled_Rethrows()
    {
        // [AC] REQ-SFT-09: a cancelled (stale) query rethrows instead of reporting Unavailable
        _searchMock
            .Setup(p => p.SearchMusicActsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns<string, CancellationToken>(async (_, ct) =>
            {
                await Task.Delay(Timeout.Infinite, ct);
                return Array.Empty<WikidataArtist>();
            });
        using var cts = new CancellationTokenSource();
        cts.CancelAfter(100);
        var sut = CreateSut();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => sut.SearchNameRemoteAsync("metallica", cts.Token));
    }

    [Fact]
    public async Task SearchNameRemoteAsync_ZeroResults_StatusOk()
    {
        // [AC] REQ-SFT-06: Wikidata answering with zero results is Ok, not Unavailable
        SetupSearch();
        var sut = CreateSut();

        var result = await sut.SearchNameRemoteAsync("metallica");

        Assert.Equal(RemoteSearchStatus.Ok, result.Status);
        Assert.Empty(result.Remote);
    }

    [Fact]
    public async Task SearchNameRemote_Offline_NoRequest()
    {
        // [AC] REQ-SFT-53: offline skips Wikidata entirely and reports Offline with an Information log
        _networkMock.SetupGet(n => n.HasInternetAccess).Returns(false);
        var sut = CreateSut();

        var result = await sut.SearchNameRemoteAsync("metallica");

        Assert.Equal(RemoteSearchStatus.Offline, result.Status);
        Assert.Empty(result.Remote);
        VerifyNoSearchCall();
        VerifyLog(LogLevel.Information, Times.AtLeastOnce());
    }

    [Fact]
    public async Task SearchNameRemoteAsync_OnlineButSearchThrows_StatusUnavailableNotOffline()
    {
        // [AC] REQ-SFT-53: with a route but a failing call the status is Unavailable, never Offline
        _searchMock
            .Setup(p => p.SearchMusicActsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("no route"));
        var sut = CreateSut();

        var result = await sut.SearchNameRemoteAsync("metallica");

        Assert.Equal(RemoteSearchStatus.Unavailable, result.Status);
        Assert.NotEqual(RemoteSearchStatus.Offline, result.Status);
    }

    [Fact]
    public async Task SearchNameRemoteAsync_ReadsNetworkStatusPerCall()
    {
        // [AC] REQ-SFT-53: the network status is read on every call, never cached
        _networkMock.SetupSequence(n => n.HasInternetAccess).Returns(false).Returns(true);
        SetupSearch();
        var sut = CreateSut();

        var first = await sut.SearchNameRemoteAsync("metallica");
        var second = await sut.SearchNameRemoteAsync("metallica");

        Assert.Equal(RemoteSearchStatus.Offline, first.Status);
        Assert.Equal(RemoteSearchStatus.Ok, second.Status);
        _searchMock.Verify(
            p => p.SearchMusicActsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // ── DI registration ──────────────────────────────────────────────────

    [Fact]
    public void AddAppServices_ResolvingArtistSuggestionService_Succeeds()
    {
        // [AC] REQ-SFT-47: the artist name search service resolves from AddAppServices
        var services = new ServiceCollection();
        services.AddLogging();
        // Repositories need an AppDbContext registration; it is never queried here.
        services.AddDbContext<AppDbContext>(o => o.UseSqlite("Data Source=:memory:"));
        services.AddAppServices();
        // INetworkStatus is registered in MauiProgram.cs, not AddAppServices — mocked here (D21).
        services.AddSingleton(Mock.Of<INetworkStatus>());
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var service = scope.ServiceProvider.GetRequiredService<IArtistSuggestionService>();

        Assert.NotNull(service);
    }
}
