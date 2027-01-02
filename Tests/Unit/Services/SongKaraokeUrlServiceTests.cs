using MyVocaList.Contracts.DTOs;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

public class SongKaraokeUrlServiceTests
{
    private readonly Mock<ISongKaraokeUrlRepository> _repoMock = new();
    private readonly Mock<IYouTubeOEmbedClient> _oEmbedMock = new();
    private readonly Mock<ILogger<SongKaraokeUrlService>> _loggerMock = new();

    private SongKaraokeUrlService CreateSut() =>
        new(_repoMock.Object, PassthroughUnitOfWork.Over(_repoMock), _oEmbedMock.Object, _loggerMock.Object);

    // ── AddUrlAsync ──────────────────────────────────────────────────────────

    [Fact]
    // [AC] AC-1.9: duplicate video ID per song is rejected
    public async Task AddUrlAsync_DuplicateVideoId_ReturnsFalse()
    {
        _repoMock.Setup(r => r.ExistsAsync(1, "dQw4w9WgXcQ", It.IsAny<CancellationToken>()))
                 .ReturnsAsync(true);
        var sut = CreateSut();

        var (success, message, dto) = await sut.AddUrlAsync(1, "https://youtu.be/dQw4w9WgXcQ");

        Assert.False(success);
        Assert.Contains("already saved", message, StringComparison.OrdinalIgnoreCase);
        Assert.Null(dto);
    }

    [Fact]
    // [AC] AC-2.7: invalid URL format returns error
    public async Task AddUrlAsync_InvalidUrl_ReturnsFalse()
    {
        var sut = CreateSut();
        var (success, message, dto) = await sut.AddUrlAsync(1, "https://vimeo.com/12345");

        Assert.False(success);
        Assert.Contains("valid YouTube URL", message, StringComparison.OrdinalIgnoreCase);
        Assert.Null(dto);
        _repoMock.Verify(r => r.AddAsync(It.IsAny<SongKaraokeUrl>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── REQ-MSRC-14: video title and thumbnail ───────────────────────────────

    [Fact]
    // [AC] REQ-MSRC-14: both come from oEmbed and are stored on the row when it is added
    public async Task AddUrlAsync_OEmbedAnswers_StoresTitleAndThumbnailOnTheRow()
    {
        _oEmbedMock.Setup(o => o.GetVideoInfoAsync("dQw4w9WgXcQ", It.IsAny<CancellationToken>()))
                   .ReturnsAsync(new YouTubeVideoInfo("Never Gonna Give You Up", "https://i.ytimg.com/vi/x.jpg"));
        var sut = CreateSut();

        var (success, _, dto) = await sut.AddUrlAsync(1, "https://youtu.be/dQw4w9WgXcQ");

        Assert.True(success);
        Assert.Equal("Never Gonna Give You Up", dto!.Title);
        Assert.Equal("https://i.ytimg.com/vi/x.jpg", dto.ThumbnailUrl);
        _repoMock.Verify(r => r.AddAsync(
            It.Is<SongKaraokeUrl>(u => u.Title == "Never Gonna Give You Up" && u.ThumbnailUrl == "https://i.ytimg.com/vi/x.jpg"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    // [AC] REQ-MSRC-14: offline or on failure the row is still saved, with no title
    // [AC] REQ-YTS-10: the re-added (Undo) row keeps YouTube's thumbnail; "YouTube video" is display text, never stored
    public async Task AddUrlAsync_OEmbedFails_StillSavesRowWithoutTitle()
    {
        _oEmbedMock.Setup(o => o.GetVideoInfoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                   .ReturnsAsync((YouTubeVideoInfo?)null);
        var sut = CreateSut();

        var (success, _, dto) = await sut.AddUrlAsync(1, "https://youtu.be/dQw4w9WgXcQ");

        Assert.True(success);
        Assert.Null(dto!.Title);
        Assert.Equal("YouTube video", dto.DisplayTitle);
        _repoMock.Verify(r => r.AddAsync(
            It.Is<SongKaraokeUrl>(u => u.Title == null && u.ThumbnailUrl == "https://i.ytimg.com/vi/dQw4w9WgXcQ/hqdefault.jpg"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    // [AC] REQ-MSRC-14: existing rows are filled lazily, in place; rows that already have a title are not fetched again
    public async Task FillMissingVideoInfoAsync_FillsOnlyRowsWithoutTitle_InPlace()
    {
        var missing = new SongKaraokeUrl { SongId = 1, VideoId = "aaaaaaaaaaa", AddedAt = DateTime.UtcNow };
        var known = new SongKaraokeUrl { SongId = 1, VideoId = "bbbbbbbbbbb", AddedAt = DateTime.UtcNow, Title = "Known" };
        _repoMock.Setup(r => r.GetBySongIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync([missing, known]);
        _oEmbedMock.Setup(o => o.GetVideoInfoAsync("aaaaaaaaaaa", It.IsAny<CancellationToken>()))
                   .ReturnsAsync(new YouTubeVideoInfo("Filled", "https://i.ytimg.com/a.jpg"));
        var sut = CreateSut();

        var filled = await sut.FillMissingVideoInfoAsync(1);

        var row = Assert.Single(filled);
        Assert.Equal("aaaaaaaaaaa", row.VideoId);
        Assert.Equal("Filled", row.Title);
        _repoMock.Verify(r => r.UpdateVideoInfoAsync(1, "aaaaaaaaaaa", "Filled", "https://i.ytimg.com/a.jpg", It.IsAny<CancellationToken>()), Times.Once);
        _repoMock.Verify(r => r.UpdateVideoInfoAsync(1, "bbbbbbbbbbb", It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
        _oEmbedMock.Verify(o => o.GetVideoInfoAsync("bbbbbbbbbbb", It.IsAny<CancellationToken>()), Times.Never);
        _repoMock.Verify(r => r.RemoveAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    // [AC] REQ-MSRC-14: a failed lookup leaves the row untouched
    public async Task FillMissingVideoInfoAsync_LookupFails_ChangesNothing()
    {
        _repoMock.Setup(r => r.GetBySongIdAsync(1, It.IsAny<CancellationToken>()))
                 .ReturnsAsync([new SongKaraokeUrl { SongId = 1, VideoId = "aaaaaaaaaaa", AddedAt = DateTime.UtcNow }]);
        _oEmbedMock.Setup(o => o.GetVideoInfoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                   .ReturnsAsync((YouTubeVideoInfo?)null);
        var sut = CreateSut();

        var filled = await sut.FillMissingVideoInfoAsync(1);

        Assert.Empty(filled);
        _repoMock.Verify(r => r.UpdateVideoInfoAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── RemoveUrlAsync ───────────────────────────────────────────────────────

    [Fact]
    // [AC] AC-1.5: removing a saved URL succeeds
    public async Task RemoveUrlAsync_ExistingUrl_RemovesAndReturnsSuccess()
    {
        _repoMock.Setup(r => r.ExistsAsync(1, "dQw4w9WgXcQ", It.IsAny<CancellationToken>()))
                 .ReturnsAsync(true);
        var sut = CreateSut();

        var (success, _) = await sut.RemoveUrlAsync(1, "dQw4w9WgXcQ");

        Assert.True(success);
        _repoMock.Verify(r => r.RemoveAsync(1, "dQw4w9WgXcQ", It.IsAny<CancellationToken>()), Times.Once);
    }

    // ── GetUrlsForSongAsync ──────────────────────────────────────────────────

    [Fact]
    // [AC] AC-1.4: first URL (highest play count via repo ordering) is marked IsSuggested
    public async Task GetUrlsForSongAsync_MultipleUrls_FirstIsSuggested()
    {
        var urls = new List<SongKaraokeUrl>
        {
            new() { VideoId = "AAAAAAAAAAA", SongId = 1, PlayCount = 5, AddedAt = DateTime.UtcNow },
            new() { VideoId = "BBBBBBBBBBB", SongId = 1, PlayCount = 2, AddedAt = DateTime.UtcNow }
        };
        _repoMock.Setup(r => r.GetBySongIdAsync(1, It.IsAny<CancellationToken>()))
                 .ReturnsAsync(urls);
        var sut = CreateSut();

        var result = await sut.GetUrlsForSongAsync(1);

        Assert.Equal(2, result.Count);
        Assert.True(result[0].IsSuggested);
        Assert.False(result[1].IsSuggested);
        Assert.Equal("AAAAAAAAAAA", result[0].VideoId);
    }
}
