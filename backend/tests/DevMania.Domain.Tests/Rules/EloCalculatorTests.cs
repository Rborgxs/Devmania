using DevMania.Domain.Rules;

namespace DevMania.Domain.Tests.Rules;

public class EloCalculatorTests
{
    [Fact]
    public void ExpectedScore_EqualRatings_IsFiftyPercent()
    {
        Assert.Equal(0.5, EloCalculator.ExpectedScore(500, 500), precision: 10);
    }

    [Fact]
    public void ExpectedScore_400Against600_IsAbout24Percent()
    {
        Assert.Equal(0.2403, EloCalculator.ExpectedScore(400, 600), precision: 4);
    }

    [Fact]
    public void ExpectedScores_OfBothPlayers_SumToOne()
    {
        var a = EloCalculator.ExpectedScore(612, 487);
        var b = EloCalculator.ExpectedScore(487, 612);
        Assert.Equal(1.0, a + b, precision: 10);
    }

    // Tabela de exemplos da seção 5.3, com K = 16 para os dois jogadores.
    [Theory]
    [InlineData(500, 500, true, 8)]
    [InlineData(500, 500, false, -8)]
    [InlineData(400, 600, true, 12)]   // A (400) vence: +12
    [InlineData(600, 400, false, -12)] // B (600) perde: −12
    [InlineData(600, 400, true, 4)]    // B (600) vence: +4
    [InlineData(400, 600, false, -4)]  // A (400) perde: −4
    public void Delta_MatchesDocumentExamples(int rating, int opponent, bool won, int expected)
    {
        Assert.Equal(expected, EloCalculator.Delta(rating, opponent, k: 16, won));
    }

    [Fact]
    public void Delta_LoserAlwaysLosesPoints()
    {
        Assert.True(EloCalculator.Delta(800, 300, k: 16, won: false) < 0);
    }

    [Fact]
    public void Delta_UnderdogWinsMoreThanFavorite()
    {
        var underdog = EloCalculator.Delta(400, 600, k: 16, won: true);
        var favorite = EloCalculator.Delta(600, 400, k: 16, won: true);
        Assert.True(underdog > favorite);
    }

    [Fact]
    public void Delta_EachPlayerUsesOwnK_SoGainAndLossDiffer()
    {
        var calibrating = EloCalculator.Delta(500, 500, k: 40, won: true);
        var stable = EloCalculator.Delta(500, 500, k: 16, won: false);
        Assert.Equal(20, calibrating);
        Assert.Equal(-8, stable);
    }

    [Fact]
    public void Delta_WithKOf100AndEqualRatings_MovesAbout50()
    {
        Assert.Equal(50, EloCalculator.Delta(500, 500, k: 100, won: true));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-16)]
    public void Delta_NonPositiveK_Throws(int k)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => EloCalculator.Delta(500, 500, k, won: true));
    }

    [Fact]
    public void Apply_NeverGoesBelowZero()
    {
        Assert.Equal(0, EloCalculator.Apply(10, -50));
        Assert.Equal(508, EloCalculator.Apply(500, 8));
    }
}
