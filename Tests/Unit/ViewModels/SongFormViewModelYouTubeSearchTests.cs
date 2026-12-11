using CommunityToolkit.Mvvm.Messaging;
using MyVocaList.Contracts.DTOs;
using MyVocaList.Navigation;
using MyVocaList.Tests.Infrastructure;
using MyVocaList.UI.Messages;
using MyVocaList.UI.Services;

namespace MyVocaList.Tests.Unit.ViewModels;

/// <summary>The song form as the caller of the "Find videos" page (design.md, Rules for the song form).</summary>
[Collection(DispatcherProviderCollection.Name)]
public class SongFormViewModelYouTubeSearchTests
{
    private const string VideoId = "dQw4w9WgXcQ";
    private const string OtherVideoId = "oldVideo001";

    private readonly Mock<ISongKaraokeUrlService> _urlService = new();
    private readonly Mock<ISharedVideoService> _sharedVideo = new();
    private readonly Mock<INavigationService> _navigation = new();
    private readonly WeakReferenceMessenger _messenger = new();
    private readonly List<string> _routes = [];

    public SongFormViewModelYouTubeSearchTests()
    {
        _urlService.Setup(u => u.ExtractVideoId(It.IsAny<string>())).Returns((string url) => url.Split('/').Last());
        _navigation.Setup(n => n.GoToAsync(It.IsAny<string>())).Callback<string>(_routes.Add).Returns(Task.CompletedTask);
    }

    private SongFormViewModel CreateSut()
        => new(
            new Mock<IArtistService>().Object, new Mock<ISongService>().Object, new Mock<ISnackbarComponent>().Object,
            new Mock<ILogger<SongFormViewModel>>().Object, _urlService.Object, new Mock<ISharedLinkInbox>().Object,
            _sharedVideo.Object, _navigation.Object, new Mock<ISongSuggestionService>().Object,
            TestImageStore.PassThrough().Object, new Mock<IPhotoPicker>().Object, new Mock<ISongLyricsService>().Object,
            _messenger, new Mock<IArtistProfileService>().Object);

    private async Task<Dictionary<string, string>> OpenSearchAsync(SongFormViewModel sut)
    {
        await sut.LaunchYouTubeSearchCommand.ExecuteAsync(null);

        var parts = _routes[^1].Split('?', 2);
        Assert.Equal(Routes.YouTubeSearch, parts[0]);
        return parts[1].Split('&').Select(p => p.Split('=', 2)).ToDictionary(p => p[0], p => p[1]);
    }

    private async Task<string> RequestIdOfAsync(SongFormViewModel sut) => (await OpenSearchAsync(sut))["requestId"];

    // [AC] REQ-YTS-01: the starting search is the title and/or artist already set, plus karaoke
    [Theory]
    [InlineData("Rock & Roll", "AC/DC", "Rock & Roll AC/DC karaoke")]
    [InlineData("Patience", "", "Patience karaoke")]
    [InlineData("", "Queen", "Queen karaoke")]
    [InlineData("  ", "", "karaoke")]
    public async Task LaunchYouTubeSearch_PassesTheEscapedSearchText(string title, string artist, string expected)
    {
        var sut = CreateSut();
        sut.SongTitle = title;
        sut.ArtistSearchText = artist;

        var query = await OpenSearchAsync(sut);

        Assert.Equal(Uri.EscapeDataString(expected), query["q"]);
        Assert.NotEmpty(query["requestId"]);
    }

    // [AC] REQ-YTS-01: the artist currently in the form is searched, not the one from navigation
    [Fact]
    public async Task LaunchYouTubeSearch_ArtistChangedAfterNavigation_SearchesTheCurrentArtist()
    {
        var sut = CreateSut();
        sut.ArtistId = 3;
        sut.ArtistName = "Queen";
        sut.InitializeArtistField();
        sut.ArtistSearchText = "Muse";

        var query = await OpenSearchAsync(sut);

        Assert.Equal(Uri.EscapeDataString("Muse karaoke"), query["q"]);
    }

    // [AC] REQ-YTS-04: the page receives the ids already linked or pending
    [Fact]
    public async Task LaunchYouTubeSearch_PassesLinkedAndPendingIds()
    {
        var sut = CreateSut();
        sut.KaraokeUrls.Add(new SongKaraokeUrlDto(OtherVideoId, 7, 0, null, null, DateTime.UtcNow, null, false));
        sut.PasteUrlInput = "https://youtu.be/" + VideoId;
        await sut.AddFromPasteCommand.ExecuteAsync(null);

        var query = await OpenSearchAsync(sut);

        Assert.Equal([OtherVideoId, VideoId], query["added"].Split(',').OrderByDescending(id => id, StringComparer.Ordinal));
    }

    // [AC] REQ-YTS-03: the pick adds one pending link row and changes nothing else in the form
    [Fact]
    public async Task PickedVideo_AddsAPendingRowAndLeavesTheRestOfTheForm()
    {
        var sut = CreateSut();
        sut.CompleteHydration();
        var requestId = await RequestIdOfAsync(sut);
        sut.PasteUrlInput = "half typed";

        _messenger.Send(new YouTubeVideoPickedMessage(requestId, VideoId));

        Assert.Equal(VideoId, Assert.Single(sut.KaraokeUrls).VideoId);
        Assert.True(sut.HasUnsavedChanges);
        Assert.Equal("half typed", sut.PasteUrlInput);
        Assert.Equal(string.Empty, sut.SongTitle);
        Assert.Equal(string.Empty, sut.ArtistSearchText);
        _sharedVideo.Verify(s => s.PrefillAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // [AC] REQ-YTS-04: the same video is not listed twice
    [Fact]
    public async Task PickedVideo_Twice_IsListedOnce()
    {
        var sut = CreateSut();
        var requestId = await RequestIdOfAsync(sut);

        _messenger.Send(new YouTubeVideoPickedMessage(requestId, VideoId));
        _messenger.Send(new YouTubeVideoPickedMessage(requestId, VideoId));

        Assert.Single(sut.KaraokeUrls);
    }

    // [AC] REQ-YTS-06: several videos can be added, also while the form is covered by the search page
    [Fact]
    public async Task PickedVideos_WhileTheFormIsCovered_AreAllPending()
    {
        var sut = CreateSut();
        var requestId = await RequestIdOfAsync(sut);
        sut.StopListeningForSharedLinks();   // what the page does on OnDisappearing

        _messenger.Send(new YouTubeVideoPickedMessage(requestId, VideoId));
        _messenger.Send(new YouTubeVideoPickedMessage(requestId, OtherVideoId));

        Assert.Equal(2, sut.KaraokeUrls.Count);
    }

    // [AC] REQ-YTS-03: a message for another request adds nothing
    [Fact]
    public async Task PickedVideo_ForAnotherForm_IsIgnored()
    {
        var sut = CreateSut();
        var other = CreateSut();
        var otherRequestId = await RequestIdOfAsync(other);

        _messenger.Send(new YouTubeVideoPickedMessage(otherRequestId, VideoId));

        Assert.Empty(sut.KaraokeUrls);
        Assert.Single(other.KaraokeUrls);
    }

    // [AC] REQ-YTS-07: returning to the form (OnAppearing again) keeps the artist the user changed
    [Fact]
    public void InitializeArtistField_OnReturn_KeepsTheUsersArtist()
    {
        var sut = CreateSut();
        sut.ArtistId = 3;
        sut.ArtistName = "Queen";
        sut.InitializeArtistField();
        sut.CompleteHydration();
        sut.ClearArtistCommand.Execute(null);
        sut.ArtistSearchText = "Muse";

        sut.InitializeArtistField();

        Assert.Equal("Muse", sut.ArtistSearchText);
        Assert.Null(sut.SelectedArtistId);
        Assert.False(sut.IsArtistLocked);
    }

    // [AC] REQ-YTS-07: Shell applies the navigation title again on the way back; the typed title stays
    [Fact]
    public void SongTitleQuery_AppliedAgainOnReturn_KeepsTheUsersTitle()
    {
        var sut = CreateSut();
        sut.SongTitleRaw = "Patience";
        Assert.Equal("Patience", sut.SongTitle);
        sut.CompleteHydration();
        sut.SongTitle = "Patience (live)";

        sut.SongTitleRaw = "Patience";

        Assert.Equal("Patience (live)", sut.SongTitle);
    }
}
