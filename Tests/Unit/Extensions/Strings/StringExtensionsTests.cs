namespace MyVocaList.Tests.Unit.Extensions.Strings;

using MyVocaList.Extensions.Strings;

public class StringExtensionsTests
{
    // [AC] REQ-TRIM-08: NormalizeSearchQuery — null/whitespace-only → string.Empty;
    // [AC] REQ-TRIM-01: edge + internal whitespace normalize to single-spaced trimmed query
    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData("\t \n", "")]
    [InlineData("  jo", "jo")]
    [InlineData("jo ", "jo")]
    [InlineData("jo  hn", "jo hn")]
    [InlineData("  jo \t hn  ", "jo hn")]
    [InlineData("jo hn", "jo hn")]
    public void NormalizeSearchQuery_ExtraWhitespace_CollapsesAndTrims(string? input, string expected)
        => Assert.Equal(expected, input.NormalizeSearchQuery());

    // [AC] REQ-TRIM-08: TrimForStorage — null passes through as null;
    // [AC] REQ-TRIM-06: internal whitespace runs collapsed on storage (D1 approved)
    [Theory]
    [InlineData(null, null)]
    [InlineData(" John  Doe ", "John Doe")]
    [InlineData("John Doe", "John Doe")]
    [InlineData("  ", "")]
    public void TrimForStorage_NullAndWhitespace_EdgeTrimsAndCollapses(string? input, string? expected)
        => Assert.Equal(expected, input.TrimForStorage());

    // [AC] REQ-TRIM-07: optional fields — empty/whitespace-only persists as null; with content they are normalized like required ones
    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(" a@b.c ", "a@b.c")]
    [InlineData("x  y", "x y")]
    public void TrimForStorageOrNull_BlankBecomesNull_ContentNormalizes(string? input, string? expected)
        => Assert.Equal(expected, input.TrimForStorageOrNull());

    // [AC] REQ-TRIM-10: no case folding / diacritic changes — content preserved verbatim
    [Fact]
    public void Normalization_NeverAltersCaseOrDiacritics()
        => Assert.Equal("Ça VA", "  Ça  VA ".NormalizeSearchQuery());
}
