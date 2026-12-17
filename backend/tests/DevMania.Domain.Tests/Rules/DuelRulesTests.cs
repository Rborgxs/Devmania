using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Tests.Rules;

public class DuelRulesTests
{
    // Faixas de 100 a partir de 550 (Apêndice A.6).
    [Theory]
    [InlineData(500, 500, League.Madeira)]
    [InlineData(500, 598, League.Madeira)]  // média 549
    [InlineData(500, 600, League.Pedra)]    // média 550
    [InlineData(640, 660, League.Safira)]   // média 650
    [InlineData(800, 800, League.Rubi)]
    [InlineData(900, 900, League.Ametista)]
    [InlineData(1000, 1049, League.Diamante)]
    [InlineData(1000, 1100, League.Cristal)] // média 1050
    public void MatchLeague_UsesAverageRating(int a, int b, League expected)
    {
        Assert.Equal(expected, DuelRules.MatchLeague(a, b));
    }

    // Tabela de rodadas por liga (Apêndice A.6).
    [Theory]
    [InlineData(League.Madeira, Difficulty.Easy, Difficulty.Easy, Difficulty.Medium)]
    [InlineData(League.Pedra, Difficulty.Easy, Difficulty.Medium, Difficulty.Medium)]
    [InlineData(League.Safira, Difficulty.Easy, Difficulty.Medium, Difficulty.Hard)]
    [InlineData(League.Rubi, Difficulty.Medium, Difficulty.Medium, Difficulty.Hard)]
    [InlineData(League.Ametista, Difficulty.Medium, Difficulty.Hard, Difficulty.Hard)]
    [InlineData(League.Diamante, Difficulty.Hard, Difficulty.Hard, Difficulty.Hard)]
    [InlineData(League.Cristal, Difficulty.Hard, Difficulty.Hard, Difficulty.Hard)]
    public void RoundDifficulty_FollowsLeagueTable(League league, Difficulty r1, Difficulty r2, Difficulty r3)
    {
        Assert.Equal([r1, r2, r3], [DuelRules.RoundDifficulty(league, 1), DuelRules.RoundDifficulty(league, 2), DuelRules.RoundDifficulty(league, 3)]);
    }

    [Fact]
    public void LastRound_IsAlwaysTheHardest()
    {
        foreach (var league in Enum.GetValues<League>())
        {
            var last = DuelRules.RoundDifficulty(league, 3);
            Assert.True(last >= DuelRules.RoundDifficulty(league, 1) && last >= DuelRules.RoundDifficulty(league, 2), league.ToString());
        }
    }

    [Theory]
    [InlineData(0, 50)]
    [InlineData(59, 50)]
    [InlineData(60, 100)]
    [InlineData(120, 200)]
    [InlineData(180, 250)]
    [InlineData(240, 300)]
    [InlineData(300, 350)]
    [InlineData(600, 600)]
    public void MatchmakingWindow_GrowsEveryMinute(int seconds, int window)
    {
        Assert.Equal(window, DuelRules.MatchmakingWindow(TimeSpan.FromSeconds(seconds)));
    }

    [Fact]
    public void Rewards_WinAndLoss()
    {
        var (winner, loser) = DuelRules.RegularOutcome();
        Assert.Equal(new DuelPlayerOutcome(true, true, 30), winner);
        Assert.Equal(new DuelPlayerOutcome(true, false, 10), loser);
    }

    [Fact]
    public void Forfeit_InFirstRound_QuitterKeepsRatingAndGetsNoGold()
    {
        var (winner, quitter) = DuelRules.ForfeitOutcome(1);
        Assert.Equal(new DuelPlayerOutcome(true, true, 30), winner);
        Assert.Equal(new DuelPlayerOutcome(false, false, 0), quitter);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void Forfeit_FromSecondRound_IsARegularLoss(int round)
    {
        var (winner, quitter) = DuelRules.ForfeitOutcome(round);
        Assert.Equal(new DuelPlayerOutcome(true, true, 30), winner);
        Assert.Equal(new DuelPlayerOutcome(true, false, 10), quitter);
    }
}
