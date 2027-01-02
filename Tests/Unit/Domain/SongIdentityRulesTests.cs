using MyVocaList.Domain.Rules;

namespace MyVocaList.Tests.Unit.Domain;

public class SongIdentityRulesTests
{
    // [AC] REQ-SLD-12: a song with both a provider and an id is remote (its artist is shown as plain text)
    // [AC] REQ-SLD-13: a song with a blank provider or id is local-only (its artist stays editable)
    [Theory]
    [InlineData("Deezer", "123", true)]
    [InlineData(null, "123", false)]
    [InlineData("", "123", false)]
    [InlineData(" ", "123", false)]
    [InlineData("Deezer", null, false)]
    [InlineData("Deezer", "", false)]
    [InlineData("Deezer", " ", false)]
    [InlineData(null, null, false)]
    public void IsRemoteSong_ByProviderAndId(string? provider, string? id, bool expected)
    {
        Assert.Equal(expected, SongIdentityRules.IsRemoteSong(provider, id));
    }
}
