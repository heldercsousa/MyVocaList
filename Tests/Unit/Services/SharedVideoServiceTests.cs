using MyVocaList.Contracts.DTOs;
using MyVocaList.Domain.ReadModels;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

public class SharedVideoServiceTests
{
    private const string VideoId = "dQw4w9WgXcQ";

    private readonly Mock<IYouTubeOEmbedClient> _oEmbed = new();
    private readonly Mock<ISongKaraokeUrlRepository> _urls = new();
    private readonly Mock<ISongRepository> _songs = new();
    private readonly Mock<IMusicMetadataProvider> _provider = new();

    public SharedVideoServiceTests()
    {
        _provider.SetupGet(p => p.ProviderName).Returns(MyVocaList.Domain.Constants.ProviderNames.MusicBrainz);
        _provider.Setup(p => p.SearchSongsAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MusicSearchResultDto>());
    }

    private SharedVideoService CreateSut() => new(
        _oEmbed.Object, _urls.Object, PassthroughUnitOfWork.Over(_urls, _songs),
        new Mock<ILogger<SharedVideoService>>().Object);

    private static MusicSearchResultDto Recording(string title, string artist, string id = "rec-1", string? artistId = "artist-1")
        => new(id, "MusicBrainz", artist, title, ExternalArtistId: artistId);

    private void OEmbedReturns(string title, string? channel = null)
        => _oEmbed.Setup(o => o.GetVideoInfoAsync(VideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new YouTubeVideoInfo(title, "https://thumb", channel));

    private void SearchReturns(string title, string? artistHint, params MusicSearchResultDto[] results)
        => _provider.Setup(p => p.SearchSongsAsync(title, artistHint, It.IsAny<CancellationToken>())).ReturnsAsync(results);

    // ── ResolveTargetAsync (REQ-MSRC-11) ──────────────────────────────────

    // [AC] REQ-MSRC-11: a video id held by a stored song opens that song (edit mode)
    [Fact]
    public async Task ResolveTargetAsync_StoredVideo_ReturnsSongId()
    {
        _urls.Setup(u => u.FindSongIdByVideoIdAsync(VideoId, It.IsAny<CancellationToken>())).ReturnsAsync(42);

        var target = await CreateSut().ResolveTargetAsync($"Karaoke https://youtu.be/{VideoId}");

        Assert.Equal(new SharedVideoTarget(VideoId, 42), target);
    }

    // [AC] REQ-MSRC-11: an unknown video id opens the form in add mode
    [Fact]
    public async Task ResolveTargetAsync_UnknownVideo_ReturnsNullSongId()
    {
        _urls.Setup(u => u.FindSongIdByVideoIdAsync(VideoId, It.IsAny<CancellationToken>())).ReturnsAsync((int?)null);

        var target = await CreateSut().ResolveTargetAsync($"https://youtu.be/{VideoId}");

        Assert.Equal(new SharedVideoTarget(VideoId, null), target);
    }

    // [AC] REQ-MSRC-11: text without a YouTube link is not a share target
    [Fact]
    public async Task ResolveTargetAsync_NoYouTubeLink_ReturnsNull()
        => Assert.Null(await CreateSut().ResolveTargetAsync("https://example.com/x"));

    // ── Stored song with the same title and artist (REQ-MSRC-29) ─────────

    private void StoredSongHolds(string title, string artist, int? songId)
        => _songs.Setup(r => r.FindByTitleAndArtistNamesAsync(
                It.Is<IReadOnlyCollection<(string Title, string ArtistName)>>(i => i.Single().Title == title && i.Single().ArtistName == artist),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(songId is { } id ? [new SongSearchHit(id, title, 1, artist, null, null)] : []);

    // [AC] REQ-MSRC-29: no song holds the video but one has the same title and artist -> edit that song, link still pending
    [Fact]
    public async Task ResolveTargetAsync_SameTitleAndArtistStored_OpensThatSongWithLinkPending()
    {
        _urls.Setup(u => u.FindSongIdByVideoIdAsync(VideoId, It.IsAny<CancellationToken>())).ReturnsAsync((int?)null);
        OEmbedReturns("Michael Jackson - Billie Jean (Official Video)", "michaeljacksonVEVO");
        StoredSongHolds("Billie Jean", "Michael Jackson", 7);

        var target = await CreateSut().ResolveTargetAsync($"https://youtu.be/{VideoId}");

        Assert.Equal(new SharedVideoTarget(VideoId, 7, LinkAttached: false), target);
    }

    // [AC] REQ-MSRC-29: no stored song with that title and artist -> add mode
    [Fact]
    public async Task ResolveTargetAsync_NoSameTitleAndArtist_AddMode()
    {
        _urls.Setup(u => u.FindSongIdByVideoIdAsync(VideoId, It.IsAny<CancellationToken>())).ReturnsAsync((int?)null);
        OEmbedReturns("Michael Jackson - Billie Jean (Official Video)", "michaeljacksonVEVO");
        StoredSongHolds("Billie Jean", "Michael Jackson", null);

        var target = await CreateSut().ResolveTargetAsync($"https://youtu.be/{VideoId}");

        Assert.Equal(new SharedVideoTarget(VideoId, null), target);
    }

    // ── PrefillAsync (REQ-MSRC-25..28, 30) ────────────────────────────────

    // [AC] REQ-MSRC-25: oEmbed unavailable -> nothing to prefill
    [Fact]
    public async Task PrefillAsync_OEmbedFails_ReturnsNull()
    {
        _oEmbed.Setup(o => o.GetVideoInfoAsync(VideoId, It.IsAny<CancellationToken>())).ReturnsAsync((YouTubeVideoInfo?)null);

        Assert.Null(await CreateSut().PrefillAsync(VideoId));
    }

    // [AC] REQ-MSRC-28: "Artist - Title (Official Video)" -> title Billie Jean, artist Michael Jackson
    [Fact]
    public async Task PrefillAsync_ArtistDashTitle_SplitsArtistAndTitle()
    {
        OEmbedReturns("Michael Jackson - Billie Jean (Official Video)", "michaeljacksonVEVO");

        var prefill = await CreateSut().PrefillAsync(VideoId);

        Assert.Equal("Billie Jean", prefill!.CleanedTitle);
        Assert.Equal("Michael Jackson", prefill.Match!.ArtistName);
        Assert.Equal("Billie Jean", prefill.Match.Title);
    }

    // [AC] REQ-MSRC-28: channel "X - Topic" -> artist X, the title stays whole
    [Fact]
    public async Task PrefillAsync_TopicChannel_ArtistIsChannelWithoutSuffix()
    {
        OEmbedReturns("Thriller", "Michael Jackson - Topic");

        var prefill = await CreateSut().PrefillAsync(VideoId);

        Assert.Equal("Thriller", prefill!.CleanedTitle);
        Assert.Equal("Michael Jackson", prefill.Match!.ArtistName);
    }

    // [AC] REQ-MSRC-26: no "A - B" and no Topic channel -> artist empty (the channel name is never the artist)
    [Fact]
    public async Task PrefillAsync_NotInferable_ArtistBlankAndChannelNotUsed()
    {
        OEmbedReturns("Garota de Ipanema (Karaoke)", "Some Karaoke Channel");

        var prefill = await CreateSut().PrefillAsync(VideoId);

        Assert.Equal("Garota de Ipanema", prefill!.CleanedTitle);
        Assert.Null(prefill.Match);
    }

    // [AC] REQ-MSRC-27: the cleaned title (noise and channel name removed)
    [Fact]
    public async Task PrefillAsync_TitleIsCleaned()
    {
        OEmbedReturns("Sing King Karaoke - Shallow", "Sing King");

        var prefill = await CreateSut().PrefillAsync(VideoId);

        Assert.Equal("Shallow", prefill!.CleanedTitle);
    }

    // [AC] REQ-MSRC-30: the share flow never calls MusicBrainz (or any provider)
    [Fact]
    public async Task PrefillAsync_NeverCallsAProvider()
    {
        OEmbedReturns("Queen - Bohemian Rhapsody (Karaoke Version)");

        await CreateSut().PrefillAsync(VideoId);

        _provider.Verify(p => p.SearchSongsAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // [AC] REQ-MSRC-27: a title that is only noise -> empty title, no artist
    [Fact]
    public async Task PrefillAsync_OnlyNoise_EmptyTitle()
    {
        OEmbedReturns("Karaoke Instrumental");

        var prefill = await CreateSut().PrefillAsync(VideoId);

        Assert.Equal(string.Empty, prefill!.CleanedTitle);
        Assert.Null(prefill.Match);
    }
}
