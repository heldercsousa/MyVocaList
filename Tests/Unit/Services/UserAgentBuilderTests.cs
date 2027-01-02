using MyVocaList.Services;
using Xunit;

namespace MyVocaList.Tests.Unit.Services;

public class UserAgentBuilderTests
{
    [Theory]
    [InlineData(null, "MyVocaList/1.2")]
    [InlineData("  ", "MyVocaList/1.2")]
    [InlineData(" contact ", "MyVocaList/1.2 (contact)")]
    public void Build_Contact_BareTokenWhenMissingElseTrimmedContactAppended(string? contact, string expected)
    {
        // [AC] REQ-MSRC-10: without a contact the user agent is the bare product token; the configured contact is trimmed and added
        Assert.Equal(expected, UserAgentBuilder.Build("1.2", contact));
    }
}
