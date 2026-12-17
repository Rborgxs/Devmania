using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Tests.Rules;

public class LeagueRulesTests
{
    [Theory]
    [InlineData(League.Madeira, LeagueTier.Base, 4, false)]
    [InlineData(League.Pedra, LeagueTier.Base, 4, false)]
    [InlineData(League.Safira, LeagueTier.Middle, 4, true)]
    [InlineData(League.Rubi, LeagueTier.Middle, 4, true)]
    [InlineData(League.Ametista, LeagueTier.Top, 3, true)]
    [InlineData(League.Diamante, LeagueTier.Top, 3, true)]
    [InlineData(League.Cristal, LeagueTier.Top, 1, true)]
    public void LeagueTable_MatchesSection51(League league, LeagueTier tier, int divisions, bool ratingVisible)
    {
        Assert.Equal(tier, LeagueRules.Tier(league));
        Assert.Equal(divisions, LeagueRules.DivisionCount(league));
        Assert.Equal(ratingVisible, LeagueRules.IsRatingVisible(league));
    }

    [Fact]
    public void UnlockedModes_FollowLeague()
    {
        Assert.Equal([GameMode.Fit], LeagueRules.UnlockedModes(League.Pedra));
        Assert.Equal([GameMode.Fit, GameMode.Fix], LeagueRules.UnlockedModes(League.Safira));
        Assert.Equal([GameMode.Fit, GameMode.Fix, GameMode.Style], LeagueRules.UnlockedModes(League.Rubi));
        Assert.Equal([GameMode.Fit, GameMode.Fix, GameMode.Style], LeagueRules.UnlockedModes(League.Cristal));
    }

    [Fact]
    public void Tournaments_UnlockFromSafira()
    {
        Assert.False(LeagueRules.CanJoinTournaments(League.Pedra));
        Assert.True(LeagueRules.CanJoinTournaments(League.Safira));
    }

    [Theory]
    [InlineData(League.Madeira, RankingMetric.Bits)]
    [InlineData(League.Rubi, RankingMetric.Bits)]
    [InlineData(League.Ametista, RankingMetric.OverallRating)]
    [InlineData(League.Diamante, RankingMetric.OverallRating)]
    public void RankingMetric_BitsBelowTop_RatingAtTop(League league, RankingMetric metric)
    {
        Assert.Equal(metric, LeagueRules.GetRankingMetric(league));
    }

    // Tabela de zonas da seção 5.4: última posição promovida, primeira posição rebaixada.
    [Theory]
    [InlineData(League.Madeira, 10, null)]
    [InlineData(League.Pedra, 8, 28)]
    [InlineData(League.Safira, 6, 26)]
    [InlineData(League.Rubi, 4, 26)]
    [InlineData(League.Ametista, 3, 26)]
    [InlineData(League.Diamante, 2, 26)]
    public void Zones_MatchSection54(League league, int lastPromoted, int? firstRelegated)
    {
        Assert.Equal(WeeklyOutcome.Promoted, LeagueRules.EvaluateWeek(league, lastPromoted, 5));
        Assert.Equal(WeeklyOutcome.Stays, LeagueRules.EvaluateWeek(league, lastPromoted + 1, 5));

        if (firstRelegated is null)
        {
            Assert.Equal(WeeklyOutcome.Stays, LeagueRules.EvaluateWeek(league, 30, 5));
        }
        else
        {
            Assert.Equal(WeeklyOutcome.Stays, LeagueRules.EvaluateWeek(league, firstRelegated.Value - 1, 5));
            Assert.Equal(WeeklyOutcome.Relegated, LeagueRules.EvaluateWeek(league, firstRelegated.Value, 5));
            Assert.Equal(WeeklyOutcome.Relegated, LeagueRules.EvaluateWeek(league, 30, 5));
        }
    }

    [Fact]
    public void FewerThanFiveDuels_StaysOutOfRanking()
    {
        Assert.Equal(WeeklyOutcome.NotRanked, LeagueRules.EvaluateWeek(League.Pedra, 1, 4));
        Assert.Equal(WeeklyOutcome.NotRanked, LeagueRules.EvaluateWeek(League.Pedra, 30, 0));
    }

    [Fact]
    public void Cristal_KeepsTop100_AndSendsTheRestToDiamante1()
    {
        Assert.Equal(WeeklyOutcome.Stays, LeagueRules.EvaluateCristal(100));
        Assert.Equal(WeeklyOutcome.Relegated, LeagueRules.EvaluateCristal(101));
        Assert.Equal((League.Diamante, 1), LeagueRules.Relegate(League.Cristal, 1));
        Assert.Throws<ArgumentException>(() => LeagueRules.EvaluateWeek(League.Cristal, 1, 10));
    }

    [Theory]
    [InlineData(League.Madeira, 3, League.Madeira, 2)] // exemplo da seção 5.4
    [InlineData(League.Madeira, 1, League.Pedra, 4)]   // exemplo da seção 5.4
    [InlineData(League.Rubi, 1, League.Ametista, 3)]   // quem sobe de Rubi 1 entra em Ametista
    [InlineData(League.Diamante, 1, League.Cristal, 1)] // quem sobe de Diamante 1 entra no Cristal
    [InlineData(League.Ametista, 3, League.Ametista, 2)]
    public void Promote_MovesUpOneDivision(League league, int division, League expectedLeague, int expectedDivision)
    {
        Assert.Equal((expectedLeague, expectedDivision), LeagueRules.Promote(league, division));
    }

    [Theory]
    [InlineData(League.Pedra, 3, League.Pedra, 4)]
    [InlineData(League.Pedra, 4, League.Madeira, 1)]
    [InlineData(League.Ametista, 3, League.Rubi, 1)]
    public void Relegate_MovesDownOneDivision(League league, int division, League expectedLeague, int expectedDivision)
    {
        Assert.Equal((expectedLeague, expectedDivision), LeagueRules.Relegate(league, division));
    }

    [Fact]
    public void EdgesOfTheLadder_Throw()
    {
        Assert.Throws<InvalidOperationException>(() => LeagueRules.Promote(League.Cristal, 1));
        Assert.Throws<InvalidOperationException>(() => LeagueRules.Relegate(League.Madeira, 4));
    }

    [Theory]
    [InlineData(League.Ametista, 4)]
    [InlineData(League.Pedra, 0)]
    [InlineData(League.Cristal, 2)]
    public void InvalidDivision_Throws(League league, int division)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LeagueRules.Promote(league, division));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(31)]
    public void PositionOutsideGroup_Throws(int position)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LeagueRules.EvaluateWeek(League.Pedra, position, 5));
    }
}
