using MyVocaList.Contracts.DTOs.Venues;
using MyVocaList.Domain.Rules;

namespace MyVocaList.Tests.Unit.Domain;

public class VenuePlaceRulesTests
{
    private static readonly VenueAddress PlaceAddress = new("Rua Augusta, 100", "Loja 2", "São Paulo", "SP", "01304-000", "Brasil");
    private static readonly VenueAddress CurrentAddress = new("Av. Paulista, 1", null, "São Paulo", null, null, "Brasil");

    private static VenuePlace Place(string? name = "Bar Brahma", VenueAddress? address = null)
        => new(-23.5505, -46.6333, address ?? PlaceAddress, name, "Rua Augusta, 100, São Paulo, SP, Brasil");

    public static TheoryData<(double Latitude, double Longitude)?, VenuePlace?, (double Latitude, double Longitude)?, MapView> FirstViewCases()
        => new()
        {
            { (-10.5, -40.25), Place(), (1.0, 2.0), new MapView(-10.5, -40.25, 17, true) },
            { null, Place(), (1.0, 2.0), new MapView(-23.5505, -46.6333, 17, true) },
            { null, null, (1.0, 2.0), new MapView(1.0, 2.0, 15, false) },
            { null, null, null, new MapView(0, 0, 2, false) },
        };

    public static TheoryData<string?, string?, string> MergedNameCases()
        => new()
        {
            { null, "Bar Brahma", "Bar Brahma" },
            { "", "Bar Brahma", "Bar Brahma" },
            { "   ", "Bar Brahma", "Bar Brahma" },
            { null, null, "" },
        };

    // [AC] REQ-VEN-24: the picker centres on the form's coordinates first (zoom 17 with a marker); then the first address search hit (zoom 17 with a marker); then the last confirmed place (zoom 15, no marker); with nothing known the whole world shows at zoom 2 without a marker.
    [Theory]
    [MemberData(nameof(FirstViewCases))]
    public void FirstView_ChoosesCentreByPriority(
        (double Latitude, double Longitude)? formCoordinates, VenuePlace? searchHit, (double Latitude, double Longitude)? lastPlace, MapView expected)
    {
        var view = VenuePlaceRules.FirstView(formCoordinates, searchHit, lastPlace);

        Assert.Equal(expected, view);
    }

    // [AC] REQ-VEN-30: a place address field the place lacks is blanked, not kept from the form.
    [Fact]
    public void Merge_PlaceAddressHasBlankFields_BlanksThoseFieldsInForm()
    {
        var placeAddress = new VenueAddress("Rua Augusta, 100", null, "São Paulo", "  ", null, null);

        var result = VenuePlaceRules.Merge("Typed name", CurrentAddress, Place(address: placeAddress));

        Assert.Equal(new VenueAddress("Rua Augusta, 100", null, "São Paulo", null, null, null), result.address);
    }

    // [AC] REQ-VEN-30: a place without any address field leaves the form's address unchanged; the coordinates always come from the place.
    [Fact]
    public void Merge_PlaceHasNoAddress_KeepsCurrentAddress()
    {
        var result = VenuePlaceRules.Merge("Typed name", CurrentAddress, Place(address: VenueAddress.Empty with { Region = " " }));

        Assert.Equal(CurrentAddress, result.address);
        Assert.Equal((-23.5505, -46.6333), (result.latitude, result.longitude));
    }

    // [AC] REQ-VEN-30: a blank form name becomes the place name; a place without a name leaves a blank form name as an empty string.
    [Theory]
    [MemberData(nameof(MergedNameCases))]
    public void Merge_BlankCurrentName_TakesPlaceName(string? currentName, string? placeName, string expected)
    {
        var result = VenuePlaceRules.Merge(currentName, CurrentAddress, Place(name: placeName));

        Assert.Equal(expected, result.name);
    }

    // [AC] REQ-VEN-30: a non-blank form name is never changed by a pick.
    [Fact]
    public void Merge_TypedCurrentName_IsKept()
    {
        var result = VenuePlaceRules.Merge("My own name", CurrentAddress, Place("Bar Brahma"));

        Assert.Equal("My own name", result.name);
    }
}
