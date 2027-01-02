using MyVocaList.Services.Places;

namespace MyVocaList.Tests.Unit.Services.Places;

/// <summary>
/// V7b — <see cref="NominatimAddressMapper"/>: raw geocoding record to venue place (REQ-VEN-26, 30, 32).
/// Pure mapping; no I/O.
/// </summary>
public class NominatimAddressMapperTests
{
    private const double Latitude = -23.5614;
    private const double Longitude = -46.6559;

    public static TheoryData<(string Key, string Value)[], string?> StreetCases => new()
    {
        // number first for "us"
        { [("road", "5th Avenue"), ("house_number", "350"), ("country_code", "us")], "350 5th Avenue" },
        // other country: "{road} {number}" (de)
        { [("road", "Hauptstraße"), ("house_number", "5"), ("country_code", "de")], "Hauptstraße 5" },
        // no country code: "{road} {number}"
        { [("road", "Hauptstraße"), ("house_number", "5")], "Hauptstraße 5" },
        // country code compared case-insensitively ("BR" uses the comma order)
        { [("road", "Rua Augusta"), ("house_number", "100"), ("country_code", "BR")], "Rua Augusta, 100" },
        // road without house number gives the road alone
        { [("road", "Rua Augusta"), ("country_code", "br")], "Rua Augusta" },
        // house number without road gives no street address
        { [("house_number", "350"), ("country_code", "us")], null },
        // "pedestrian" is the road when "road" is blank
        { [("road", "   "), ("pedestrian", "Calçadão"), ("house_number", "10"), ("country_code", "br")], "Calçadão, 10" },
        // "footway" is the road when "road" and "pedestrian" are missing
        { [("footway", "Trilha Verde"), ("house_number", "3"), ("country_code", "us")], "3 Trilha Verde" },
    };

    private static GeocodingRecord Record(
        string? name = null,
        string? category = null,
        string? displayName = null,
        params (string Key, string Value)[] address)
    {
        var dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, value) in address)
            dictionary[key] = value;

        return new GeocodingRecord(Latitude, Longitude, name, category, displayName, dictionary);
    }

    // [AC] REQ-VEN-32: street and house number follow the country order ("{number} {road}" for us, "{road} {number}" otherwise)
    // with "{road}, {number}" for Brazil (the example of the spec), a blank road falling through to pedestrian and footway,
    // and no street when only the house number is present
    [Theory]
    [MemberData(nameof(StreetCases))]
    public void ToPlace_Street_FollowsCountryOrderAndFallbacks((string Key, string Value)[] address, string? expected)
    {
        var place = NominatimAddressMapper.ToPlace(Record(address: address));

        Assert.Equal(expected, place.Address.Line1);
    }

    // [AC] REQ-VEN-32: street and house number of a Brazilian record is "{road}, {number}" (the example of the spec);
    // the street keeps the accents and letter case the service returns; city and region keep their accents
    [Fact]
    public void ToPlace_CommaCountryBrazil_BuildsRoadCommaNumber()
    {
        var place = NominatimAddressMapper.ToPlace(Record(address:
            [("road", "RUA AUGUSTA"), ("house_number", "100"), ("country_code", "br"), ("city", "São Paulo"), ("state", "São Paulo")]));

        Assert.Equal("RUA AUGUSTA, 100", place.Address.Line1);
        Assert.Equal("São Paulo", place.Address.City);
        Assert.Equal("São Paulo", place.Address.Region);
    }

    public static TheoryData<bool, (string Key, string Value)[], string> CityAndRegionCases => new()
    {
        // city takes the first existing key (city before town)
        { true, [("city", "São Paulo"), ("town", "Osasco")], "São Paulo" },
        // city falls through blank keys to the last listed key (county)
        { true, [("city", " "), ("town", ""), ("village", " "), ("municipality", ""), ("hamlet", " "), ("county", "Condado")], "Condado" },
        // region takes the first existing key (state before province)
        { false, [("state", "São Paulo"), ("province", "Ontário")], "São Paulo" },
        // region falls through blank keys to the last listed key (province)
        { false, [("state", ""), ("region", " "), ("state_district", "  "), ("province", "Ontário")], "Ontário" },
    };

    // [AC] REQ-VEN-32: city and region take the first existing key, falling through blank keys to the last listed one
    [Theory]
    [MemberData(nameof(CityAndRegionCases))]
    public void ToPlace_CityOrRegion_FirstNonBlankKeyWins(bool isCity, (string Key, string Value)[] address, string expected)
    {
        var place = NominatimAddressMapper.ToPlace(Record(address: address));

        Assert.Equal(expected, isCity ? place.Address.City : place.Address.Region);
    }

    // [AC] REQ-VEN-32: address line 2 takes the first existing key (suburb before neighbourhood)
    // and falls through blank keys to the last listed key (city_district)
    public static TheoryData<(string Key, string Value)[], string> Line2Cases => new()
    {
        { [("suburb", "Consolação"), ("neighbourhood", "Vila Madalena")], "Consolação" },
        { [("suburb", "  "), ("neighbourhood", ""), ("quarter", " "), ("city_district", "Centro")], "Centro" },
    };

    [Theory]
    [MemberData(nameof(Line2Cases))]
    public void ToPlace_Line2_FirstNonBlankKeyWins((string Key, string Value)[] address, string expected)
    {
        var place = NominatimAddressMapper.ToPlace(Record(address: address));

        Assert.Equal(expected, place.Address.Line2);
    }

    // [AC] REQ-VEN-32: postal code and country are copied from "postcode" and "country", trimmed
    [Fact]
    public void ToPlace_PostalCodeAndCountry_CopiedAndTrimmed()
    {
        var place = NominatimAddressMapper.ToPlace(Record(address: [("postcode", " 01305-000 "), ("country", " Brasil ")]));

        Assert.Equal("01305-000", place.Address.PostalCode);
        Assert.Equal("Brasil", place.Address.Country);
    }

    // [AC] REQ-VEN-26: the place name is kept for the seven venue categories (case-insensitive),
    // and dropped for a road, a building or no category; a blank name gives no place name, even for a venue category
    [Theory]
    [InlineData("Bar Brahma", "amenity", "Bar Brahma")]
    [InlineData("Bar Brahma", "leisure", "Bar Brahma")]
    [InlineData("Bar Brahma", "tourism", "Bar Brahma")]
    [InlineData("Bar Brahma", "shop", "Bar Brahma")]
    [InlineData("Bar Brahma", "club", "Bar Brahma")]
    [InlineData("Bar Brahma", "craft", "Bar Brahma")]
    [InlineData("Bar Brahma", "office", "Bar Brahma")]
    [InlineData("Bar Brahma", "AMENITY", "Bar Brahma")]
    [InlineData("Rua Augusta", "highway", null)]
    [InlineData("Rua Augusta", "building", null)]
    [InlineData("Rua Augusta", null, null)]
    [InlineData("   ", "amenity", null)]
    public void ToPlace_Name_FollowsVenueCategoryRule(string name, string? category, string? expected)
    {
        var place = NominatimAddressMapper.ToPlace(Record(name: name, category: category));

        Assert.Equal(expected, place.Name);
    }

    // [AC] REQ-VEN-30: a place name is cut to 60 characters; REQ-VEN-32: a street to 100, a postal code to 20;
    // a value is cut to its maximum first, then trimmed again (no trailing space left)
    [Fact]
    public void ToPlace_LongValues_CutToMaximumThenTrimmed()
    {
        var place = NominatimAddressMapper.ToPlace(Record(name: new string('N', 70), category: "amenity",
            address: [("road", new string('R', 120)), ("postcode", new string('9', 30))]));

        Assert.Equal(new string('N', 60), place.Name);
        Assert.Equal(100, place.Address.Line1!.Length);
        Assert.Equal(20, place.Address.PostalCode!.Length);

        var trimmed = NominatimAddressMapper.ToPlace(Record(address: [("road", new string('a', 99) + " bcdef")]));

        Assert.Equal(new string('a', 99), trimmed.Address.Line1);
    }

    // [AC] REQ-VEN-26: the one-line address is street, city, region and country joined by ", " (blank parts skipped);
    // with no mapped street, city, region or country it is the trimmed display name; with neither it is empty, never null
    public static TheoryData<string?, (string Key, string Value)[], string> OneLineAddressCases => new()
    {
        { "ignored display name", [("road", "Rua Augusta"), ("house_number", "100"), ("country_code", "br"),
            ("city", "São Paulo"), ("state", "São Paulo"), ("country", "Brasil")], "Rua Augusta, 100, São Paulo, São Paulo, Brasil" },
        { "ignored display name", [("road", "Rua Augusta"), ("house_number", "100"), ("country_code", "br"), ("country", "Brasil")],
            "Rua Augusta, 100, Brasil" },
        { "  Bar Brahma, Brasil  ", [], "Bar Brahma, Brasil" },
        // only a line 2 value is not a one-line address part, so the display name is used
        { "Bar Brahma, Consolação, Brasil", [("suburb", "Consolação")], "Bar Brahma, Consolação, Brasil" },
        { null, [], string.Empty },
    };

    [Theory]
    [MemberData(nameof(OneLineAddressCases))]
    public void ToPlace_OneLineAddress_JoinsPartsOrFallsBackToDisplayName(string? displayName, (string Key, string Value)[] address, string expected)
    {
        var place = NominatimAddressMapper.ToPlace(Record(displayName: displayName, address: address));

        Assert.Equal(expected, place.AddressLine);
    }
}
