using MyVocaList.Services;
using Xunit;

namespace MyVocaList.Tests.Unit.Services;

public class UserAgentBuilderTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Build_MissingContact_ReturnsBareProductToken(string? contact)
    {
        // [AC] REQ-MSRC-10: user agent without contact is the bare product token
        Assert.Equal("MyVocaList/1.2", UserAgentBuilder.Build("1.2", contact));
    }

    [Fact]
    public void Build_WithContact_AppendsTrimmedContact()
    {
        // [AC] REQ-MSRC-10: the configured contact is added to the user agent
        Assert.Equal("MyVocaList/1.2 (contact)", UserAgentBuilder.Build("1.2", " contact "));
    }
}
