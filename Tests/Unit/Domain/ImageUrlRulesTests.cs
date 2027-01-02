using MyVocaList.Domain.Rules;

namespace MyVocaList.Tests.Unit.Domain;

public class ImageUrlRulesTests
{
    [Theory]
    [InlineData("https://cdn.example.com/cover/abc.jpg", "https://cdn.example.com/cover/abc.jpg")]
    [InlineData("  https://cdn.example.com/a.jpg \t", "https://cdn.example.com/a.jpg")]
    [InlineData("http://cdn.example.com/a.jpg", null)]
    [InlineData("/cover/a.jpg", null)]
    [InlineData("cdn.example.com/a.jpg", null)]
    [InlineData("ftp://cdn.example.com/a.jpg", null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    // [AC] REQ-ART-03: an absolute https URL is kept as it is (surrounding spaces trimmed); anything else is treated as no image.
    public void Normalize_KeepsAbsoluteHttpsUrl_AndNullsTheRest(string? value, string? expected)
        => Assert.Equal(expected, ImageUrlRules.Normalize(value));

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    // [AC] REQ-ART-03: a URL of up to MaxLength characters is kept; a longer one is treated as no image.
    public void Normalize_UrlLength_KeptUpToMaxLength(int overBy, bool kept)
    {
        var url = "https://e.com/" + new string('a', ImageUrlRules.MaxLength - "https://e.com/".Length + overBy);
        Assert.Equal(ImageUrlRules.MaxLength + overBy, url.Length);

        var expected = kept ? url : null;
        Assert.Equal(expected, ImageUrlRules.Normalize(url));
    }
}
