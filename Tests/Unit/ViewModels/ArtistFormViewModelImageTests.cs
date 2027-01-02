using MyVocaList.Contracts.DTOs;
using CommunityToolkit.Mvvm.Messaging;
using MyVocaList.Contracts.DTOs.Suggestions;
using MyVocaList.Domain.Rules;
using MyVocaList.UI.Services;

namespace MyVocaList.Tests.Unit.ViewModels;

/// <summary>
/// The artist form picture and the Name options' avatars (REQ-PIC-05, 10, 16, 34..37). The image store is
/// mocked: a display source is written as "<c>size:reference</c>", so a test can see which reference and
/// which size the ViewModel resolved.
/// </summary>
public class ArtistFormViewModelImageTests
{
    private const string DeezerPic = "https://img.test/artist.jpg";
    private const string Upload = "local:artists/0123456789abcdef0123456789abcdef";
    private const string StoredPic = "local:artists/fedcba9876543210fedcba9876543210";
    private const string ArtistPlaceholder = "account_circle_outlined";
    private const string PickFailed = "Could not use this picture.";

    private readonly Mock<IArtistService> _serviceMock = new();
    private readonly Mock<ISnackbarComponent> _snackMock = new();
    private readonly Mock<INavigationService> _navigationMock = new();
    private readonly Mock<IArtistSuggestionService> _suggestionsMock = new();
    private readonly Mock<IImageStore> _imageStoreMock = new();
    private readonly Mock<IPhotoPicker> _photoPickerMock = new();
    private readonly Mock<IArtistProfileService> _profileMock = new();
    private readonly Mock<IArtistPhotoLookupQueue> _lookupMock = new();

    public ArtistFormViewModelImageTests()
    {
        _imageStoreMock
            .Setup(s => s.ResolveDisplaySource(It.IsAny<string?>(), It.IsAny<ImageSize>()))
            .Returns((string? reference, ImageSize size) => reference is null ? null : $"{size}:{reference}");
        _serviceMock.Setup(s => s.ValidateNameInput(It.IsAny<string>())).Returns((true, string.Empty));
        _serviceMock
            .Setup(s => s.SetArtistImageAsync(It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "Picture saved"));
        _lookupMock.Setup(q => q.RunAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, string.Empty, (string?)null));
        _profileMock.Setup(p => p.GetProfileForArtistAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArtistProfileDto(null, null, null, null, null));
    }

    private ArtistFormViewModel CreateSut(int? artistId = null)
    {
        var sut = new ArtistFormViewModel(
            _serviceMock.Object, _snackMock.Object, new Mock<ILogger<ArtistFormViewModel>>().Object,
            new Mock<IMessenger>().Object, _navigationMock.Object, _suggestionsMock.Object,
            _imageStoreMock.Object, _photoPickerMock.Object, _profileMock.Object,
            _lookupMock.Object);
        if (artistId.HasValue)
            sut.ArtistId = artistId;
        sut.CompleteHydration();
        return sut;
    }

    private static ArtistSuggestionDto LocalArtist(int id, string name, string? image) =>
        new(id, name, null, null, false, image);

    private static ArtistSuggestionDto RemoteArtist(string name, string? image) =>
        new(null, name, "dz-9", "Deezer", true, image);

    private static AutocompleteSuggestion Pick(ArtistSuggestionDto dto) => new(dto.Name, string.Empty, dto);

    private void PickerReturnsPhoto() =>
        _photoPickerMock.Setup(p => p.PickPhotoAsync(It.IsAny<CancellationToken>()))
                        .ReturnsAsync(() => new MemoryStream([1, 2, 3]));

    private void ImportReturns(bool success, string message, string? reference) =>
        _imageStoreMock
            .Setup(s => s.ImportAsync(It.IsAny<Stream>(), ImageOwnerKind.Artist, It.IsAny<CancellationToken>()))
            .ReturnsAsync((success, message, reference));

    private async Task UploadAsync(ArtistFormViewModel sut)
    {
        PickerReturnsPhoto();
        ImportReturns(true, string.Empty, Upload);
        await sut.PickImageCommand.ExecuteAsync(null);
    }

    private void CreateSucceeds(int newId = 42) =>
        _serviceMock
            .Setup(s => s.CreateArtistAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string name, string? _, string? _, CancellationToken _) =>
                (true, "Artist created", new Artist { Id = newId, Name = name }));

    private void UpdateSucceeds(int id) =>
        _serviceMock.Setup(s => s.UpdateArtistAsync(id, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync((true, "Artist updated"));

    private void StoredArtist(int id, string? image) =>
        _serviceMock.Setup(s => s.GetArtistByIdAsync(id, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new Artist { Id = id, Name = "Metallica", ImageUrl = image });

    private void SetupNameSearch(IReadOnlyList<ArtistSuggestionDto> local, params ArtistSuggestionDto[] remote)
    {
        _suggestionsMock.Setup(s => s.SearchNameLocalAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                        .ReturnsAsync(local);
        _suggestionsMock.Setup(s => s.SearchNameRemoteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                        .ReturnsAsync(new ArtistRemoteSearchResult(remote, RemoteSearchStatus.Ok));
    }

    private void VerifyNoImageStored() =>
        _serviceMock.Verify(
            s => s.SetArtistImageAsync(It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()),
            Times.Never);

    // ── Name options show the avatar (REQ-PIC-34) ──────────────────────────────

    [Theory]
    // [AC] REQ-PIC-34: a Name option shows a leading avatar; a local or Deezer picture resolves to the thumbnail size, and no picture leaves the placeholder only.
    [InlineData(false, StoredPic)]
    [InlineData(true, DeezerPic)]
    [InlineData(false, null)]
    public async Task NameOptionSource_Row_Avatar(bool remote, string? picture)
    {
        var sut = CreateSut();
        if (remote)
            SetupNameSearch([], RemoteArtist("Metallica Tribute", picture));
        else
            SetupNameSearch([LocalArtist(5, "Metallica", picture)]);

        var options = await sut.NameOptionSource.SearchAsync("metallica", CancellationToken.None);

        var option = Assert.Single(options);
        Assert.Equal(AutocompleteLeadingKind.Avatar, option.LeadingKind);
        Assert.Equal(picture is null ? null : $"{ImageSize.Thumbnail}:{picture}", option.ImageUrl);
        Assert.Equal(ArtistPlaceholder, option.PlaceholderIcon);
    }

    // ── Size hint (REQ-PIC-16) ─────────────────────────────────────────────────

    // ── Upload (REQ-PIC-05, 10) ────────────────────────────────────────────────

    [Fact]
    // [AC] REQ-PIC-05: cancelling the pick changes nothing.
    public async Task PickImage_Cancelled_ChangesNothing()
    {
        var sut = CreateSut();
        _photoPickerMock.Setup(p => p.PickPhotoAsync(It.IsAny<CancellationToken>())).ReturnsAsync((Stream?)null);

        await sut.PickImageCommand.ExecuteAsync(null);

        Assert.False(sut.HasFormImage);
        _imageStoreMock.Verify(
            s => s.ImportAsync(It.IsAny<Stream>(), It.IsAny<ImageOwnerKind>(), It.IsAny<CancellationToken>()), Times.Never);
        _snackMock.Verify(s => s.ShowErrorAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    // [AC] REQ-PIC-10: an unusable photo shows the message and leaves the form picture unchanged.
    public async Task PickImage_ImportFails_ShowsMessageAndKeepsFormPicture()
    {
        var sut = CreateSut();
        await UploadAsync(sut);
        ImportReturns(false, PickFailed, null);

        await sut.PickImageCommand.ExecuteAsync(null);

        _snackMock.Verify(s => s.ShowErrorAsync(PickFailed), Times.Once);
        Assert.True(sut.HasFormImage);
        Assert.Equal($"{ImageSize.Large}:{Upload}", sut.FormImageSource);
        Assert.Equal($"{ImageSize.Thumbnail}:{Upload}", sut.FormImageThumbnailSource);
        Assert.False(sut.IsImageBusy);
    }

    // ── The artist's form picture (REQ-PIC-35) ─────────────────────────────────

    // ── Save stores the artist picture (REQ-PIC-36) ────────────────────────────

    [Fact]
    // [AC] REQ-PIC-36: add mode, the new artist's picture is the form picture (an upload).
    public async Task Save_AddModeWithUpload_StoresTheUploadOnTheNewArtist()
    {
        var sut = CreateSut();
        sut.ArtistName = "Metallica";
        await UploadAsync(sut);
        CreateSucceeds(newId: 42);

        await sut.SaveCommand.ExecuteAsync(null);

        _serviceMock.Verify(s => s.SetArtistImageAsync(42, Upload, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    // [AC] REQ-PIC-36: edit mode, an untouched picture is not stored again.
    public async Task Save_EditModeUntouchedPicture_StoresNoPicture()
    {
        StoredArtist(5, StoredPic);
        var sut = CreateSut(artistId: 5);
        sut.ArtistName = "Metallica Live";
        UpdateSucceeds(5);

        await sut.SaveCommand.ExecuteAsync(null);

        _serviceMock.Verify(s => s.UpdateArtistAsync(5, "Metallica Live", It.IsAny<CancellationToken>()), Times.Once);
        VerifyNoImageStored();
    }

    [Fact]
    // [AC] REQ-PIC-36: edit mode, an uploaded picture is stored on the artist.
    public async Task Save_EditModeUpload_StoresTheUpload()
    {
        StoredArtist(5, StoredPic);
        var sut = CreateSut(artistId: 5);
        sut.ArtistName = "Metallica";
        await UploadAsync(sut);
        Assert.Equal($"{ImageSize.Large}:{Upload}", sut.FormImageSource);
        UpdateSucceeds(5);

        await sut.SaveCommand.ExecuteAsync(null);

        _serviceMock.Verify(s => s.SetArtistImageAsync(5, Upload, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    // [AC] REQ-PIC-36: edit mode, a removed picture is stored as no picture.
    public async Task Save_EditModeRemove_StoresNull()
    {
        StoredArtist(5, StoredPic);
        var sut = CreateSut(artistId: 5);
        sut.ArtistName = "Metallica";
        sut.RemoveImageCommand.Execute(null);
        Assert.False(sut.HasFormImage);
        Assert.Null(sut.FormImageSource);
        UpdateSucceeds(5);

        await sut.SaveCommand.ExecuteAsync(null);

        _serviceMock.Verify(s => s.SetArtistImageAsync(5, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    // [AC] REQ-PIC-36: a failed Save stores nothing and keeps the form picture (add mode: the create fails; edit mode: the update fails).
    [InlineData(false)]
    [InlineData(true)]
    public async Task Save_Fails_StoresNoPicture(bool editMode)
    {
        if (editMode)
            StoredArtist(5, StoredPic);
        var sut = CreateSut(artistId: editMode ? 5 : null);
        sut.ArtistName = "Metallica";
        await UploadAsync(sut);
        if (editMode)
            _serviceMock.Setup(s => s.UpdateArtistAsync(5, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                        .ReturnsAsync((false, "An artist with this name already exists"));
        else
            _serviceMock
                .Setup(s => s.CreateArtistAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((false, "An artist with this name already exists", (Artist?)null));

        await sut.SaveCommand.ExecuteAsync(null);

        VerifyNoImageStored();
        Assert.Equal($"{ImageSize.Large}:{Upload}", sut.FormImageSource);
    }

    [Fact]
    // [AC] REQ-PIC-36: when storing the picture fails, its message shows and the form stays open in edit mode keeping the picture;
    // the next Save updates the created artist and stores the picture.
    public async Task Save_StoringPictureFails_NextSaveRetries()
    {
        var sut = CreateSut();
        sut.ArtistName = "Metallica";
        await UploadAsync(sut);
        CreateSucceeds(newId: 42);
        _serviceMock.SetupSequence(s => s.SetArtistImageAsync(42, Upload, It.IsAny<CancellationToken>()))
                    .ReturnsAsync((false, "Artist not found"))
                    .ReturnsAsync((true, "Picture saved"));

        await sut.SaveCommand.ExecuteAsync(null);

        _snackMock.Verify(s => s.ShowErrorAsync("Artist not found"), Times.Once);
        _snackMock.Verify(s => s.ShowSuccessAsync(It.IsAny<string>()), Times.Never);
        Assert.True(sut.IsEditMode);
        Assert.Equal(42, sut.ArtistId);
        Assert.Equal($"{ImageSize.Large}:{Upload}", sut.FormImageSource);

        UpdateSucceeds(42);
        await sut.SaveCommand.ExecuteAsync(null);

        _serviceMock.Verify(s => s.UpdateArtistAsync(42, "Metallica", It.IsAny<CancellationToken>()), Times.Once);
        _serviceMock.Verify(s => s.SetArtistImageAsync(42, Upload, It.IsAny<CancellationToken>()), Times.Exactly(2));
        _serviceMock.Verify(
            s => s.CreateArtistAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // ── Name as tap-to-edit text (REQ-PIC-37) ──────────────────────────────────

    [Fact]
    // [AC] REQ-PIC-37: a released Deezer Name changed before Save drops the Deezer picture.
    public async Task Save_ReleasedDeezerNameChanged_StoresNoPicture()
    {
        var sut = CreateSut();
        await sut.SelectNameCommand.ExecuteAsync(Pick(RemoteArtist("Metallica Tribute", DeezerPic)));
        sut.IsNameLocked = false;
        sut.ArtistName = "Metallica Tribute Band";
        CreateSucceeds(newId: 42);

        await sut.SaveCommand.ExecuteAsync(null);

        VerifyNoImageStored();
        Assert.False(sut.HasFormImage);
    }

    [Fact]
    // [AC] REQ-PIC-37: a changed released Name still keeps an uploaded picture.
    public async Task Save_ReleasedDeezerNameChangedWithUpload_StoresTheUpload()
    {
        var sut = CreateSut();
        await sut.SelectNameCommand.ExecuteAsync(Pick(RemoteArtist("Metallica Tribute", DeezerPic)));
        await UploadAsync(sut);
        sut.IsNameLocked = false;
        sut.ArtistName = "Metallica Tribute Band";
        CreateSucceeds(newId: 42);

        await sut.SaveCommand.ExecuteAsync(null);

        _serviceMock.Verify(s => s.SetArtistImageAsync(42, Upload, It.IsAny<CancellationToken>()), Times.Once);
    }

    // ── Photo preview and credit (REQ-WIKI-13, REQ-WIKI-14) ────────────────────

    private const string CommonsPic = "https://commons.test/queen.jpg";
    private const string Credit = "Jane Doe, CC BY-SA 4.0";
    private const string License = "https://license.test/by-sa";

    private static ArtistSuggestionDto WikidataQueen() => new(null, "Queen", "Q15862", "Wikidata", true);

    private static ArtistPictureDto Commons() => new(CommonsPic, Credit, License);

    private void PreviewReturns(string name, string? wikidataId, ArtistPictureDto? picture) =>
        _profileMock.Setup(p => p.PreviewAsync(null, name, wikidataId, It.IsAny<CancellationToken>())).ReturnsAsync(picture);

    [Fact]
    // [AC] REQ-WIKI-13: a picked artist's photo shows before Save, is not a form picture and is not saved.
    public async Task Preview_Pick_ShowsPhotoNotSaved()
    {
        PreviewReturns("Queen", "Q15862", Commons());
        CreateSucceeds();
        var sut = CreateSut();

        await sut.SelectNameCommand.ExecuteAsync(Pick(WikidataQueen()));
        await sut.ArtistPreviewTask;

        Assert.Equal($"{ImageSize.Large}:{CommonsPic}", sut.FormDisplayImageSource);
        Assert.Equal($"{ImageSize.Thumbnail}:{CommonsPic}", sut.FormDisplayThumbnailSource);
        Assert.False(sut.HasFormImage);   // nothing to remove before Save

        await sut.SaveCommand.ExecuteAsync(null);

        VerifyNoImageStored();
    }

    [Fact]
    // [AC] REQ-IMGH-01: the helper line is one short line; a preview picture hides it, and a changed name drops the preview and brings it back.
    public async Task Preview_ShownThenNameChanged()
    {
        PreviewReturns("Queen", "Q15862", Commons());
        var sut = CreateSut();
        var changed = new List<string?>();
        sut.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        Assert.Equal("Tap to add a picture.", sut.ImageHintText);

        await sut.SelectNameCommand.ExecuteAsync(Pick(WikidataQueen()));
        await sut.ArtistPreviewTask;

        Assert.Equal(string.Empty, sut.ImageHintText);
        Assert.Contains(nameof(sut.ImageHintText), changed);

        sut.ArtistName = "Queens";

        Assert.Equal("Tap to add a picture.", sut.ImageHintText);
        Assert.Null(sut.FormDisplayImageSource);
    }

    [Fact]
    // [AC] REQ-WIKI-13: a typed name is previewed when the field loses focus.
    public async Task Preview_TypedThenBlur_Shows()
    {
        PreviewReturns("Queen", null, Commons());
        var sut = CreateSut();
        sut.ArtistName = " Queen ";

        sut.ValidateNameCommand.Execute(null);
        await sut.ArtistPreviewTask;

        Assert.Equal($"{ImageSize.Large}:{CommonsPic}", sut.FormDisplayImageSource);
    }

    [Fact]
    // [AC] REQ-WIKI-13: a late answer for a previous artist is ignored.
    public async Task Preview_LateAnswer_Ignored()
    {
        var late = new TaskCompletionSource<ArtistPictureDto?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _profileMock.Setup(p => p.PreviewAsync(null, "Queen", "Q15862", It.IsAny<CancellationToken>())).Returns(late.Task);
        var sut = CreateSut();
        await sut.SelectNameCommand.ExecuteAsync(Pick(WikidataQueen()));
        var previous = sut.ArtistPreviewTask;

        sut.ClearNameCommand.Execute(null);
        late.SetResult(Commons());
        await previous;

        Assert.Null(sut.FormDisplayImageSource);
        Assert.False(sut.HasPhotoCredit);
    }

    [Fact]
    // [AC] REQ-WIKI-13: an uploaded picture is shown instead of any preview.
    public async Task Preview_UploadWins()
    {
        PreviewReturns("Queen", "Q15862", Commons());
        var sut = CreateSut();
        await UploadAsync(sut);

        await sut.SelectNameCommand.ExecuteAsync(Pick(WikidataQueen()));
        await sut.ArtistPreviewTask;

        Assert.Equal($"{ImageSize.Large}:{Upload}", sut.FormDisplayImageSource);
        Assert.Equal($"{ImageSize.Large}:{Upload}", sut.FormImageSource);

        sut.ClearNameCommand.Execute(null);

        Assert.Equal($"{ImageSize.Large}:{Upload}", sut.FormImageSource);
    }

    [Fact]
    // [AC] REQ-WIKI-14: the credit shows under a Commons preview and is hidden under an upload.
    public async Task Credit_CommonsShown_UploadHidden()
    {
        PreviewReturns("Queen", "Q15862", Commons());
        var sut = CreateSut();
        await sut.SelectNameCommand.ExecuteAsync(Pick(WikidataQueen()));
        await sut.ArtistPreviewTask;

        Assert.Equal(Credit, sut.PhotoCreditText);
        Assert.Equal(License, sut.PhotoLicenseUrl);
        Assert.True(sut.HasPhotoCredit);
        Assert.True(sut.HasPhotoLicenseUrl);

        await UploadAsync(sut);

        Assert.False(sut.HasPhotoCredit);
        Assert.False(sut.HasPhotoLicenseUrl);
    }

    [Fact]
    // [AC] REQ-WIKI-14: edit mode shows the stored artist's credit, and none once the picture is removed.
    public void Credit_EditModeStoredPhoto_ShownUntilRemoved()
    {
        _serviceMock.Setup(s => s.GetArtistByIdAsync(5, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new Artist { Id = 5, Name = "Queen", ImageUrl = StoredPic, PhotoCredit = Credit, PhotoLicenseUrl = License });
        var sut = CreateSut(artistId: 5);

        Assert.Equal(Credit, sut.PhotoCreditText);
        Assert.Equal(License, sut.PhotoLicenseUrl);
        Assert.Equal($"{ImageSize.Large}:{StoredPic}", sut.FormDisplayImageSource);
        Assert.True(sut.HasFormImage);
        Assert.Equal($"{ImageSize.Large}:{StoredPic}", sut.FormImageSource);

        sut.RemoveImageCommand.Execute(null);

        Assert.False(sut.HasPhotoCredit);
        Assert.False(sut.HasPhotoLicenseUrl);
        Assert.Null(sut.FormDisplayImageSource);
        Assert.False(sut.HasFormImage);
        Assert.Null(sut.FormImageSource);
    }
}
