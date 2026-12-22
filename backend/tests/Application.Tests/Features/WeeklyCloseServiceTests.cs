using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Domain.Enums;

namespace DevMania.Application.Tests.Features;

public sealed class WeeklyCloseServiceTests
{
    private readonly LeagueTestBed bed = new();

    [Fact]
    public async Task FullGroup_Pedra2_Top8Promote_Last3Relegate()
    {
        var ids = await bed.SeedGroupAsync(League.Pedra, 2, LeagueTestBed.Descending(30));
        bed.GoToNextWeek();

        var report = await bed.Close.CloseDueWeeksAsync(bed.Now, CancellationToken.None);

        var week = Assert.Single(report.ClosedWeeks);
        Assert.Equal((1, 8, 19, 3, 0), (week.Groups, week.Promoted, week.Stayed, week.Relegated, week.NotRanked));

        for (var i = 0; i < 30; i++)
        {
            var expected = i < 8 ? (League.Pedra, 1) : i < 27 ? (League.Pedra, 2) : (League.Pedra, 3);
            Assert.Equal(expected, bed.DivisionOf(ids[i]));

            var member = bed.Leagues.Members.Single(m => m.UserId == ids[i]);
            Assert.Equal(i + 1, member.FinalPosition);
        }

        Assert.All(bed.Leagues.Groups, g => Assert.NotNull(g.ClosedAt));
        Assert.Equal(LeagueWeekStatus.Closed, bed.Leagues.Weeks[0].Status);

        Assert.Equal(30, bed.Social.Messages.Count(m => m.Kind == InboxKind.WeekResult));
        Assert.Equal("Você subiu para Pedra 1!", bed.Social.Messages.Single(m => m.UserId == ids[0]).Title);
        Assert.Equal("Você continua em Pedra 2", bed.Social.Messages.Single(m => m.UserId == ids[10]).Title);
        Assert.Equal("Você desceu para Pedra 3", bed.Social.Messages.Single(m => m.UserId == ids[29]).Title);
        Assert.Contains("30º lugar", bed.Social.Messages.Single(m => m.UserId == ids[29]).Body);
        Assert.Equal(WeeklyOutcome.Promoted, bed.Social.Messages.Single(m => m.UserId == ids[0]).WeekOutcome);
        Assert.Equal(WeeklyOutcome.Stays, bed.Social.Messages.Single(m => m.UserId == ids[10]).WeekOutcome);
        Assert.Equal(WeeklyOutcome.Relegated, bed.Social.Messages.Single(m => m.UserId == ids[29]).WeekOutcome);
    }

    [Fact]
    public async Task IncompleteGroup_Safira3With9_ProportionalZones()
    {
        // 9 de 30: Safira sobe round(6 × 9/30) = 2 e desce round(5 × 9/30) = 2.
        var ids = await bed.SeedGroupAsync(League.Safira, 3, LeagueTestBed.Descending(9));
        bed.GoToNextWeek();

        var report = await bed.Close.CloseDueWeeksAsync(bed.Now, CancellationToken.None);

        Assert.Equal((2, 5, 2), (report.ClosedWeeks[0].Promoted, report.ClosedWeeks[0].Stayed, report.ClosedWeeks[0].Relegated));
        Assert.Equal((League.Safira, 2), bed.DivisionOf(ids[0]));
        Assert.Equal((League.Safira, 2), bed.DivisionOf(ids[1]));
        Assert.All(ids.Skip(2).Take(5), id => Assert.Equal((League.Safira, 3), bed.DivisionOf(id)));
        Assert.Equal((League.Safira, 4), bed.DivisionOf(ids[7]));
        Assert.Equal((League.Safira, 4), bed.DivisionOf(ids[8]));
    }

    [Fact]
    public async Task IncompleteGroup_Madeira1With3_TopGoesToPedra_NobodyRelegated()
    {
        var ids = await bed.SeedGroupAsync(League.Madeira, 1, [300m, 200m, 100m]);
        bed.GoToNextWeek();

        await bed.Close.CloseDueWeeksAsync(bed.Now, CancellationToken.None);

        Assert.Equal((League.Pedra, 4), bed.DivisionOf(ids[0]));
        Assert.Equal((League.Madeira, 1), bed.DivisionOf(ids[1]));
        Assert.Equal((League.Madeira, 1), bed.DivisionOf(ids[2]));
    }

    [Fact]
    public async Task FewerThanFiveMatches_StaysOutOfTheRanking_InTheSameDivision()
    {
        var ids = await bed.SeedGroupAsync(League.Pedra, 2, LeagueTestBed.Descending(4));
        var casual = bed.AddPlayer(League.Pedra, 2);
        await bed.PlayAsync(casual, matches: 3, wins: 3); // 375 bits, mais que todos, mas só 3 partidas

        bed.GoToNextWeek();
        var report = await bed.Close.CloseDueWeeksAsync(bed.Now, CancellationToken.None);

        Assert.Equal(1, report.ClosedWeeks[0].NotRanked);
        Assert.Equal((League.Pedra, 2), bed.DivisionOf(casual));
        var row = bed.Leagues.Members.Single(m => m.UserId == casual);
        Assert.Equal((WeeklyOutcome.NotRanked, (int?)null, false), (row.Outcome!.Value, row.FinalPosition, row.HasGroup));
        var notice = bed.Social.Messages.Single(m => m.UserId == casual);
        Assert.Equal(("Semana encerrada: fora do ranking", "Você jogou 3 de 5 duelos e continua em Pedra 2."), (notice.Title, notice.Body));

        // O grupo de 4 fecha sem ele: Pedra sobe round(8 × 4/30) = 1.
        Assert.Equal((League.Pedra, 1), bed.DivisionOf(ids[0]));
    }

    [Fact]
    public async Task TiedBits_HigherOverallRatingGoesFirst()
    {
        // Mesmo bits; o segundo a entrar tem rating maior e fica em 1º (sobe).
        var ids = await bed.SeedGroupAsync(League.Pedra, 2, [100m, 100m, 50m, 40m], ratings: [600, 700, 500, 500]);
        bed.GoToNextWeek();

        await bed.Close.CloseDueWeeksAsync(bed.Now, CancellationToken.None);

        Assert.Equal(1, bed.Leagues.Members.Single(m => m.UserId == ids[1]).FinalPosition);
        Assert.Equal(2, bed.Leagues.Members.Single(m => m.UserId == ids[0]).FinalPosition);
        Assert.Equal((League.Pedra, 1), bed.DivisionOf(ids[1]));
        Assert.Equal((League.Pedra, 2), bed.DivisionOf(ids[0]));
    }

    [Fact]
    public async Task TopLeague_RanksByOverallRating_NotBits()
    {
        // Ametista 2: bits não contam; quem tem o maior rating geral sobe.
        var ids = await bed.SeedGroupAsync(League.Ametista, 2, [0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m],
            ratings: [1500, 1600, 1700, 1800, 1900, 2000, 2100, 2200, 2300, 2400]);
        bed.GoToNextWeek();

        await bed.Close.CloseDueWeeksAsync(bed.Now, CancellationToken.None);

        // 10 de 30: sobe round(3 × 10/30) = 1, desce round(5 × 10/30) = 2.
        Assert.Equal((League.Ametista, 1), bed.DivisionOf(ids[9]));
        Assert.Equal((League.Ametista, 3), bed.DivisionOf(ids[0]));
        Assert.Equal((League.Ametista, 3), bed.DivisionOf(ids[1]));
        Assert.Equal((League.Ametista, 2), bed.DivisionOf(ids[2]));
    }

    [Fact]
    public async Task Cristal_Over100Ranked_BottomGoesBackToDiamante1()
    {
        var ratings = Enumerable.Range(0, 103).Select(i => 3000 - i).ToList();
        var ids = await bed.SeedGroupAsync(League.Cristal, 1, Enumerable.Repeat(0m, 103).ToList(), ratings);
        var casual = bed.AddPlayer(League.Cristal, 1, rating: 1000);
        await bed.PlayAsync(casual, matches: 2);

        bed.GoToNextWeek();
        var report = await bed.Close.CloseDueWeeksAsync(bed.Now, CancellationToken.None);

        Assert.Equal((100, 3, 1), (report.ClosedWeeks[0].Stayed, report.ClosedWeeks[0].Relegated, report.ClosedWeeks[0].NotRanked));
        Assert.All(ids.Take(100), id => Assert.Equal((League.Cristal, 1), bed.DivisionOf(id)));
        Assert.All(ids.Skip(100), id => Assert.Equal((League.Diamante, 1), bed.DivisionOf(id)));
        Assert.Equal((League.Cristal, 1), bed.DivisionOf(casual)); // menos de 5 partidas: permanece
    }

    [Fact]
    public async Task Diamante1_Promotes_ToCristal()
    {
        var ids = await bed.SeedGroupAsync(League.Diamante, 1, Enumerable.Repeat(0m, 30).ToList(),
            Enumerable.Range(0, 30).Select(i => 2500 - i * 10).ToList());
        bed.GoToNextWeek();

        await bed.Close.CloseDueWeeksAsync(bed.Now, CancellationToken.None);

        Assert.Equal((League.Cristal, 1), bed.DivisionOf(ids[0]));
        Assert.Equal((League.Cristal, 1), bed.DivisionOf(ids[1]));
        Assert.Equal((League.Diamante, 1), bed.DivisionOf(ids[2]));
        Assert.Equal((League.Diamante, 2), bed.DivisionOf(ids[29]));
    }

    [Fact]
    public async Task RunningTwice_ChangesNothing()
    {
        var ids = await bed.SeedGroupAsync(League.Pedra, 2, LeagueTestBed.Descending(30));
        bed.GoToNextWeek();

        await bed.Close.CloseDueWeeksAsync(bed.Now, CancellationToken.None);
        var after = ids.Select(bed.DivisionOf).ToList();

        var again = await bed.Close.CloseDueWeeksAsync(bed.Now, CancellationToken.None);

        Assert.Empty(again.ClosedWeeks);
        Assert.Equal(after, ids.Select(bed.DivisionOf).ToList());
        Assert.Equal(2, bed.Leagues.Weeks.Count); // a fechada e a nova
    }

    [Fact]
    public async Task NewWeek_StartsFromZero()
    {
        var ids = await bed.SeedGroupAsync(League.Pedra, 2, LeagueTestBed.Descending(30));
        bed.GoToNextWeek();
        var report = await bed.Close.CloseDueWeeksAsync(bed.Now, CancellationToken.None);

        Assert.Equal(LeagueTestBed.CurrentWeekBounds.EndsAt, report.CurrentWeekStartsAt);
        Assert.Equal(LeagueTestBed.CurrentWeekBounds.EndsAt.AddDays(7), report.CurrentWeekEndsAt);

        await bed.PlayAsync(ids[0], matches: 1, wins: 1);
        var mine = await bed.Service.GetMyGroupAsync(ids[0], bed.Now, CancellationToken.None);

        Assert.Equal((League.Pedra, 1), (mine.League!.Value, mine.Division!.Value)); // subiu
        Assert.Equal((125m, 1, false), (mine.Bits, mine.MatchesPlayed, mine.InGroup));
    }

    [Fact]
    public async Task PlayerWhoFinishesFiveMatchesBeforeTheClose_JoinsAGroupOfTheNewDivision()
    {
        var ids = await bed.SeedGroupAsync(League.Pedra, 2, LeagueTestBed.Descending(30));

        // Já é a semana nova, mas o job ainda não rodou: a semana anterior está aberta.
        bed.GoToNextWeek();
        await bed.Service.EnsureCurrentWeekAsync(bed.Now, CancellationToken.None);
        await bed.PlayAsync(ids[0], matches: 5, wins: 5);

        var waiting = await bed.Service.GetMyGroupAsync(ids[0], bed.Now, CancellationToken.None);
        Assert.Equal((false, true, 625m), (waiting.InGroup, waiting.WaitingForWeekClose, waiting.Bits));

        var report = await bed.Close.CloseDueWeeksAsync(bed.Now, CancellationToken.None);

        Assert.Equal(1, report.PlacedInGroups);
        var placed = await bed.Service.GetMyGroupAsync(ids[0], bed.Now, CancellationToken.None);
        Assert.True(placed.InGroup);
        Assert.Equal((League.Pedra, 1), (placed.League!.Value, placed.Division!.Value)); // o grupo já é o da divisão nova
        Assert.Equal(625m, placed.Bits);
    }

    [Fact]
    public async Task ForceClose_EndsTheCurrentWeekNow()
    {
        var ids = await bed.SeedGroupAsync(League.Pedra, 2, LeagueTestBed.Descending(30));
        bed.Time.Advance(TimeSpan.FromMinutes(5));

        var report = await bed.Close.ForceCloseCurrentWeekAsync(bed.Now, CancellationToken.None);

        var closed = Assert.Single(report.ClosedWeeks);
        Assert.Equal(bed.Now, closed.EndsAt);
        Assert.Equal(bed.Now, report.CurrentWeekStartsAt);
        Assert.Equal(LeagueTestBed.CurrentWeekBounds.EndsAt, report.CurrentWeekEndsAt);
        Assert.Equal((League.Pedra, 1), bed.DivisionOf(ids[0]));

        // A partida seguinte já cai na semana nova.
        bed.Time.Advance(TimeSpan.FromMinutes(1));
        await bed.PlayAsync(ids[0], matches: 1, wins: 1);
        var row = bed.Leagues.Members.Single(m => m.UserId == ids[0] && m.WeekId == report.CurrentWeekId);
        Assert.Equal(125m, row.Bits);
    }

    [Fact]
    public async Task ForceClose_RightWhenTheWeekStarted_IsRefused()
    {
        await bed.Service.EnsureCurrentWeekAsync(bed.Now, CancellationToken.None);
        bed.Time.Advance(TimeSpan.FromMinutes(1));
        await bed.Close.ForceCloseCurrentWeekAsync(bed.Now, CancellationToken.None);

        var error = await Assert.ThrowsAsync<AppException>(() => bed.Close.ForceCloseCurrentWeekAsync(bed.Now, CancellationToken.None));
        Assert.Equal("week_just_started", error.Code);
    }

    [Fact]
    public void WeekBounds_AreSundayMidnightInSaoPaulo()
    {
        var (start, end) = GameCalendar.WeekBoundsUtc(new DateTime(2026, 12, 17, 15, 0, 0, DateTimeKind.Utc));

        Assert.Equal(new DateTime(2026, 12, 13, 3, 0, 0, DateTimeKind.Utc), start);
        Assert.Equal(new DateTime(2026, 12, 20, 3, 0, 0, DateTimeKind.Utc), end);

        // Sábado 23h59 em São Paulo ainda é a mesma semana.
        Assert.Equal(start, GameCalendar.WeekBoundsUtc(new DateTime(2026, 12, 20, 2, 59, 0, DateTimeKind.Utc)).StartsAt);
        Assert.Equal(end, GameCalendar.WeekBoundsUtc(new DateTime(2026, 12, 20, 3, 0, 0, DateTimeKind.Utc)).StartsAt);
    }
}

public sealed class LeagueServiceTests
{
    private readonly LeagueTestBed bed = new();

    private Task<WeeklyMatchResult> RecordAsync(Guid userId, bool won, int roundsWon, int roundsLost, GameMode mode = GameMode.Fit) =>
        bed.Service.RecordRankedMatchAsync(userId, mode, won, roundsWon, roundsLost, bed.Now, CancellationToken.None);

    [Theory]
    [InlineData(GameMode.Fit, true, 2, 0, 125)]
    [InlineData(GameMode.Fit, true, 2, 1, 100)]
    [InlineData(GameMode.Fit, false, 1, 2, 10)]
    [InlineData(GameMode.Fit, false, 0, 2, 0)]
    [InlineData(GameMode.Fix, true, 2, 0, 150)]
    [InlineData(GameMode.Style, true, 2, 0, 137.5)]
    public async Task Bits_FollowTheCalculator(GameMode mode, bool won, int roundsWon, int roundsLost, double expectedBits)
    {
        var expected = (decimal)expectedBits;
        var id = bed.AddPlayer(League.Rubi, 2);
        await bed.Service.EnsureCurrentWeekAsync(bed.Now, CancellationToken.None);

        var result = await RecordAsync(id, won, roundsWon, roundsLost, mode);

        Assert.Equal((expected, true), (result.Bits, result.Counted));
        Assert.Equal(expected, bed.Leagues.Members.Single().Bits);
    }

    [Fact]
    public async Task OnlyTheFirst20Matches_AddBits()
    {
        var id = bed.AddPlayer(League.Pedra, 3);
        await bed.Service.EnsureCurrentWeekAsync(bed.Now, CancellationToken.None);
        await bed.PlayAsync(id, matches: 20, wins: 20);

        var extra = await RecordAsync(id, true, 2, 0);

        Assert.Equal((0m, false), (extra.Bits, extra.Counted));
        var row = bed.Leagues.Members.Single();
        Assert.Equal((2500m, 20, 21), (row.Bits, row.MatchesCounted, row.MatchesPlayed));
    }

    [Fact]
    public async Task TopLeague_CountsTheMatch_WithoutBits()
    {
        var id = bed.AddPlayer(League.Ametista, 3);
        await bed.Service.EnsureCurrentWeekAsync(bed.Now, CancellationToken.None);

        var result = await RecordAsync(id, true, 2, 0);

        Assert.Equal((0m, true), (result.Bits, result.Counted));
        Assert.Equal(1, bed.Leagues.Members.Single().MatchesPlayed);
    }

    [Fact]
    public async Task FifthMatch_JoinsAGroup_The31stOpensAnother()
    {
        await bed.Service.EnsureCurrentWeekAsync(bed.Now, CancellationToken.None);
        var players = Enumerable.Range(0, 31).Select(_ => bed.AddPlayer(League.Pedra, 3)).ToList();

        await bed.PlayAsync(players[0], matches: 4);
        Assert.False(bed.Leagues.Members.Single().HasGroup);

        await bed.PlayAsync(players[0], matches: 1);
        Assert.True(bed.Leagues.Members.Single().HasGroup);

        foreach (var id in players.Skip(1))
        {
            await bed.PlayAsync(id, matches: 5);
        }

        Assert.Equal(2, bed.Leagues.Groups.Count);
        Assert.Equal(30, bed.Leagues.Groups[0].MemberCount);
        Assert.Equal(1, bed.Leagues.Groups[1].MemberCount);
    }

    [Fact]
    public async Task GroupsAreSeparatedByDivision()
    {
        await bed.Service.EnsureCurrentWeekAsync(bed.Now, CancellationToken.None);
        var a = bed.AddPlayer(League.Pedra, 3);
        var b = bed.AddPlayer(League.Pedra, 2);

        await bed.PlayAsync(a, matches: 5);
        await bed.PlayAsync(b, matches: 5);

        Assert.Equal(2, bed.Leagues.Groups.Count);
    }

    [Fact]
    public async Task MyGroup_ShowsTheStandingsWithZones()
    {
        var ids = await bed.SeedGroupAsync(League.Safira, 3, LeagueTestBed.Descending(9));

        var mine = await bed.Service.GetMyGroupAsync(ids[8], bed.Now, CancellationToken.None);

        Assert.True(mine.InGroup);
        Assert.Equal((RankingMetric.Bits, 9, 2, 2), (mine.Metric, mine.GroupSize, mine.PromotionCount, mine.RelegationCount));
        Assert.Equal((9, LeagueZone.Relegation), (mine.Position!.Value, mine.Zone!.Value));
        Assert.Equal(ids, mine.Standings.Select(s => s.UserId).ToList());
        Assert.Equal(LeagueZone.Promotion, mine.Standings[1].Zone);
        Assert.Equal(LeagueZone.Stay, mine.Standings[2].Zone);
        Assert.Equal(500, mine.Standings[0].OverallRating); // Safira: rating visível
        Assert.True(mine.Standings[8].IsYou);
    }

    [Fact]
    public async Task MyGroup_InTheBase_HidesTheRating()
    {
        var ids = await bed.SeedGroupAsync(League.Pedra, 1, [10m, 5m]);

        var mine = await bed.Service.GetMyGroupAsync(ids[0], bed.Now, CancellationToken.None);

        Assert.All(mine.Standings, s => Assert.Null(s.OverallRating));
    }

    [Fact]
    public async Task MyGroup_BeforeTheFifthMatch_ShowsProgressOnly()
    {
        var id = bed.AddPlayer(League.Madeira, 4);
        await bed.Service.EnsureCurrentWeekAsync(bed.Now, CancellationToken.None);
        await bed.PlayAsync(id, matches: 2, wins: 1);

        var mine = await bed.Service.GetMyGroupAsync(id, bed.Now, CancellationToken.None);

        Assert.False(mine.InGroup);
        Assert.Empty(mine.Standings);
        Assert.Equal((125m, 2, 5), (mine.Bits, mine.MatchesPlayed, mine.MinimumMatches));
        Assert.Equal(LeagueTestBed.CurrentWeekBounds.EndsAt, mine.WeekEndsAt);
    }

    [Fact]
    public async Task Global_ListsCristalByRating_WithTheMinimum()
    {
        var ranked = await bed.SeedGroupAsync(League.Cristal, 1, [0m, 0m], ratings: [2000, 2500]);
        var casual = bed.AddPlayer(League.Cristal, 1, rating: 3000);

        var global = await bed.Service.GetGlobalAsync(casual, bed.Now, CancellationToken.None);

        Assert.Equal(new[] { ranked[1], ranked[0], casual }, global.Players.Select(p => p.UserId).ToArray());
        Assert.Equal(new int?[] { 1, 2, null }, global.Players.Select(p => p.Position).ToArray());
        Assert.True(global.Players[2].IsYou);
        Assert.False(global.Players[2].Ranked);
    }
}
