using System.IO;
using CommunityToolkit.Mvvm.Messaging;
using MyVocaList.Contracts.DTOs.Venues;
using MyVocaList.Domain.Rules;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.UI.Messages;
using MyVocaList.UI.Services;

namespace MyVocaList.Tests.Unit.ViewModels;

/// <summary>Unsaved-changes guard of the venue form (change 2026-12-02).</summary>
public class VenueFormViewModelUnsavedChangesTests
{
    private const string Stored = "local:venues/aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const string Uploaded = "local:venues/0123456789abcdef0123456789abcdef";

    private readonly Mock<IVenueService> _service = new();
    private readonly Mock<IImageStore> _imageStore = new();
    private readonly Mock<IPhotoPicker> _picker = new();
    private readonly Mock<INavigationService> _navigation = new();
    private readonly WeakReferenceMessenger _messenger = new();

    private static readonly VenuePlace Place = new(-23.5, -46.6, VenueAddress.Empty with { City = "Santos" }, null, "Santos");

    public VenueFormViewModelUnsavedChangesTests()
    {
        _service.Setup(s => s.ValidateNameInput(It.IsAny<string>())).Returns((true, string.Empty));
        _service.Setup(s => s.ValidateAddressInput(It.IsAny<VenueAddress>())).Returns((true, string.Empty, VenueField.None));
        _service.Setup(s => s.SaveVenueAsync(It.IsAny<VenueSaveRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, string.Empty, VenueField.None));
        _service.Setup(s => s.GetVenueForEditAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(
            new VenueEditDto(7, "Blue Note", Stored, new VenueAddress("Main St 1", null, "Campinas", null, null, "Brazil"), -22.9, -47.0));
        _picker.Setup(p => p.PickPhotoAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => new MemoryStream([1, 2, 3]));
        _imageStore.Setup(s => s.ImportAsync(It.IsAny<Stream>(), ImageOwnerKind.Venue, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, string.Empty, Uploaded));
    }

    private VenueFormViewModel CreateSut() =>
        new(_service.Object, new Mock<ISnackbarComponent>().Object, new Mock<ILogger<VenueFormViewModel>>().Object,
            _imageStore.Object, _picker.Object, _messenger,
            new Mock<IVenuePictureLookupService>().Object, new Mock<IRemoteImageFetcher>().Object, _navigation.Object);

    // The mocked load completes synchronously, so the form is filled when this returns.
    private VenueFormViewModel OpenEdit()
    {
        var sut = CreateSut();
        sut.VenueIdRaw = "7";
        sut.VenueNameRaw = "Blue Note";
        Assert.Equal("Campinas", sut.City);
        return sut;
    }

    // [AC] REQ-GUARD-03: stored data loaded on open is not a change
    [Fact]
    public void LoadedForm_NothingTouched_IsClean() => Assert.False(OpenEdit().HasUnsavedChanges);

    // [AC] REQ-GUARD-01: a changed value is an unsaved change
    [Theory]
    [InlineData("name")]
    [InlineData("line1")]
    [InlineData("line2")]
    [InlineData("city")]
    [InlineData("region")]
    [InlineData("postalCode")]
    [InlineData("country")]
    public void LoadedForm_ValueChanged_IsUnsaved(string field)
    {
        var sut = OpenEdit();

        switch (field)
        {
            case "name": sut.VenueName = "Jazz Club"; break;
            case "line1": sut.AddressLine1 = "Other St"; break;
            case "line2": sut.AddressLine2 = "Floor 2"; break;
            case "city": sut.City = "Santos"; break;
            case "region": sut.Region = "SP"; break;
            case "postalCode": sut.PostalCode = "13000"; break;
            default: sut.Country = "Chile"; break;
        }

        Assert.True(sut.HasUnsavedChanges);
    }

    // [AC] REQ-GUARD-01: a chosen picture is an unsaved change
    [Fact]
    public async Task LoadedForm_PicturePicked_IsUnsaved()
    {
        var sut = OpenEdit();

        await sut.PickImageCommand.ExecuteAsync(null);

        Assert.True(sut.HasUnsavedChanges);
    }

    // [AC] REQ-GUARD-01: a removed picture is an unsaved change
    [Fact]
    public void LoadedForm_PictureRemoved_IsUnsaved()
    {
        var sut = OpenEdit();

        sut.RemoveImageCommand.Execute(null);

        Assert.True(sut.HasUnsavedChanges);
    }

    // [AC] REQ-GUARD-01: on a new form any entered value counts
    [Fact]
    public async Task NewForm_NameOrPicture_IsUnsaved()
    {
        var typed = CreateSut();
        Assert.False(typed.HasUnsavedChanges);
        typed.VenueName = "Jazz Club";

        var pictured = CreateSut();
        await pictured.PickImageCommand.ExecuteAsync(null);

        Assert.True(typed.HasUnsavedChanges);
        Assert.True(pictured.HasUnsavedChanges);
    }

    // [AC] REQ-GUARD-02: changing a value back leaves the form clean
    [Fact]
    public void LoadedForm_ValueChangedBack_IsClean()
    {
        var sut = OpenEdit();

        sut.VenueName = "Jazz Club";
        sut.VenueName = "Blue Note";
        sut.AddressLine2 = "x";
        sut.AddressLine2 = string.Empty;

        Assert.False(sut.HasUnsavedChanges);
    }

    // [AC] REQ-GUARD-01: a location picked on the map is an unsaved change
    [Fact]
    public void LoadedForm_PlacePickedOnMap_IsUnsaved()
    {
        var sut = OpenEdit();

        _messenger.Send(new VenuePlacePickedMessage(Place));

        Assert.True(sut.HasUnsavedChanges);
    }

    // [AC] REQ-GUARD-03: the route values applied again on return from the map picker neither overwrite nor reset
    [Fact]
    public void ReturnFromMapPicker_RouteReapplied_KeepsEditsAndBaseline()
    {
        var sut = OpenEdit();
        sut.VenueName = "Jazz Club";
        _messenger.Send(new VenuePlacePickedMessage(Place));

        sut.VenueIdRaw = "7";
        sut.VenueNameRaw = "Blue Note";

        Assert.Equal("Jazz Club", sut.VenueName);
        Assert.True(sut.HasUnsavedChanges);
        _service.Verify(s => s.GetVenueForEditAsync(7, It.IsAny<CancellationToken>()), Times.Once);
    }

    // [AC] REQ-GUARD-07: opening the map picker never asks
    [Fact]
    public async Task PickOnMap_ChangedForm_DoesNotAsk()
    {
        var sut = OpenEdit();
        sut.VenueName = "Jazz Club";

        await sut.PickOnMapCommand.ExecuteAsync(null);

        Assert.False(sut.IsLeaveSheetVisible);
        _navigation.Verify(n => n.GoToAsync(sut.MapPickerRoute), Times.Once);
    }

    // [AC] REQ-GUARD-07: Save never asks
    [Fact]
    public async Task Save_ChangedForm_LeavesWithoutAsking()
    {
        var sut = OpenEdit();
        sut.VenueName = "Jazz Club";

        await sut.SaveCommand.ExecuteAsync(null);

        Assert.False(sut.IsLeaveSheetVisible);
        _navigation.Verify(n => n.GoToAsync(".."), Times.Once);
    }

    // [AC] REQ-GUARD-06: Cancel on a clean form leaves at once
    [Fact]
    public async Task Cancel_CleanForm_LeavesWithoutAsking()
    {
        var sut = OpenEdit();

        await sut.CancelCommand.ExecuteAsync(null);

        Assert.False(sut.IsLeaveSheetVisible);
        _navigation.Verify(n => n.GoToAsync(".."), Times.Once);
    }

    // [AC] REQ-GUARD-05: Keep editing stays with the values intact, Discard leaves
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Cancel_ChangedForm_AsksAndFollowsTheAnswer(bool discard)
    {
        var sut = OpenEdit();
        sut.VenueName = "Jazz Club";

        var cancel = sut.CancelCommand.ExecuteAsync(null);
        Assert.True(sut.IsLeaveSheetVisible);
        _navigation.Verify(n => n.GoToAsync(It.IsAny<string>()), Times.Never);

        if (discard) sut.LeaveFormCommand.Execute(null); else sut.KeepEditingCommand.Execute(null);
        await cancel;

        Assert.False(sut.IsLeaveSheetVisible);
        Assert.Equal("Jazz Club", sut.VenueName);
        _navigation.Verify(n => n.GoToAsync(".."), discard ? Times.Once() : Times.Never());
    }
}
