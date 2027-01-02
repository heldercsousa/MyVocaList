using MyVocaList.Contracts.DTOs;
using MyVocaList.Domain.Resolution;
using MyVocaList.Tests.Infrastructure;
using MyVocaList.UI.Services;

namespace MyVocaList.Tests.Unit.ViewModels;

/// <summary>BUG-095 (REQ-MSRC-24): in edit mode a shared or pasted link is pending until Save.</summary>
[Collection(DispatcherProviderCollection.Name)]
public class SongFormViewModelPendingLinkTests
{
    private const string VideoId = "dQw4w9WgXcQ";
    private const string Link = "https://youtu.be/" + VideoId;

    private readonly Mock<ISongKaraokeUrlService> _urlService = new();
    private readonly Mock<ISharedLinkInbox> _inbox = new();
    private readonly Mock<ISongService> _songService = new();
    private readonly Mock<ISnackbarComponent> _snackbar = new();

    private const string AddedMessage = "Video added. Tap Save to keep it.";

    public SongFormViewModelPendingLinkTests()
    {
        _urlService.Setup(u => u.ExtractVideoId(It.IsAny<string>())).Returns(VideoId);
        _inbox.Setup(i => i.TakePending()).Returns(Link);
    }

    private SongFormViewModel CreateEditSut()
    {
        var sut = new SongFormViewModel(
            new Mock<IArtistService>().Object,
            _songService.Object,
            _snackbar.Object,
            new Mock<ILogger<SongFormViewModel>>().Object,
            _urlService.Object,
            _inbox.Object,
            new Mock<ISharedVideoService>().Object,
            new Mock<INavigationService>().Object,
            new Mock<ISongSuggestionService>().Object,
            TestImageStore.PassThrough().Object,
            new Mock<IPhotoPicker>().Object,
            new Mock<ISongLyricsService>().Object, new CommunityToolkit.Mvvm.Messaging.WeakReferenceMessenger(), new Mock<IArtistProfileService>().Object);
        sut.SongId = 7;
        sut.CompleteHydration();
        return sut;
    }

    // [AC] REQ-MSRC-24: the shared link is not written to the database; it shows in the URL list as pending and counts as an unsaved change,
    // and a share that adds a video says it was added and Save is needed (REQ-SVF-01)
    [Fact]
    public async Task SharedLink_EditMode_ShowsPendingRowAndMarksFormUnsaved()
    {
        var sut = CreateEditSut();
        Assert.False(sut.HasUnsavedChanges);

        await sut.ApplyPendingSharedLinkAsync();

        _urlService.Verify(u => u.AddUrlAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Single(sut.KaraokeUrls, u => u.VideoId == VideoId);
        Assert.True(sut.HasUnsavedChanges);
        _snackbar.Verify(s => s.ShowSuccessAsync(AddedMessage), Times.Once);
    }

    // [AC] REQ-MSRC-24: a link already in the list is not added twice, and a share of it shows no added message (REQ-SVF-02)
    [Fact]
    public async Task SharedLink_EditMode_SameLinkTwiceIsAddedOnce()
    {
        var sut = CreateEditSut();

        await sut.ApplyPendingSharedLinkAsync();
        Assert.Single(sut.KaraokeUrls);
        _snackbar.Invocations.Clear();

        await sut.ApplyPendingSharedLinkAsync();

        Assert.Single(sut.KaraokeUrls);
        _snackbar.Verify(s => s.ShowSuccessAsync(AddedMessage), Times.Never);
    }

    // [AC] REQ-SVF-02: a shared link that is not a video adds nothing and shows no message
    [Fact]
    public async Task SharedLink_NotAVideo_ShowsNoAddedMessage()
    {
        _urlService.Setup(u => u.ExtractVideoId(It.IsAny<string>())).Returns((string)null);
        var sut = CreateEditSut();

        await sut.ApplyPendingSharedLinkAsync();

        Assert.Empty(sut.KaraokeUrls);
        _snackbar.Verify(s => s.ShowSuccessAsync(AddedMessage), Times.Never);
    }

    // [AC] REQ-MSRC-22: BUG-101: ResetForm clears the left form: song, title, artist, lyrics, links and the unsaved flag
    [Fact]
    public async Task ResetForm_AfterEditsAndPendingLink_LeavesACleanForm()
    {
        var sut = CreateEditSut();
        sut.SongTitle = "Don't Cry";
        sut.ArtistSearchText = "Guns N' Roses";
        sut.Lyrics = "When we died...";
        await sut.ApplyPendingSharedLinkAsync();
        Assert.True(sut.HasUnsavedChanges);

        sut.ResetForm();

        Assert.Null(sut.SongId);
        Assert.False(sut.IsEditMode);
        Assert.Equal(string.Empty, sut.SongTitle);
        Assert.Equal(string.Empty, sut.ArtistSearchText);
        Assert.True(string.IsNullOrEmpty(sut.Lyrics));
        Assert.Empty(sut.KaraokeUrls);
        Assert.False(sut.HasUnsavedChanges);
        Assert.False(sut.IsVideoIdAdded(VideoId));
    }
}
