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
            new Mock<ISnackbarComponent>().Object,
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

    // [AC] REQ-MSRC-24: a shared link in edit mode is not written to the database
    [Fact]
    public async Task SharedLink_EditMode_DoesNotWriteToDatabase()
    {
        var sut = CreateEditSut();

        await sut.ApplyPendingSharedLinkAsync();

        _urlService.Verify(u => u.AddUrlAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // [AC] REQ-MSRC-24: the shared link shows in the URL list as pending and counts as an unsaved change
    [Fact]
    public async Task SharedLink_EditMode_ShowsPendingRowAndMarksFormUnsaved()
    {
        var sut = CreateEditSut();
        Assert.False(sut.HasUnsavedChanges);

        await sut.ApplyPendingSharedLinkAsync();

        Assert.Single(sut.KaraokeUrls, u => u.VideoId == VideoId);
        Assert.True(sut.HasUnsavedChanges);
    }

    // [AC] REQ-MSRC-22: an edit form with nothing changed has no unsaved changes, so a share leaves without asking
    [Fact]
    public void HasUnsavedChanges_FreshlyHydratedEditForm_IsFalse()
    {
        Assert.False(CreateEditSut().HasUnsavedChanges);
    }

    // [AC] REQ-MSRC-22: a typed change makes the form dirty, so a share to another target asks first
    [Fact]
    public void HasUnsavedChanges_AfterTitleEdit_IsTrue()
    {
        var sut = CreateEditSut();

        sut.SongTitle = "Changed";

        Assert.True(sut.HasUnsavedChanges);
    }

    // [AC] REQ-MSRC-22: Keep editing answers false (stay), Leave answers true (discard and navigate)
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ConfirmLeaveAsync_ResolvesWithTheUsersChoice(bool leave)
    {
        var sut = CreateEditSut();

        var decision = sut.ConfirmLeaveAsync();
        Assert.True(sut.IsLeaveSheetVisible);
        if (leave) sut.LeaveFormCommand.Execute(null); else sut.KeepEditingCommand.Execute(null);

        Assert.Equal(leave, await decision);
        Assert.False(sut.IsLeaveSheetVisible);
    }

    // [AC] REQ-MSRC-24: a link already in the list is not added twice
    [Fact]
    public async Task SharedLink_EditMode_SameLinkTwiceIsAddedOnce()
    {
        var sut = CreateEditSut();

        await sut.ApplyPendingSharedLinkAsync();
        await sut.ApplyPendingSharedLinkAsync();

        Assert.Single(sut.KaraokeUrls);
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
