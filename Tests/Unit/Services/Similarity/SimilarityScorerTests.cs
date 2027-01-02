using MyVocaList.Infra.Similarity;

namespace MyVocaList.Tests.Unit.Services.Similarity;

/// <summary>
/// Level A unit tests for <see cref="SimilarityScorer"/>.
/// Constructs the scorer directly (no Moq needed — pure managed, no I/O).
/// Threshold assertions reflect the findings.md validated scores.
/// </summary>
public class SimilarityScorerTests
{
    private readonly SimilarityScorer _sut = new();

    // ── Identity baseline ─────────────────────────────────────────────────

    [Fact]
    public void Score_IdenticalStrings_Returns1()
    {
        Assert.Equal(1.0, _sut.Score("Bohemian Rhapsody", "Bohemian Rhapsody"));
    }

    // ── Accent / typo tolerance (findings.md confirmed scores) ────────────

    [Fact]
    public void Score_CaseAndAccentVariant_ScoresOneOrAboveAndRankScoreIsOne()
    {
        // [AC] REQ-SFT-31: case and accent variants score 1.0 (case) or at least 0.95 (accent), and the rank score ignores accent and case
        Assert.Equal(1.0, _sut.Score("QUEEN", "queen"));
        Assert.True(_sut.Score("Não Sei", "Nao Sei") >= 0.95);
        Assert.Equal(1.0, _sut.RankScore("nao sei", "Não Sei"));
        Assert.Equal(1.0, _sut.RankScore("NAO SEI", "Não Sei"));
    }

    // ── Unrelated strings should score low ───────────────────────────────

    [Fact]
    public void Score_QueenMadonna_LessThan030()
    {
        // Completely unrelated — spike confirmed 0.17
        var score = _sut.Score("Queen", "Madonna");
        Assert.True(score < 0.30, $"Expected < 0.30 but got {score:F2}");
    }

    // ── Edge cases ────────────────────────────────────────────────────────

    [Theory]
    [InlineData("", "Queen")]
    [InlineData("Queen", "")]
    [InlineData("", "")]
    [InlineData(null, "Queen")]
    [InlineData("Queen", null)]
    public void Score_EmptyOrNull_Returns0(string? a, string? b)
    {
        // Empty or null input on either side scores 0
        Assert.Equal(0.0, _sut.Score(a, b));
    }

    // ── RankScore (design § 6.3; display ordering only, exception § 6.4) ──

    [Theory]
    [InlineData("dont cry", "Don't Cry", "Cry")]
    [InlineData("don cry", "Don't Cry", "Cry")]
    [InlineData("dont cry", "Don't Cry", "Boys Don't Cry")]
    [InlineData("guns cry", "Don't Cry Guns N' Roses", "Cry Cyndi Lauper")]
    public void RankScore_ClosestTitleOrArtistMatch_RanksAbove(string query, string closer, string farther)
    {
        // [AC] REQ-SFT-30, REQ-SFT-32: a typo-tolerant or truncated query ranks the closest title first; artist words rank the matching title and artist first
        Assert.True(_sut.RankScore(query, closer) > _sut.RankScore(query, farther));
    }
}
