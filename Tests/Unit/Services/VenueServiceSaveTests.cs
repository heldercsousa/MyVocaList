using MyVocaList.Contracts.DTOs.Venues;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

public class VenueServiceSaveTests
{
    private const string ValidLocalReference = "local:venues/0123456789abcdef0123456789abcdef";
    private const string OtherLocalReference = "local:venues/fedcba9876543210fedcba9876543210";

    private readonly Mock<IVenueRepository> _repoMock = new();
    private readonly Mock<ILogger<VenueService>> _loggerMock = new();
    private Venue? _added;
    private Venue? _updated;

    public VenueServiceSaveTests()
    {
        _repoMock.Setup(r => r.NameAndAddressExistsAsync(
                    It.IsAny<string>(), It.IsAny<VenueAddress>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
                 .ReturnsAsync(false);
        _repoMock.Setup(r => r.AddAsync(It.IsAny<Venue>()))
                 .Callback<Venue>(v => _added = v)
                 .Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.UpdateAsync(It.IsAny<Venue>()))
                 .Callback<Venue>(v => _updated = v)
                 .Returns(Task.CompletedTask);
    }

    // The service takes IUnitOfWork; PassthroughUnitOfWork runs each wrapped body inline against this mock.
    private VenueService CreateSut() => new(
        _repoMock.Object,
        PassthroughUnitOfWork.Over(_repoMock),
        _loggerMock.Object);

    private static VenueAddress Addr(
        string? line1 = null, string? line2 = null, string? city = null,
        string? region = null, string? postalCode = null, string? country = null)
        => new(line1, line2, city, region, postalCode, country);

    private static VenueSaveRequest AddRequest(
        string name = "New Venue", VenueAddress? address = null,
        double? latitude = null, double? longitude = null, string? image = null)
        => new(null, name, address ?? VenueAddress.Empty, latitude, longitude, image, false);

    private static VenueSaveRequest EditRequest(
        string name = "Jazz Club", VenueAddress? address = null, double? latitude = null,
        double? longitude = null, string? image = null, bool imageChanged = false, int id = 1)
        => new(id, name, address ?? VenueAddress.Empty, latitude, longitude, image, imageChanged);

    private static Venue StoredVenue(int id = 1, string name = "Jazz Club") => new()
    {
        Id = id,
        Name = name,
        ImageUrl = OtherLocalReference,
        AddressLine1 = "Rua Augusta, 100",
        AddressLine2 = "Loja 2",
        City = "São Paulo",
        Region = "SP",
        PostalCode = "01304-001",
        Country = "Brasil",
        Latitude = -23.55,
        Longitude = -46.65,
    };

    // ── Name limit and counter (REQ-VEN-22) ───────────────────────────────────

    // [AC] REQ-VEN-22: a name of 60 characters is accepted; a name of 61 characters is refused on Name before the repository is queried.
    [Theory]
    [InlineData(60, true, "")]
    [InlineData(61, false, "Name is too long. Maximum 60 characters.")]
    public async Task NameLimit_AtBoundary_AcceptedOrRefusedBeforeRepository(int length, bool accepted, string expectedMessage)
    {
        var sut = CreateSut();
        var name = new string('x', length);

        var (isValid, message) = sut.ValidateNameInput(name);
        var result = await sut.SaveVenueAsync(AddRequest(name: name));

        Assert.Equal(accepted, isValid);
        Assert.Equal(expectedMessage, message);
        Assert.Equal(accepted, result.success);
        Assert.Equal(accepted ? VenueField.None : VenueField.Name, result.field);
        _repoMock.Verify(r => r.NameAndAddressExistsAsync(
            It.IsAny<string>(), It.IsAny<VenueAddress>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            accepted ? Times.Once : Times.Never);
        _repoMock.Verify(r => r.AddAsync(It.IsAny<Venue>()), accepted ? Times.Once : Times.Never);
    }

    [Fact]
    // [AC] REQ-VEN-22: the character counter is hidden at 50 characters.
    public void ShouldShowCharacterCounter_At50_IsHidden()
    {
        var sut = CreateSut();

        Assert.False(sut.ShouldShowCharacterCounter(50));
    }

    [Fact]
    // [AC] REQ-VEN-22: the character counter appears above 50 characters.
    public void ShouldShowCharacterCounter_At51_IsShown()
    {
        var sut = CreateSut();

        Assert.True(sut.ShouldShowCharacterCounter(51));
    }

    [Fact]
    // [AC] REQ-VEN-22: no warning colour at 55 characters.
    public void GetCharacterCounterInfo_At55_IsNotWarning()
    {
        var sut = CreateSut();

        var (_, isWarning, _) = sut.GetCharacterCounterInfo(55);

        Assert.False(isWarning);
    }

    [Fact]
    // [AC] REQ-VEN-22: the warning colour starts at 56 characters.
    public void GetCharacterCounterInfo_At56_IsWarning()
    {
        var sut = CreateSut();

        var (_, isWarning, _) = sut.GetCharacterCounterInfo(56);

        Assert.True(isWarning);
    }

    // ── SaveVenueAsync: step order and field routing ─────────────────────────

    [Fact]
    // [AC] REQ-VEN-14: an address with only a country is refused on Street address.
    public async Task SaveVenueAsync_CountryOnly_RefusedOnStreetAddress()
    {
        var sut = CreateSut();

        var result = await sut.SaveVenueAsync(AddRequest(address: Addr(country: "Brasil")));

        Assert.Equal((false, "Street address is required.", VenueField.AddressLine1), result);
        _repoMock.Verify(r => r.AddAsync(It.IsAny<Venue>()), Times.Never);
        _repoMock.Verify(r => r.UpdateAsync(It.IsAny<Venue>()), Times.Never);
    }

    [Fact]
    // [AC] REQ-VEN-41: a name and address pair already stored is refused on Name with the address message.
    public async Task SaveVenueAsync_NameAndAddressPairExists_RefusedOnNameWithAddressMessage()
    {
        _repoMock.Setup(r => r.NameAndAddressExistsAsync(
                    It.IsAny<string>(), It.IsAny<VenueAddress>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
                 .ReturnsAsync(true);
        var sut = CreateSut();
        var address = Addr(line1: "Rua Augusta, 100", city: "São Paulo");

        var result = await sut.SaveVenueAsync(AddRequest(name: "Jazz Club", address: address));

        Assert.Equal((false, "There is another venue registered with this name at this address", VenueField.Name), result);
        _repoMock.Verify(r => r.AddAsync(It.IsAny<Venue>()), Times.Never);
    }

    // ── SaveVenueAsync: add mode ─────────────────────────────────────────────

    [Fact]
    // [AC] REQ-VEN-13: a venue saves with an empty address.
    // [AC] REQ-VEN-44: an empty address runs the pair check with the empty address, and saves when no venue has the same name.
    public async Task SaveVenueAsync_EmptyAddress_RunsPairCheckWithEmptyAddressAndSaves()
    {
        var sut = CreateSut();

        var result = await sut.SaveVenueAsync(AddRequest(address: VenueAddress.Empty));

        Assert.True(result.success);
        Assert.Equal(VenueField.None, result.field);
        Assert.NotNull(_added);
        _repoMock.Verify(r => r.NameAndAddressExistsAsync(
            "New Venue", VenueAddress.Empty, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    // [AC] REQ-VEN-16: address fields are stored trimmed and blank fields as null.
    public async Task SaveVenueAsync_AddMode_AddressStoredTrimmedWithBlanksAsNull()
    {
        var sut = CreateSut();
        var address = Addr(line1: "  Rua Augusta, 100 ", line2: "   ", city: "São Paulo",
                           region: " SP ", postalCode: "", country: "Brasil ");

        await sut.SaveVenueAsync(AddRequest(address: address));

        Assert.NotNull(_added);
        Assert.Equal("Rua Augusta, 100", _added!.AddressLine1);
        Assert.Null(_added.AddressLine2);
        Assert.Equal("São Paulo", _added.City);
        Assert.Equal("SP", _added.Region);
        Assert.Null(_added.PostalCode);
        Assert.Equal("Brasil", _added.Country);
    }

    [Fact]
    // [AC] REQ-VEN-10: a valid local picture reference is kept on add.
    public async Task SaveVenueAsync_AddMode_ValidImageReference_IsKept()
    {
        var sut = CreateSut();

        await sut.SaveVenueAsync(AddRequest(image: ValidLocalReference));

        Assert.NotNull(_added);
        Assert.Equal(ValidLocalReference, _added!.ImageUrl);
    }

    // [AC] REQ-VEN-03: a malformed local reference is stored as null. [AC] REQ-VEN-33: a latitude without a longitude, or outside -90..90, is stored as both null; valid coordinates are stored.
    [Theory]
    [InlineData("local:venues/../../x", null, null, null, null, null)]
    [InlineData(null, 45.0, null, null, null, null)]
    [InlineData(null, 91.0, 10.0, null, null, null)]
    [InlineData(null, -23.55, -46.65, null, -23.55, -46.65)]
    public async Task SaveVenueAsync_AddMode_InvalidImageOrCoordinates_StoredAsNullOrKept(
        string? image, double? latitude, double? longitude,
        string? expectedImage, double? expectedLatitude, double? expectedLongitude)
    {
        var sut = CreateSut();

        await sut.SaveVenueAsync(AddRequest(image: image, latitude: latitude, longitude: longitude));

        Assert.NotNull(_added);
        Assert.Equal(expectedImage, _added!.ImageUrl);
        Assert.Equal(expectedLatitude, _added.Latitude);
        Assert.Equal(expectedLongitude, _added.Longitude);
    }

    [Fact]
    // [AC] REQ-VEN-44: two venues without an address cannot share a name; the add is refused on Name and nothing is stored.
    public async Task SaveVenueAsync_AddMode_SameNameBothAddressesEmpty_RefusedOnNameAndNothingStored()
    {
        _repoMock.Setup(r => r.NameAndAddressExistsAsync("Jazz Club", VenueAddress.Empty, null, It.IsAny<CancellationToken>()))
                 .ReturnsAsync(true);
        var sut = CreateSut();

        var result = await sut.SaveVenueAsync(AddRequest(name: "Jazz Club"));

        Assert.Equal((false, "There is another venue registered with this name", VenueField.Name), result);
        _repoMock.Verify(r => r.AddAsync(It.IsAny<Venue>()), Times.Never);
        _repoMock.Verify(r => r.UpdateAsync(It.IsAny<Venue>()), Times.Never);
    }

    [Fact]
    // [AC] REQ-VEN-41: the pair check receives the trimmed name and the normalised address, with no venue excluded on add.
    public async Task SaveVenueAsync_AddMode_PairCheckReceivesTrimmedNameAndNormalisedAddress()
    {
        var sut = CreateSut();
        var address = Addr(line1: "  Rua Augusta, 100  ", city: " São Paulo ");

        await sut.SaveVenueAsync(AddRequest(name: "  Jazz Club  ", address: address));

        _repoMock.Verify(r => r.NameAndAddressExistsAsync(
            "Jazz Club",
            It.Is<VenueAddress>(a => a.Line1 == "Rua Augusta, 100" && a.Line2 == null && a.City == "São Paulo"
                                     && a.Region == null && a.PostalCode == null && a.Country == null),
            null,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    // [AC] REQ-VEN-36: a successful add returns the existing created message.
    public async Task SaveVenueAsync_AddMode_Success_ReturnsCreatedMessage()
    {
        var sut = CreateSut();

        var result = await sut.SaveVenueAsync(AddRequest(name: "New Venue"));

        Assert.Equal((true, "Venue 'New Venue' successfully created!", VenueField.None), result);
    }

    // ── SaveVenueAsync: edit mode ────────────────────────────────────────────

    [Fact]
    // [AC] REQ-VEN-17: a venue missing at save time is refused with "Venue not found".
    public async Task SaveVenueAsync_EditMode_VenueMissing_ReturnsNotFound()
    {
        _repoMock.Setup(r => r.GetByIdAsync(9)).ReturnsAsync((Venue?)null);
        var sut = CreateSut();

        var result = await sut.SaveVenueAsync(EditRequest(id: 9));

        Assert.Equal((false, "Venue not found", VenueField.None), result);
        _repoMock.Verify(r => r.UpdateAsync(It.IsAny<Venue>()), Times.Never);
    }

    [Fact]
    // [AC] REQ-VEN-41: another venue with the same name at the same non-empty address is refused on edit, and nothing is updated.
    public async Task SaveVenueAsync_EditMode_OtherVenuePairExists_RefusedOnNameWithAddressMessage()
    {
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(StoredVenue(1, "Jazz Club"));
        _repoMock.Setup(r => r.NameAndAddressExistsAsync("Blues Bar", It.IsAny<VenueAddress>(), 1, It.IsAny<CancellationToken>()))
                 .ReturnsAsync(true);
        var sut = CreateSut();
        var address = Addr(line1: "Rua Augusta, 100", city: "São Paulo");

        var result = await sut.SaveVenueAsync(EditRequest(name: "Blues Bar", address: address, id: 1));

        Assert.Equal((false, "There is another venue registered with this name at this address", VenueField.Name), result);
        _repoMock.Verify(r => r.NameAndAddressExistsAsync("Blues Bar", It.IsAny<VenueAddress>(), 1, It.IsAny<CancellationToken>()),
            Times.Once);
        _repoMock.Verify(r => r.AddAsync(It.IsAny<Venue>()), Times.Never);
        _repoMock.Verify(r => r.UpdateAsync(It.IsAny<Venue>()), Times.Never);
    }

    [Fact]
    // [AC] REQ-VEN-36: a successful edit returns the existing updated message, whatever fields changed.
    public async Task SaveVenueAsync_EditMode_Success_ReturnsUpdatedMessage()
    {
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(StoredVenue(1));
        var sut = CreateSut();

        var result = await sut.SaveVenueAsync(EditRequest(name: "Renamed", latitude: 1.5, longitude: 2.5, id: 1));

        Assert.Equal((true, "Venue name successfully updated to 'Renamed'!", VenueField.None), result);
    }

    // [AC] REQ-VEN-10: an unchanged picture keeps the stored reference; a picked picture replaces it; a removed picture clears it.
    [Theory]
    [InlineData(false, ValidLocalReference, OtherLocalReference)]
    [InlineData(true, ValidLocalReference, ValidLocalReference)]
    [InlineData(true, null, null)]
    public async Task SaveVenueAsync_EditMode_PictureChange_DecidesStoredReference(bool imageChanged, string? image, string? expectedImage)
    {
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(StoredVenue(1));
        var sut = CreateSut();

        await sut.SaveVenueAsync(EditRequest(image: image, imageChanged: imageChanged, id: 1));

        Assert.NotNull(_updated);
        Assert.Equal(expectedImage, _updated!.ImageUrl);
    }

    [Fact]
    // [AC] REQ-VEN-16: the edited address replaces the stored six fields, trimmed with blanks as null. [AC] REQ-VEN-33: coordinates are saved in edit mode.
    public async Task SaveVenueAsync_EditMode_AddressAndCoordinates_ReplaceStoredValues()
    {
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(StoredVenue(1));
        var sut = CreateSut();
        var address = Addr(line1: " Rua Nova, 5 ", line2: " ", city: "Rio", region: null, postalCode: " 20000 ", country: "Brasil");

        await sut.SaveVenueAsync(EditRequest(address: address, latitude: 41.9, longitude: 12.5, id: 1));

        Assert.NotNull(_updated);
        Assert.Equal("Rua Nova, 5", _updated!.AddressLine1);
        Assert.Null(_updated.AddressLine2);
        Assert.Equal("Rio", _updated.City);
        Assert.Null(_updated.Region);
        Assert.Equal("20000", _updated.PostalCode);
        Assert.Equal("Brasil", _updated.Country);
        Assert.Equal(41.9, _updated.Latitude);
        Assert.Equal(12.5, _updated.Longitude);
    }

    // ── GetVenueForEditAsync (REQ-VEN-17) ─────────────────────────────────────

    [Fact]
    // [AC] REQ-VEN-17: an existing venue is loaded for the edit form with every field mapped.
    public async Task GetVenueForEditAsync_ExistingVenue_MapsAllFields()
    {
        _repoMock.Setup(r => r.GetByIdAsync(3)).ReturnsAsync(StoredVenue(3, "Jazz Club"));
        var sut = CreateSut();

        var dto = await sut.GetVenueForEditAsync(3);

        Assert.NotNull(dto);
        Assert.Equal(3, dto!.Id);
        Assert.Equal("Jazz Club", dto.Name);
        Assert.Equal(OtherLocalReference, dto.ImageUrl);
        Assert.Equal(Addr("Rua Augusta, 100", "Loja 2", "São Paulo", "SP", "01304-001", "Brasil"), dto.Address);
        Assert.Equal(-23.55, dto.Latitude);
        Assert.Equal(-46.65, dto.Longitude);
    }

    [Fact]
    // [AC] REQ-VEN-17: a missing venue gives null, so the form can show "Venue not found".
    public async Task GetVenueForEditAsync_MissingVenue_ReturnsNull()
    {
        _repoMock.Setup(r => r.GetByIdAsync(404)).ReturnsAsync((Venue?)null);
        var sut = CreateSut();

        var dto = await sut.GetVenueForEditAsync(404);

        Assert.Null(dto);
    }
}
