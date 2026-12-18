using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Tests.Rules;

public class BitsCalculatorTests
{
    [Fact]
    public void FitWinTwoToZero_Is125() // exemplo da seção 5.4: (100 + 25) × 1,0
    {
        Assert.Equal(125m, BitsCalculator.ForMatch(GameMode.Fit, League.Madeira, won: true, 2, 0, 0));
    }

    [Fact]
    public void FixWinTwoToOne_Is120() // exemplo da seção 5.4: 100 × 1,2
    {
        Assert.Equal(120m, BitsCalculator.ForMatch(GameMode.Fix, League.Safira, won: true, 2, 1, 0));
    }

    [Theory]
    [InlineData(GameMode.Fit, true, 2, 1, 100)]
    [InlineData(GameMode.Fit, false, 1, 2, 10)]  // derrota com uma rodada vencida
    [InlineData(GameMode.Fit, false, 0, 2, 0)]   // derrota seca
    [InlineData(GameMode.Fix, true, 2, 0, 150)]  // 125 × 1,2
    [InlineData(GameMode.Fix, false, 1, 2, 12)]  // 10 × 1,2
    [InlineData(GameMode.Style, true, 2, 1, 110)] // 100 × 1,1
    [InlineData(GameMode.Style, false, 1, 2, 11)] // 10 × 1,1
    public void ForMatch_AppliesBaseBonusAndMultiplier(GameMode mode, bool won, int roundsWon, int roundsLost, int expected)
    {
        Assert.Equal(expected, BitsCalculator.ForMatch(mode, League.Rubi, won, roundsWon, roundsLost, 0));
    }

    [Fact]
    public void StyleWinTwoToZero_KeepsHalfBit()
    {
        Assert.Equal(137.5m, BitsCalculator.ForMatch(GameMode.Style, League.Rubi, won: true, 2, 0, 0));
    }

    [Fact]
    public void OnlyFirst20MatchesOfTheWeekCount()
    {
        Assert.Equal(100m, BitsCalculator.ForMatch(GameMode.Fit, League.Pedra, true, 2, 1, 19));
        Assert.Equal(0m, BitsCalculator.ForMatch(GameMode.Fit, League.Pedra, true, 2, 1, 20));
        Assert.True(BitsCalculator.Counts(19));
        Assert.False(BitsCalculator.Counts(20));
    }

    [Theory]
    [InlineData(League.Ametista)]
    [InlineData(League.Diamante)]
    [InlineData(League.Cristal)]
    public void TopLeagues_HaveNoBits(League league)
    {
        Assert.Equal(0m, BitsCalculator.ForMatch(GameMode.Fit, league, true, 2, 0, 0));
    }

    [Theory]
    [InlineData(GameMode.Fit, 1.0)]
    [InlineData(GameMode.Fix, 1.2)]
    [InlineData(GameMode.Style, 1.1)]
    public void Multipliers_MatchGlossary(GameMode mode, double multiplier)
    {
        Assert.Equal((decimal)multiplier, GameModeRules.BitsMultiplier(mode));
    }
}
