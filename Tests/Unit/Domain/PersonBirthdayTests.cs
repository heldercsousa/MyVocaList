using MyVocaList.Domain.Entity;

namespace MyVocaList.Tests.Unit.Domain;

public class PersonBirthdayTests
{
    // [AC] REQ-BDAY-10: the identifier is the email (lower-cased) when set, else the birthday as "(day Mon)" with no zero-padding, else empty
    [Theory]
    [InlineData(null, 15, 3, "(15 Mar)")]
    [InlineData(null, 5, 12, "(5 Dec)")]
    [InlineData("John@Example.com", 15, 3, "john@example.com")]
    [InlineData(null, null, null, "")]
    public void GetDisplayIdentifier_EmailThenBirthdayThenEmpty(string? email, int? day, int? month, string expected)
    {
        var person = new Person("John Doe") { Email = email, BirthDay = day, BirthMonth = month, Id = 7 };

        Assert.Equal(expected, person.GetDisplayIdentifier());
    }

    // [AC] REQ-BDAY-02: day counts per month — February allows 29, 30-day months stop at 30
    [Theory]
    [InlineData(1, 31)]
    [InlineData(2, 29)]
    [InlineData(3, 31)]
    [InlineData(4, 30)]
    [InlineData(5, 31)]
    [InlineData(6, 30)]
    [InlineData(7, 31)]
    [InlineData(8, 31)]
    [InlineData(9, 30)]
    [InlineData(10, 31)]
    [InlineData(11, 30)]
    [InlineData(12, 31)]
    public void DaysInMonth_EachMonth_ReturnsCalendarMaximum(int month, int expected)
    {
        Assert.Equal(expected, BirthdayRules.DaysInMonth(month));
    }
}
