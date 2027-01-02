using System.Globalization;
using MyVocaList.Contracts.Models;

namespace MyVocaList.Tests.Unit.Contracts;

public class PersonListItemDtoTests
{
    // [AC] REQ-PLIST-01: the identity line shows the birthday and/or email that are present; a blank email counts as absent
    [Theory]
    [InlineData(14, 3, "helder@example.com", "14 Mar · helder@example.com")]
    [InlineData(14, 3, null, "14 Mar")]
    [InlineData(null, null, "helder@example.com", "helder@example.com")]
    [InlineData(null, null, null, "")]
    [InlineData(null, null, "   ", "")]
    [InlineData(14, 3, "   ", "14 Mar")]
    [InlineData(5, 12, null, "5 Dec")]
    public void IdentityLine_ShowsPresentBirthdayAndEmail(int? day, int? month, string? email, string expected)
    {
        var dto = new PersonListItemDto { BirthDay = day, BirthMonth = month, Email = email };

        Assert.Equal(expected, dto.IdentityLine);
    }

    // [AC] REQ-PLIST-01: month abbreviation is English (InvariantCulture), not the current culture
    [Fact]
    public void IdentityLine_MonthAbbreviation_IgnoresCurrentCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            var dto = new PersonListItemDto { BirthDay = 14, BirthMonth = 3, Email = null };

            Assert.Equal("14 Mar", dto.IdentityLine);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
