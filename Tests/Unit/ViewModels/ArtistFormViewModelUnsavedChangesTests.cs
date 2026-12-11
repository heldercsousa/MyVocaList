using CommunityToolkit.Mvvm.Messaging;
using MyVocaList.Contracts.DTOs;
using MyVocaList.Contracts.DTOs.Suggestions;
using MyVocaList.Domain.Rules;
using MyVocaList.UI.Services;

namespace MyVocaList.Tests.Unit.ViewModels;

/// <summary>The unsaved-changes guard on the artist form (REQ-GUARD-01..07).</summary>
public class ArtistFormViewModelUnsavedChangesTests
{
    private const string Upload = "local:artists/0123456789abcdef0123456789abcdef";
    private const string StoredPic = "local:artists/fedcba9876543210fedcba9876543210";

    private readonly Mock<IArtistService> _serviceMock = new();
    private readonly Mock<INavigationService> _navigationMock = new();
    private readonly Mock<IImageStore> _imageStoreMock = new();
    private readonly Mock<IPhotoPicker> _photoPickerMock = new();
    private readonly Mock<IArtistProfileService> _profileMock = new();
    private readonly Mock<IArtistPhotoLookupQueue> _lookupMock = new();

    public ArtistFormViewModelUnsavedChangesTests()
    {
        _serviceMock.Setup(s => s.ValidateNameInput(It.IsAny<string>())).Returns((true, string.Empty));
        _serviceMock
            .Setup(s => s.SetArtistImageAsync(It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "Picture saved"));
        _lookupMock.Setup(q => q.RunAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, string.Empty, (string?)null));
        _profileMock.Setup(p => p.GetProfileForArtistAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArtistProfileDto(null, null, null, null, null));
        _photoPickerMock.Setup(p => p.PickPhotoAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new MemoryStream([1, 2, 3]));
        _imageStoreMock
            .Setup(s => s.ImportAsync(It.IsAny<Stream>(), ImageOwnerKind.Artist, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, string.Empty, Upload));
    }

    private ArtistFormViewModel CreateSut() =>
        new(_serviceMock.Object, new Mock<ISnackbarComponent>().Object,
            new Mock<ILogger<ArtistFormViewModel>>().Object, new Mock<IMessenger>().Object,
            _navigationMock.Object, new Mock<IArtistSuggestionService>().Object,
            _imageStoreMock.Object, _photoPickerMock.Object, _profileMock.Object, _lookupMock.Object);

    private ArtistFormViewModel AddForm()
    {
        var sut = CreateSut();
        sut.CompleteHydration();
        return sut;
    }

    // The route fills the id and the name before the page ends the hydration window.
    private ArtistFormViewModel EditForm(string? storedImage)
    {
        _serviceMock.Setup(s => s.GetArtistByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Artist { Id = 7, Name = "Metallica", ImageUrl = storedImage });
        var sut = CreateSut();
        sut.ArtistId = 7;
        sut.ArtistName = "Metallica";
        sut.CompleteHydration();
        return sut;
    }

    private static AutocompleteSuggestion Pick(int? localId, bool isRemote) =>
        new("Metallica", string.Empty,
            new ArtistSuggestionDto(localId, "Metallica", "Q15920", "Wikidata", isRemote, null));

    private void VerifyLeft(Times times) => _navigationMock.Verify(n => n.GoToAsync(".."), times);

    [Fact]
    // [AC] REQ-GUARD-01: an untouched new form has no unsaved changes.
    public void HasUnsavedChanges_NewForm_IsFalse() => Assert.False(AddForm().HasUnsavedChanges);

    [Fact]
    // [AC] REQ-GUARD-01: a typed name counts.
    public void HasUnsavedChanges_TypedName_IsTrue()
    {
        var sut = AddForm();

        sut.ArtistName = "Queen";

        Assert.True(sut.HasUnsavedChanges);
    }

    [Fact]
    // [AC] REQ-GUARD-01: a suggestion the user picks counts.
    public async Task HasUnsavedChanges_PickedSuggestion_IsTrue()
    {
        var sut = AddForm();

        await sut.SelectNameCommand.ExecuteAsync(Pick(null, isRemote: true));

        Assert.True(sut.HasUnsavedChanges);
    }

    [Fact]
    // [AC] REQ-GUARD-01: a picture chosen on a new form counts.
    public async Task HasUnsavedChanges_NewFormUpload_IsTrue()
    {
        var sut = AddForm();

        await sut.PickImageCommand.ExecuteAsync(null);

        Assert.True(sut.HasUnsavedChanges);
    }

    [Fact]
    // [AC] REQ-GUARD-01: removing the stored picture counts.
    public void HasUnsavedChanges_RemovedStoredPicture_IsTrue()
    {
        var sut = EditForm(StoredPic);

        sut.RemoveImageCommand.Execute(null);

        Assert.True(sut.HasUnsavedChanges);
    }

    [Fact]
    // [AC] REQ-GUARD-02: a name typed back to the loaded one leaves the form clean.
    public void HasUnsavedChanges_NameReverted_IsFalse()
    {
        var sut = EditForm(null);

        sut.ArtistName = "Metallic";
        sut.ArtistName = "Metallica";

        Assert.False(sut.HasUnsavedChanges);
    }

    [Fact]
    // [AC] REQ-GUARD-02: a picture added and removed again leaves the form clean.
    public async Task HasUnsavedChanges_UploadThenRemove_IsFalse()
    {
        var sut = AddForm();

        await sut.PickImageCommand.ExecuteAsync(null);
        sut.RemoveImageCommand.Execute(null);

        Assert.False(sut.HasUnsavedChanges);
    }

    [Fact]
    // [AC] REQ-GUARD-03: the stored name, picture and description shown on open are not changes.
    public void HasUnsavedChanges_LoadedArtist_IsFalse()
    {
        _profileMock.Setup(p => p.GetProfileForArtistAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArtistProfileDto(null, null, null, "American band", null));

        var sut = EditForm(StoredPic);

        Assert.Equal("American band", sut.ProfileDescription);
        Assert.False(sut.HasUnsavedChanges);
    }

    [Fact]
    // [AC] REQ-GUARD-03: a photo the app looks up for a stored artist is not a change.
    public void HasUnsavedChanges_LookedUpPhoto_IsFalse()
    {
        _serviceMock.SetupSequence(s => s.GetArtistByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Artist { Id = 7, Name = "Metallica" })
            .ReturnsAsync(new Artist { Id = 7, Name = "Metallica", ImageUrl = StoredPic });
        var sut = CreateSut();

        sut.ArtistId = 7;
        sut.ArtistName = "Metallica";
        sut.CompleteHydration();

        Assert.True(sut.HasFormImage);
        Assert.False(sut.HasUnsavedChanges);
    }

    [Fact]
    // [AC] REQ-GUARD-04: Cancel on a changed form asks before leaving.
    public async Task Cancel_ChangedForm_ShowsSheetAndStays()
    {
        var sut = AddForm();
        sut.ArtistName = "Queen";

        var leaving = sut.CancelCommand.ExecuteAsync(null);

        Assert.True(sut.IsLeaveSheetVisible);
        VerifyLeft(Times.Never());

        // Answer the question: xUnit waits for the pending command otherwise.
        sut.KeepEditingCommand.Execute(null);
        await leaving;
    }

    [Fact]
    // [AC] REQ-GUARD-05: "Keep editing" stays on the form with the values intact.
    public async Task Cancel_KeepEditing_StaysWithValues()
    {
        var sut = AddForm();
        sut.ArtistName = "Queen";
        var leaving = sut.CancelCommand.ExecuteAsync(null);

        sut.KeepEditingCommand.Execute(null);
        await leaving;

        Assert.False(sut.IsLeaveSheetVisible);
        Assert.Equal("Queen", sut.ArtistName);
        VerifyLeft(Times.Never());
    }

    [Fact]
    // [AC] REQ-GUARD-05: "Discard" leaves the form.
    public async Task Cancel_Discard_Leaves()
    {
        var sut = AddForm();
        sut.ArtistName = "Queen";
        var leaving = sut.CancelCommand.ExecuteAsync(null);

        sut.LeaveFormCommand.Execute(null);
        await leaving;

        Assert.False(sut.IsLeaveSheetVisible);
        VerifyLeft(Times.Once());
    }

    [Fact]
    // [AC] REQ-GUARD-06: a clean form is left at once.
    public async Task Cancel_CleanForm_LeavesWithoutSheet()
    {
        var sut = EditForm(StoredPic);

        await sut.CancelCommand.ExecuteAsync(null);

        Assert.False(sut.IsLeaveSheetVisible);
        VerifyLeft(Times.Once());
    }

    [Fact]
    // [AC] REQ-GUARD-07: Save never asks.
    public async Task Save_ChangedForm_NeverAsks()
    {
        _serviceMock.Setup(s => s.UpdateArtistAsync(7, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "Artist updated"));
        var sut = EditForm(null);
        sut.ArtistName = "Megadeth";

        await sut.SaveCommand.ExecuteAsync(null);

        Assert.False(sut.IsLeaveSheetVisible);
    }

    [Fact]
    // [AC] REQ-GUARD-07: replacing the form after a duplicate pick never asks.
    public async Task SelectName_LocalPickOnChangedForm_NeverAsks()
    {
        var sut = AddForm();
        sut.ArtistName = "Metal";

        await sut.SelectNameCommand.ExecuteAsync(Pick(5, isRemote: false));

        Assert.False(sut.IsLeaveSheetVisible);
        _navigationMock.Verify(n => n.GoToAsync(It.Is<string>(r => r.Contains("artistId=5"))), Times.Once);
    }

    [Fact]
    // [AC] REQ-GUARD-01: after a Save that created the artist but not its picture, only the picture is unsaved.
    public async Task HasUnsavedChanges_CreatedWithoutPicture_StaysTrueUntilPictureRemoved()
    {
        _serviceMock
            .Setup(s => s.CreateArtistAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "Artist created", new Artist { Id = 7, Name = "Queen" }));
        _serviceMock.Setup(s => s.SetArtistImageAsync(7, Upload, It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, "Could not save the picture"));
        var sut = AddForm();
        sut.ArtistName = "Queen";
        await sut.PickImageCommand.ExecuteAsync(null);

        await sut.SaveCommand.ExecuteAsync(null);

        Assert.True(sut.HasUnsavedChanges);
        sut.RemoveImageCommand.Execute(null);
        Assert.False(sut.HasUnsavedChanges);
    }

    [Fact]
    // [AC] REQ-GUARD-01: a rename already stored by a half-failed Save is no longer unsaved.
    public async Task HasUnsavedChanges_RenameStoredPictureFailed_NameIsNotUnsaved()
    {
        _serviceMock.Setup(s => s.UpdateArtistAsync(7, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "Artist updated"));
        _serviceMock.Setup(s => s.SetArtistImageAsync(7, Upload, It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, "Could not save the picture"));
        var sut = EditForm(null);
        sut.ArtistName = "Megadeth";
        await sut.PickImageCommand.ExecuteAsync(null);

        await sut.SaveCommand.ExecuteAsync(null);
        sut.RemoveImageCommand.Execute(null);

        Assert.False(sut.HasUnsavedChanges);
    }
}
