using MyVocaList.Domain.Rules;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Tests.Infrastructure;
using MyVocaList.UI.Services;

namespace MyVocaList.Tests.Unit.ViewModels;

/// <summary>Unsaved-changes guard of the song form (change 2026-12-02).</summary>
[Collection(DispatcherProviderCollection.Name)]
public class SongFormViewModelUnsavedChangesTests
{
    private const string VideoId = "dQw4w9WgXcQ";
    private const string Link = "https://youtu.be/" + VideoId;
    private const string Stored = "local:songs/aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const string Uploaded = "local:songs/0123456789abcdef0123456789abcdef";

    private readonly Mock<ISongKaraokeUrlService> _urlService = new();
    private readonly Mock<ISharedLinkInbox> _inbox = new();
    private readonly Mock<ISongService> _songService = new();
    private readonly Mock<INavigationService> _navigation = new();
    private readonly Mock<IPhotoPicker> _picker = new();
    private readonly Mock<IImageStore> _imageStore = TestImageStore.PassThrough();

    public SongFormViewModelUnsavedChangesTests()
    {
        _urlService.Setup(u => u.ExtractVideoId(It.IsAny<string>())).Returns(VideoId);
        _urlService.Setup(u => u.GetUrlsForSongAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _songService.Setup(s => s.ValidateTitleInput(It.IsAny<string>())).Returns((true, string.Empty));
        _songService.Setup(s => s.GetSongByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(() => new Song
        {
            Id = 7, ArtistId = 3, Title = "Patience", ImageUrl = Stored,
            OriginalArtist = new Artist { Id = 3, Name = "Guns N' Roses" },
        });
        _picker.Setup(p => p.PickPhotoAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => new MemoryStream([1, 2, 3]));
        _imageStore.Setup(s => s.ImportAsync(It.IsAny<Stream>(), ImageOwnerKind.Song, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, string.Empty, Uploaded));
    }

    private SongFormViewModel CreateSut()
    {
        var sut = new SongFormViewModel(
            new Mock<IArtistService>().Object, _songService.Object, new Mock<ISnackbarComponent>().Object,
            new Mock<ILogger<SongFormViewModel>>().Object, _urlService.Object, _inbox.Object,
            new Mock<ISharedVideoService>().Object, _navigation.Object, new Mock<ISongSuggestionService>().Object,
            _imageStore.Object, _picker.Object, new Mock<ISongLyricsService>().Object,
            new CommunityToolkit.Mvvm.Messaging.WeakReferenceMessenger(), new Mock<IArtistProfileService>().Object);
        sut.CompleteHydration();
        return sut;
    }

    private async Task<SongFormViewModel> OpenEditAsync()
    {
        var sut = CreateSut();
        sut.SongIdRaw = "7";
        for (var i = 0; i < 500 && sut.IsSongLoading; i++) await Task.Delay(10);
        Assert.Equal("Patience", sut.SongTitle);
        return sut;
    }

    // [AC] REQ-GUARD-01: a loaded form with nothing changed has no unsaved changes
    [Fact]
    public async Task LoadedForm_NothingTouched_IsClean() => Assert.False((await OpenEditAsync()).HasUnsavedChanges);

    // [AC] REQ-GUARD-01: a changed text value is an unsaved change
    [Theory]
    [InlineData("title")]
    [InlineData("artist")]
    [InlineData("lyrics")]
    public async Task LoadedForm_ValueChanged_IsUnsaved(string field)
    {
        var sut = await OpenEditAsync();

        if (field == "title") sut.SongTitle = "Don't Cry";
        else if (field == "artist") sut.ArtistSearchText = "Ramones";
        else sut.Lyrics = "When we died";

        Assert.True(sut.HasUnsavedChanges);
    }

    // [AC] REQ-GUARD-01: a chosen picture is an unsaved change
    [Fact]
    public async Task LoadedForm_PicturePicked_IsUnsaved()
    {
        var sut = await OpenEditAsync();

        await sut.PickImageCommand.ExecuteAsync(null);

        Assert.True(sut.HasUnsavedChanges);
    }

    // [AC] REQ-GUARD-01: a removed picture is an unsaved change
    [Fact]
    public async Task LoadedForm_PictureRemoved_IsUnsaved()
    {
        var sut = await OpenEditAsync();

        sut.RemoveImageCommand.Execute(null);

        Assert.True(sut.HasUnsavedChanges);
    }

    // [AC] REQ-GUARD-01: on a new form a chosen picture counts
    [Fact]
    public async Task NewForm_PicturePicked_IsUnsaved()
    {
        var sut = CreateSut();
        Assert.False(sut.HasUnsavedChanges);

        await sut.PickImageCommand.ExecuteAsync(null);

        Assert.True(sut.HasUnsavedChanges);
    }

    // [AC] REQ-GUARD-01: on a new form a pending video link counts
    [Fact]
    public async Task NewForm_PendingVideoLink_IsUnsaved()
    {
        _inbox.Setup(i => i.TakePending()).Returns(Link);
        var sut = CreateSut();

        await sut.ApplyPendingSharedLinkAsync();

        Assert.True(sut.HasUnsavedChanges);
    }

    // [AC] REQ-GUARD-02: changing a value back leaves the form clean
    [Fact]
    public async Task LoadedForm_ValueChangedBack_IsClean()
    {
        var sut = await OpenEditAsync();

        sut.SongTitle = "Don't Cry";
        sut.SongTitle = "Patience";
        sut.Lyrics = "x";
        sut.Lyrics = string.Empty;

        Assert.False(sut.HasUnsavedChanges);
    }

    // [AC] REQ-GUARD-03: an artist the app fills in from navigation is not a change
    [Fact]
    public void NewForm_ArtistFilledByNavigation_IsClean()
    {
        var sut = CreateSut();
        sut.ArtistIdRaw = "3";
        sut.ArtistName = "Guns N' Roses";

        sut.InitializeArtistField();

        Assert.Equal("Guns N' Roses", sut.ArtistSearchText);
        Assert.False(sut.HasUnsavedChanges);
    }

    // [AC] REQ-GUARD-03: lyrics the app looks up and stores while opening are not a change
    [Fact]
    public async Task LoadedForm_LyricsFoundOnOpen_IsClean()
    {
        _songService.Setup(s => s.GetSongByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(new Song
        {
            Id = 7, ArtistId = 3, Title = "Patience", ExternalProvider = "Deezer", ExternalId = "3135556",
            OriginalArtist = new Artist { Id = 3, Name = "Guns N' Roses" },
        });
        _songService.Setup(s => s.EnsureLyricsAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync("Said woman");

        var sut = await OpenEditAsync();
        await sut.LyricsOnOpenTask;

        Assert.Equal("Said woman", sut.Lyrics);
        Assert.False(sut.HasUnsavedChanges);
    }

    // [AC] REQ-GUARD-06: Cancel on a clean form leaves at once
    [Fact]
    public async Task Cancel_CleanForm_LeavesWithoutAsking()
    {
        var sut = await OpenEditAsync();

        await sut.CancelCommand.ExecuteAsync(null);

        Assert.False(sut.IsLeaveSheetVisible);
        _navigation.Verify(n => n.GoToAsync(".."), Times.Once);
    }

    // [AC] REQ-GUARD-04: Cancel on a changed form asks "Discard changes?" before leaving
    [Fact]
    public async Task Cancel_ChangedForm_AsksAndStaysUntilAnswered()
    {
        var sut = await OpenEditAsync();
        sut.SongTitle = "Don't Cry";

        var cancel = sut.CancelCommand.ExecuteAsync(null);

        Assert.True(sut.IsLeaveSheetVisible);
        Assert.Equal("Discard changes?", sut.LeaveQuestion.Title);
        Assert.Equal("Your changes on this page are not saved.", sut.LeaveQuestion.Message);
        Assert.Equal("Discard", sut.LeaveQuestion.DiscardText);
        Assert.Equal("Keep editing", sut.LeaveQuestion.KeepText);
        _navigation.Verify(n => n.GoToAsync(It.IsAny<string>()), Times.Never);

        sut.KeepEditingCommand.Execute(null);
        await cancel;
    }

    // [AC] REQ-GUARD-05: Keep editing stays with the values intact, Discard leaves
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Cancel_ChangedForm_FollowsTheAnswer(bool discard)
    {
        var sut = await OpenEditAsync();
        sut.SongTitle = "Don't Cry";

        var cancel = sut.CancelCommand.ExecuteAsync(null);
        if (discard) sut.LeaveFormCommand.Execute(null); else sut.KeepEditingCommand.Execute(null);
        await cancel;

        Assert.Equal("Don't Cry", sut.SongTitle);
        _navigation.Verify(n => n.GoToAsync(".."), discard ? Times.Once() : Times.Never());
    }

    // [AC] REQ-GUARD-09: the shared-link question keeps its wording
    [Fact]
    public void SharedLinkQuestion_KeepsItsWording()
    {
        var sut = CreateSut();

        _ = ((ISharedLinkForm)sut).ConfirmLeaveAsync();

        Assert.True(sut.IsLeaveSheetVisible);
        Assert.Equal("Discard unsaved changes?", sut.LeaveQuestion.Title);
        Assert.Equal("A shared link opens another song. Your changes to this one will be lost.", sut.LeaveQuestion.Message);
        Assert.Equal("Leave", sut.LeaveQuestion.DiscardText);
        Assert.Equal("Keep editing", sut.LeaveQuestion.KeepText);
        sut.KeepEditingCommand.Execute(null);
    }
}
