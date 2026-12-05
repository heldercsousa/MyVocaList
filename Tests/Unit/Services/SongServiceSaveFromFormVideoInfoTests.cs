using MyVocaList.Contracts.DTOs;
using MyVocaList.Domain.Resolution;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

/// <summary>BUG-097: a link stored by the song form's Save carries the YouTube title and thumbnail (REQ-MSRC-14).</summary>
public class SongServiceSaveFromFormVideoInfoTests
{
    private const string VideoId = "dQw4w9WgXcQ";
    private const string Link = "https://youtu.be/" + VideoId;

    private readonly Mock<ISongRepository> _songRepo = new();
    private readonly Mock<ICatalogRepository> _catalogRepo = new();
    private readonly Mock<IArtistRepository> _artistRepo = new();
    private readonly Mock<ISongKaraokeUrlRepository> _urlRepo = new();
    private readonly Mock<ISongKaraokeUrlService> _urlService = new();
    private readonly Mock<IArtistService> _artistService = new();
    private readonly Mock<IArtistResolutionService> _artistResolution = new();
    private readonly Mock<ISongResolutionService> _songResolution = new();
    private SongKaraokeUrl? _stored;

    public SongServiceSaveFromFormVideoInfoTests()
    {
        _artistResolution.Setup(r => r.ResolveAsync(It.IsAny<ArtistCandidate>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArtistResolution(ResolutionKind.NoMatch, null, []));
        _songResolution.Setup(r => r.ResolveAsync(It.IsAny<SongCandidate>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SongResolution(ResolutionKind.NoMatch, null, []));
        _artistRepo.Setup(r => r.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => new Artist { Id = id, Name = $"Artist {id}" });
        _songRepo.Setup(r => r.AddAsync(It.IsAny<Song>(), It.IsAny<CancellationToken>()))
            .Callback<Song, CancellationToken>((s, _) => s.Id = 99).Returns(Task.CompletedTask);
        _songRepo.Setup(r => r.GetByIdAsync(50, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Song { Id = 50, ArtistId = 3, Title = "Old", OriginalArtist = new Artist { Id = 3, Name = "Artist 3" } });
        _urlService.Setup(u => u.ExtractVideoId(Link)).Returns(VideoId);
        _urlService.Setup(u => u.GetVideoInfoAsync(VideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new YouTubeVideoInfo("Billie Jean (Official Video)", "https://i.ytimg.com/vi/x/hq.jpg"));
        _urlRepo.Setup(r => r.AddAsync(It.IsAny<SongKaraokeUrl>(), It.IsAny<CancellationToken>()))
            .Callback<SongKaraokeUrl, CancellationToken>((u, _) => _stored = u).Returns(Task.CompletedTask);
    }

    private SongService CreateSut() => new(
        _songRepo.Object, _artistRepo.Object, _urlRepo.Object, _urlService.Object,
        PassthroughUnitOfWork.Over(
            _songRepo, _artistRepo, _urlRepo, _urlService, _catalogRepo.Object, _artistService,
            _artistResolution.Object, _songResolution),
        new Mock<ILogger<SongService>>().Object);

    private static SongFormSaveRequest Request(int? songId, string title)
        => new(songId, title, Lyrics: null, ArtistId: 3, ArtistText: null, ExternalProvider: null, ExternalId: null,
            PendingUrls: [Link], new ArtistDecision.None(), SongDecision.None);

    // [AC] REQ-MSRC-14: a link saved with a new song stores the video title and thumbnail
    [Fact]
    public async Task SaveFromForm_AddModePendingLink_StoresTitleAndThumbnail()
    {
        var outcome = await CreateSut().SaveFromFormAsync(Request(null, "Billie Jean"));

        Assert.Equal(SongFormSaveKind.Saved, outcome.Kind);
        Assert.Equal("Billie Jean (Official Video)", _stored?.Title);
        Assert.Equal("https://i.ytimg.com/vi/x/hq.jpg", _stored?.ThumbnailUrl);
    }

    // [AC] REQ-MSRC-14: a link saved on an existing song stores the video title and thumbnail
    [Fact]
    public async Task SaveFromForm_EditModePendingLink_StoresTitleAndThumbnail()
    {
        var outcome = await CreateSut().SaveFromFormAsync(Request(50, "Old"));

        Assert.Equal(SongFormSaveKind.Saved, outcome.Kind);
        Assert.Equal("Billie Jean (Official Video)", _stored?.Title);
        Assert.Equal("https://i.ytimg.com/vi/x/hq.jpg", _stored?.ThumbnailUrl);
    }

    // [AC] REQ-MSRC-14: when YouTube gives no info, the standard thumbnail of the video id is stored and the title stays empty
    [Fact]
    public async Task SaveFromForm_NoVideoInfo_StoresStandardThumbnail()
    {
        _urlService.Setup(u => u.GetVideoInfoAsync(VideoId, It.IsAny<CancellationToken>())).ReturnsAsync((YouTubeVideoInfo?)null);

        await CreateSut().SaveFromFormAsync(Request(50, "Old"));

        Assert.Null(_stored?.Title);
        Assert.Equal($"https://i.ytimg.com/vi/{VideoId}/hqdefault.jpg", _stored?.ThumbnailUrl);
    }
}
