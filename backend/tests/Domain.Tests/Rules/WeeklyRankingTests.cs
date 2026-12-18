using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Tests.Rules;

/// <summary>Zonas proporcionais e ordem do ranking semanal (seção 5.4 e Apêndice A.8).</summary>
public class WeeklyRankingTests
{
    // Grupo cheio: as zonas são exatamente as da tabela da seção 5.4.
    [Theory]
    [InlineData(League.Madeira, 10, 0)]
    [InlineData(League.Pedra, 8, 3)]
    [InlineData(League.Safira, 6, 5)]
    [InlineData(League.Rubi, 4, 5)]
    [InlineData(League.Ametista, 3, 5)]
    [InlineData(League.Diamante, 2, 5)]
    public void FullGroup_ZonesMatchTheTable(League league, int promotion, int relegation)
    {
        Assert.Equal(new WeeklyZones(promotion, relegation), LeagueRules.Zones(league, 30));
    }

    // Grupo incompleto: P × n / 30 e R × n / 30, arredondando 0,5 para cima.
    [Theory]
    [InlineData(League.Madeira, 9, 3, 0)]
    [InlineData(League.Pedra, 9, 2, 1)]
    [InlineData(League.Safira, 9, 2, 2)]
    [InlineData(League.Rubi, 9, 1, 2)]
    [InlineData(League.Ametista, 9, 1, 2)]
    [InlineData(League.Diamante, 9, 1, 2)]
    [InlineData(League.Madeira, 3, 1, 0)]
    [InlineData(League.Pedra, 3, 1, 0)]
    [InlineData(League.Safira, 3, 1, 1)]
    [InlineData(League.Rubi, 3, 0, 1)]
    [InlineData(League.Safira, 1, 0, 0)]
    public void IncompleteGroup_ZonesAreProportional(League league, int groupSize, int promotion, int relegation)
    {
        Assert.Equal(new WeeklyZones(promotion, relegation), LeagueRules.Zones(league, groupSize));
    }

    [Fact]
    public void Zones_NeverOverlap_InAnyGroupSize()
    {
        foreach (var league in Enum.GetValues<League>().Where(l => l != League.Cristal))
        {
            for (var size = 1; size <= LeagueRules.GroupSize; size++)
            {
                var zones = LeagueRules.Zones(league, size);
                Assert.True(zones.Promotion + zones.Relegation <= size, $"{league} com {size}");
            }
        }
    }

    [Fact]
    public void IncompleteGroup_EvaluatesByTheProportionalZones()
    {
        // Pedra com 9: sobem 1º e 2º, desce o 9º.
        Assert.Equal(WeeklyOutcome.Promoted, LeagueRules.EvaluateWeek(League.Pedra, 2, 9));
        Assert.Equal(WeeklyOutcome.Stays, LeagueRules.EvaluateWeek(League.Pedra, 3, 9));
        Assert.Equal(WeeklyOutcome.Stays, LeagueRules.EvaluateWeek(League.Pedra, 8, 9));
        Assert.Equal(WeeklyOutcome.Relegated, LeagueRules.EvaluateWeek(League.Pedra, 9, 9));

        // Madeira nunca rebaixa, nem no último lugar.
        Assert.Equal(WeeklyOutcome.Stays, LeagueRules.EvaluateWeek(League.Madeira, 9, 9));
        Assert.Throws<ArgumentOutOfRangeException>(() => LeagueRules.EvaluateWeek(League.Pedra, 10, 9));
    }

    [Fact]
    public void Bits_TieGoesToHigherOverallRating_ThenWhoJoinedFirst()
    {
        var t0 = new DateTime(2026, 12, 13, 3, 0, 0, DateTimeKind.Utc);
        var a = new RankingEntry(Guid.NewGuid(), 225m, 510, t0.AddHours(2));
        var b = new RankingEntry(Guid.NewGuid(), 225m, 530, t0.AddHours(3));
        var c = new RankingEntry(Guid.NewGuid(), 225m, 510, t0.AddHours(1));
        var d = new RankingEntry(Guid.NewGuid(), 300m, 400, t0.AddHours(9));

        var ordered = WeeklyRanking.Order([a, b, c, d], RankingMetric.Bits);

        Assert.Equal([d.UserId, b.UserId, c.UserId, a.UserId], ordered.Select(e => e.UserId));
    }

    [Fact]
    public void TopLeagues_OrderByOverallRating_TieGoesToWhoJoinedFirst()
    {
        var t0 = new DateTime(2026, 12, 13, 3, 0, 0, DateTimeKind.Utc);
        var a = new RankingEntry(Guid.NewGuid(), 0m, 900, t0.AddHours(5));
        var b = new RankingEntry(Guid.NewGuid(), 0m, 900, t0.AddHours(1));
        var c = new RankingEntry(Guid.NewGuid(), 0m, 950.5, t0.AddHours(9));

        var ordered = WeeklyRanking.Order([a, b, c], RankingMetric.OverallRating);

        Assert.Equal([c.UserId, b.UserId, a.UserId], ordered.Select(e => e.UserId));
    }

    [Theory]
    [InlineData(GameMode.Fit, League.Madeira)]
    [InlineData(GameMode.Fix, League.Safira)]
    [InlineData(GameMode.Style, League.Rubi)]
    public void Modes_UnlockAtTheirLeague(GameMode mode, League league)
    {
        Assert.Equal(league, LeagueRules.UnlocksAt(mode));
        Assert.Contains(mode, LeagueRules.UnlockedModes(league));
        if (league > League.Madeira)
        {
            Assert.DoesNotContain(mode, LeagueRules.UnlockedModes(league - 1));
        }
    }
}
