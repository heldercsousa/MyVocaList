using MyVocaList.Contracts.DTOs;
using MyVocaList.Contracts.DTOs.Suggestions;
using MyVocaList.Domain.Constants;
using MyVocaList.Domain.ReadModels;
using MyVocaList.Domain.Resolution;
using MyVocaList.Infra.Similarity;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

/// <summary>
/// One Deezer row per song group in <see cref="SongSuggestionService.SearchTitleRemoteAsync"/>
/// (REQ-SLD-06 to 11). Same fixture as <c>SongSuggestionServiceTests</c>: Moq repositories and provider,
/// <c>PassthroughUnitOfWork.Over</c>, no database.
/// </summary>
public class SongSuggestionServiceGroupingTests
{
    private readonly Mock<ISongRepository> _songRepoMock = new();
    private readonly Mock<IArtistRepository> _artistRepoMock = new();
    private readonly Mock<IMusicMetadataProvider> _musicBrainzMock = new();
    private readonly Mock<IMusicMetadataProvider> _deezerMock = new();
    private readonly Mock<INetworkStatus> _networkMock = new();
    private readonly Mock<ILogger<SongSuggestionService>> _loggerMock = new();
    private readonly ISimilarityScorer _scorer = new SimilarityScorer();

    public SongSuggestionServiceGroupingTests()
    {
        _musicBrainzMock.SetupGet(p => p.ProviderName).Returns("OtherProvider");
        _deezerMock.SetupGet(p => p.ProviderName).Returns(MyVocaList.Domain.Constants.ProviderNames.ITunes);
        _networkMock.SetupGet(n => n.HasInternetAccess).Returns(true);

        _songRepoMock
            .Setup(r => r.SearchTitleCandidatesAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SongSearchHit>());
        _songRepoMock
            .Setup(r => r.FindByExternalIdsAsync(It.IsAny<string>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SongSearchHit>());
        _songRepoMock
            .Setup(r => r.FindByTitleAndArtistNamesAsync(
                It.IsAny<IReadOnlyCollection<(string Title, string ArtistName)>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SongSearchHit>());
        _artistRepoMock
            .Setup(r => r.GetByNamesCollatedAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Artist>());
    }

    // PassthroughUnitOfWork runs each wrapped body inline against these same mocks (REQ-UOW-38/49).
    private SongSuggestionService CreateSut() => new(
        _songRepoMock.Object,
        _artistRepoMock.Object,
        PassthroughUnitOfWork.Over(_songRepoMock, _artistRepoMock),
        [_musicBrainzMock.Object, _deezerMock.Object],
        _scorer,
        _networkMock.Object,
        _loggerMock.Object);

    // Expression trees cannot contain tuple literals, so Moq predicates build the pair through a method.
    private static (string Title, string ArtistName) Pair(string title, string artist)
        => (title, artist);

    private void SetupDeezer(params MusicSearchResultDto[] results)
        => _deezerMock
            .Setup(p => p.SearchSongsAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(results.ToList());

    // Deezer row: (externalId, artistName, title, deezer artist id).
    private static MusicSearchResultDto Row(string externalId, string artistName, string? title)
        => new(ExternalId: externalId, Provider: "Deezer", ArtistName: artistName, SongTitle: title);

    // [AC] REQ-SLD-10: all rows of the answer are grouped before the limit of five remote rows applies.
    [Fact]
    public async Task SearchTitleRemoteAsync_TwentyFiveRowsOfSixSongs_ShowsFive()
    {
        var rows = Enumerable.Range(0, 25)
            .Select(i => Row($"dz-{i}", "Radiohead", $"Song {i % 6}"))
            .ToArray();
        SetupDeezer(rows);
        var sut = CreateSut();

        var result = await sut.SearchTitleRemoteAsync("song", []);

        Assert.Equal(SearchConstants.MaxSearchResults, result.Remote.Count);
        Assert.Equal(5, result.Remote.Select(r => r.Title).Distinct().Count());
    }
}
