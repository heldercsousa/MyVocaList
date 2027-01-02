using MyVocaList.Contracts.DTOs.Venues;
using MyVocaList.Domain.Rules;

namespace MyVocaList.Tests.Unit.Domain;

public class VenueAddressRulesTests
{
    private static VenueAddress Full() => new("Rua Augusta, 100", "Loja 2", "São Paulo", "SP", "01304-000", "Brasil");

    public static TheoryData<VenueAddress, bool, string, VenueField> RequiredFieldCases()
        => new()
        {
            { VenueAddress.Empty, true, "", VenueField.None },
            { VenueAddress.Empty with { Country = "Brasil" }, false, "Street address is required.", VenueField.AddressLine1 },
            { new VenueAddress("   ", null, "São Paulo", null, null, null), false, "Street address is required.", VenueField.AddressLine1 },
            { new VenueAddress("Rua Augusta, 100", null, null, "SP", null, "Brasil"), false, "City is required.", VenueField.City },
            { new VenueAddress("Rua Augusta, 100", null, "São Paulo", null, null, null), true, "", VenueField.None },
        };

    public static TheoryData<VenueAddress, string?> SearchTextCases()
        => new()
        {
            { Full(), "Rua Augusta, 100, Loja 2, São Paulo, SP, 01304-000, Brasil" },
            { new VenueAddress("Rua Augusta, 100", " ", "São Paulo", null, null, "Brasil"), "Rua Augusta, 100, São Paulo, Brasil" },
            { VenueAddress.Empty, null },
        };

    // [AC] REQ-VEN-16: each address field is trimmed on save and a blank field is stored as null; a null input gives the empty address.
    [Fact]
    public void Normalize_TrimsEachFieldAndTurnsBlankIntoNull()
    {
        var result = VenueAddressRules.Normalize(new VenueAddress("  Rua A  ", "   ", "", " São Paulo ", null, "\t"));

        Assert.Equal("Rua A", result.Line1);
        Assert.Null(result.Line2);
        Assert.Null(result.City);
        Assert.Equal("São Paulo", result.Region);
        Assert.Null(result.PostalCode);
        Assert.Null(result.Country);
        Assert.Equal(VenueAddress.Empty, VenueAddressRules.Normalize(null));
    }

    // [AC] REQ-VEN-16: normalising never changes letter case or accents.
    [Fact]
    public void Normalize_KeepsLetterCaseAndAccents()
    {
        var result = VenueAddressRules.Normalize(new VenueAddress("rua AUGUSTA", null, "São Paulo", "sp", null, "brasil"));

        Assert.Equal("rua AUGUSTA", result.Line1);
        Assert.Equal("São Paulo", result.City);
        Assert.Equal("sp", result.Region);
        Assert.Equal("brasil", result.Country);
    }

    // [AC] REQ-VEN-14: a started address needs a street, then a city; an address with street and city is valid; an empty address is valid (REQ-VEN-13).
    [Theory]
    [MemberData(nameof(RequiredFieldCases))]
    public void Validate_RequiredFields_ReportsTheFirstMissingField(VenueAddress address, bool valid, string message, VenueField field)
        => Assert.Equal((valid, message, field), VenueAddressRules.Validate(address));

    // [AC] REQ-VEN-15: a value longer than the maximum is refused with the field label and the maximum.
    [Theory]
    [InlineData(VenueField.AddressLine1, "Street address", 100)]
    [InlineData(VenueField.AddressLine2, "Address line 2", 100)]
    [InlineData(VenueField.City, "City", 80)]
    [InlineData(VenueField.Region, "State / Province / Region", 80)]
    [InlineData(VenueField.PostalCode, "Postal code", 20)]
    [InlineData(VenueField.Country, "Country", 60)]
    public void Validate_OneCharacterOverMaximum_ReportsTooLong(VenueField field, string label, int max)
    {
        var address = SetField(Full(), field, Text(max + 1));

        Assert.Equal((false, $"{label} is too long. Maximum {max} characters.", field), VenueAddressRules.Validate(address));
    }

    // [AC] REQ-VEN-15: a value of exactly the maximum is valid, also when the postal code is padded with spaces (the trimmed length decides).
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Validate_EveryFieldAtMaximum_IsValid(bool padPostalCode)
    {
        var postalCode = padPostalCode ? "  " + Text(VenueAddressRules.PostalCodeMax) + "  " : Text(VenueAddressRules.PostalCodeMax);
        var address = new VenueAddress(
            Text(VenueAddressRules.Line1Max),
            Text(VenueAddressRules.Line2Max),
            Text(VenueAddressRules.CityMax),
            Text(VenueAddressRules.RegionMax),
            postalCode,
            Text(VenueAddressRules.CountryMax));

        Assert.Equal((true, "", VenueField.None), VenueAddressRules.Validate(address));
    }

    // [AC] REQ-VEN-18: the list row shows Street address and City joined by ", "; a blank part is skipped, and no street or city gives no supporting text.
    [Theory]
    [InlineData("Rua Augusta, 100", "São Paulo", "Rua Augusta, 100, São Paulo")]
    [InlineData("Rua Augusta, 100", null, "Rua Augusta, 100")]
    [InlineData(null, "São Paulo", "São Paulo")]
    [InlineData(null, null, null)]
    public void Summary_JoinsStreetAndCity_SkippingBlankPart(string? line1, string? city, string? expected)
    {
        var address = new VenueAddress(line1, "Loja 2", city, "SP", null, "Brasil");

        Assert.Equal(expected, VenueAddressRules.Summary(address));
    }

    // [AC] REQ-VEN-24: the search text is the non-blank fields in field order joined by ", "; it is null when the address is empty.
    [Theory]
    [MemberData(nameof(SearchTextCases))]
    public void ToSearchText_JoinsNonBlankFieldsInOrder(VenueAddress address, string? expected)
        => Assert.Equal(expected, VenueAddressRules.ToSearchText(address));

    // [AC] REQ-VEN-33: a latitude and longitude pair in range is kept as given, boundaries included; an out-of-range, one-sided, or NaN/infinite pair is stored as null.
    [Theory]
    [InlineData(90.0, 180.0, 90.0, 180.0)]
    [InlineData(-90.0, -180.0, -90.0, -180.0)]
    [InlineData(-23.5505, -46.6333, -23.5505, -46.6333)]
    [InlineData(90.0001, 0.0, null, null)]
    [InlineData(-90.0001, 0.0, null, null)]
    [InlineData(0.0, 180.0001, null, null)]
    [InlineData(0.0, -180.0001, null, null)]
    [InlineData(10.0, null, null, null)]
    [InlineData(null, 10.0, null, null)]
    [InlineData(double.NaN, 10.0, null, null)]
    [InlineData(10.0, double.PositiveInfinity, null, null)]
    [InlineData(double.NegativeInfinity, 10.0, null, null)]
    public void NormalizeCoordinates_KeepsValidPairOrNullsBoth(double? latitude, double? longitude, double? expectedLatitude, double? expectedLongitude)
        => Assert.Equal((expectedLatitude, expectedLongitude), VenueAddressRules.NormalizeCoordinates(latitude, longitude));

    private static string Text(int length) => new('x', length);

    private static VenueAddress SetField(VenueAddress address, VenueField field, string value) => field switch
    {
        VenueField.AddressLine1 => address with { Line1 = value },
        VenueField.AddressLine2 => address with { Line2 = value },
        VenueField.City => address with { City = value },
        VenueField.Region => address with { Region = value },
        VenueField.PostalCode => address with { PostalCode = value },
        VenueField.Country => address with { Country = value },
        _ => throw new ArgumentOutOfRangeException(nameof(field), field, null)
    };
}
