using MyVocaList.Contracts.DTOs;
using MyVocaList.Domain.Resolution;
using MyVocaList.Tests.Infrastructure;
using MyVocaList.UI.Services;

namespace MyVocaList.Tests.Unit.ViewModels;

/// <summary>BUG-097/BUG-101 regression (2026-12-05): a form hydrated from a stored song keeps nothing of it after ResetForm.</summary>
[Collection(DispatcherProviderCollection.Name)]
public class SongFormViewModelResetRegressionTests
{
    private const string VideoId = "dQw4w9WgXcQ";
    private const string Link = "https://youtu.be/" + VideoId;

    private readonly Mock<ISongKaraokeUrlService> _urlService = new();
    private readonly Mock<ISharedLinkInbox> _inbox = new();
    private readonly Mock<ISongService> _songService = new();
    private readonly Mock<ISharedVideoService> _sharedVideo = new();

    private static Song StoredSong() => new()
    {
        Id = 7, ArtistId = 3, Title = "Patience", Lyrics = "Said woman take it slow",
        ImageUrl = "stored.jpg", ExternalId = "rec-1", ExternalProvider = "MusicBrainz",
        OriginalArtist = new Artist { Id = 3, Name = "Guns N' Roses", ImageUrl = "artist.jpg" },
    };

    public SongFormViewModelResetRegressionTests()
    {
        _urlService.Setup(u => u.ExtractVideoId(It.IsAny<string>())).Returns(VideoId);
        _urlService.Setup(u => u.GetUrlsForSongAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new SongKaraokeUrlDto("oldVideo0001", 7, 0, null, null, DateTime.UtcNow, null, false)]);
        _songService.Setup(s => s.ValidateTitleInput(It.IsAny<string>())).Returns((true, string.Empty));
        _songService.Setup(s => s.GetSongByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(StoredSong());
    }

    private SongFormViewModel CreateSut(Mock<ISongService>? songService = null)
        => new(
            new Mock<IArtistService>().Object, (songService ?? _songService).Object, new Mock<ISnackbarComponent>().Object,
            new Mock<ILogger<SongFormViewModel>>().Object, _urlService.Object, _inbox.Object, _sharedVideo.Object,
            new Mock<INavigationService>().Object, new Mock<ISongSuggestionService>().Object,
            TestImageStore.PassThrough().Object, new Mock<IPhotoPicker>().Object, new Mock<ISongLyricsService>().Object, new CommunityToolkit.Mvvm.Messaging.WeakReferenceMessenger(), new Mock<IArtistProfileService>().Object);

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var i = 0; i < 500 && !condition(); i++) await Task.Delay(10);
    }

    private async Task<SongFormViewModel> HydratedEditFormAsync()
    {
        var sut = CreateSut();
        sut.CompleteHydration();
        sut.SongId = 7;
        await WaitUntilAsync(() => !sut.IsSongLoading);
        Assert.True(sut.HasFormImage);
        Assert.Equal("Patience", sut.SongTitle);
        return sut;
    }

    // [AC] REQ-MSRC-22: BUG-101: nothing of the stored song survives ResetForm (picture, identity, frozen state, links, texts)
    [Fact]
    public async Task ResetForm_AfterEditHydration_NothingOfTheOldSongSurvives()
    {
        var sut = await HydratedEditFormAsync();
        Assert.Single(sut.KaraokeUrls);

        sut.ResetForm();

        Assert.Null(sut.SongId);
        Assert.False(sut.HasFormImage);
        Assert.Null(sut.FormImageSource);
        Assert.Null(sut.FormDisplayImageSource);
        Assert.Equal(string.Empty, sut.SelectedExternalId);
        Assert.Equal(string.Empty, sut.SelectedProvider);
        Assert.False(sut.IsTitleFrozen);
        Assert.False(sut.IsArtistFrozen);
        Assert.Equal(string.Empty, sut.SongTitle);
        Assert.Equal(string.Empty, sut.ArtistSearchText);
        Assert.True(string.IsNullOrEmpty(sut.Lyrics));
        Assert.Empty(sut.KaraokeUrls);
        Assert.False(sut.IsSongLoading);
        Assert.False(sut.HasUnsavedChanges);
    }

    // [AC] REQ-MSRC-12: BUG-101: after the reset the blank form takes the shared link and is prefilled; no stored picture shows
    [Fact]
    public async Task ResetForm_ThenPendingSharedLink_AttachesLinkAndPrefillsBlankForm()
    {
        _inbox.Setup(i => i.TakePending()).Returns(Link);
        _sharedVideo.Setup(s => s.PrefillAsync(VideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VideoPrefill("Some Other Song", null));
        var sut = await HydratedEditFormAsync();

        sut.ResetForm();
        await sut.ApplyPendingSharedLinkAsync();
        await sut.SharedPrefillTask;

        Assert.Single(sut.KaraokeUrls);
        Assert.Equal(VideoId, sut.KaraokeUrls[0].VideoId);
        Assert.Equal("Some Other Song", sut.SongTitle);
        Assert.Equal(string.Empty, sut.ArtistSearchText);
        Assert.False(sut.HasFormImage);
    }

    // [AC] REQ-MSRC-30: a video without readable info (oEmbed 401): the link is still attached, the title stays blank
    [Fact]
    public async Task ResetForm_ThenSharedLinkWithNoVideoInfo_AttachesLinkWithBlankTitle()
    {
        _inbox.Setup(i => i.TakePending()).Returns(Link);
        _sharedVideo.Setup(s => s.PrefillAsync(VideoId, It.IsAny<CancellationToken>())).ReturnsAsync((VideoPrefill?)null);
        var sut = await HydratedEditFormAsync();

        sut.ResetForm();
        await sut.ApplyPendingSharedLinkAsync();
        await sut.SharedPrefillTask;

        Assert.Single(sut.KaraokeUrls);
        Assert.Equal(string.Empty, sut.SongTitle);
    }

    // [AC] REQ-MSRC-22: BUG-101: a load still in flight when the form is reset must not repopulate the reset form
    [Fact]
    public async Task ResetForm_WhileStoredSongStillLoading_LateLoadDoesNotRepopulate()
    {
        var load = new TaskCompletionSource<Song?>();
        var slow = new Mock<ISongService>();
        slow.Setup(s => s.ValidateTitleInput(It.IsAny<string>())).Returns((true, string.Empty));
        slow.Setup(s => s.GetSongByIdAsync(7, It.IsAny<CancellationToken>())).Returns(load.Task);
        var sut = CreateSut(slow);
        sut.CompleteHydration();
        sut.SongId = 7;
        await Task.Yield();

        sut.ResetForm();
        load.SetResult(StoredSong());
        await Task.Delay(200);

        Assert.Equal(string.Empty, sut.SongTitle);
        Assert.False(sut.HasFormImage);
        Assert.Empty(sut.KaraokeUrls);
        Assert.Null(sut.SongId);
    }
}
