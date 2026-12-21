using DevMania.Domain.Common;
using DevMania.Domain.Enums;
using DevMania.Domain.Tournaments;

namespace DevMania.Domain.Tests.Rules;

public class TournamentRulesTests
{
    private static readonly DateTime T0 = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Quarter = new(2026, 12, 25, 23, 0, 0, DateTimeKind.Utc);

    private static List<TournamentSeedInput> Entries(params int[] ratings) =>
        ratings.Select((r, i) => new TournamentSeedInput(Guid.NewGuid(), r, T0.AddMinutes(i))).ToList();

    [Fact]
    public void Seeds_FollowTheModeRating_TiesGoToWhoRegisteredFirst()
    {
        var entries = Entries(600, 900, 700, 700);
        var seats = TournamentRules.Seed(entries);

        Assert.Equal([1, 2, 3, 4], seats.Select(s => s.Seed));
        Assert.Equal([entries[1].UserId, entries[2].UserId, entries[3].UserId, entries[0].UserId], seats.Select(s => s.UserId));
    }

    [Fact]
    public void FullBracket_Pairs1x8_4x5_3x6_2x7()
    {
        var seats = TournamentRules.Seed(Entries(800, 700, 600, 500, 400, 300, 200, 100));
        var pairs = TournamentRules.FirstRound(seats).Select(p => (p.A!.Seed, p.B!.Seed)).ToList();

        Assert.Equal([(1, 8), (4, 5), (3, 6), (2, 7)], pairs);
    }

    [Theory]
    [InlineData(4, 4)]
    [InlineData(5, 3)]
    [InlineData(6, 2)]
    [InlineData(7, 1)]
    public void MissingSeats_AreByesForTheTopSeeds(int entries, int byes)
    {
        var seats = TournamentRules.Seed(Entries(Enumerable.Range(0, entries).Select(i => 1000 - i * 10).ToArray()));
        var pairs = TournamentRules.FirstRound(seats);

        Assert.Equal(byes, pairs.Count(p => p.B is null));
        Assert.All(pairs, p => Assert.NotNull(p.A));
        Assert.All(pairs.Where(p => p.B is null), p => Assert.True(p.A!.Seed <= byes));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(9)]
    public void TheBracketNeeds4To8Players(int count)
    {
        var seats = Enumerable.Range(1, count).Select(i => new TournamentSeat(Guid.NewGuid(), i, 500)).ToList();
        Assert.Throws<ArgumentOutOfRangeException>(() => TournamentRules.FirstRound(seats));
    }

    [Fact]
    public void Windows_AreFridaySaturdaySunday_20hTo23h_ReadyUntil21h()
    {
        var final = TournamentRules.Window(Quarter, 3);
        Assert.Equal(Quarter.AddDays(2), final.StartsAt);
        Assert.Equal(final.StartsAt.AddHours(1), final.ReadyDeadline);
        Assert.Equal(final.StartsAt.AddHours(3), final.EndsAt);
        Assert.Throws<ArgumentOutOfRangeException>(() => TournamentRules.Window(Quarter, 4));
    }

    [Theory]
    [InlineData(true, false, TournamentMatchResult.WalkOver)]
    [InlineData(false, true, TournamentMatchResult.WalkOver)]
    [InlineData(false, false, TournamentMatchResult.NoShow)]
    [InlineData(true, true, null)]
    public void NoShow_WhoClickedReadyWins_NobodyMeansBothOut(bool readyA, bool readyB, TournamentMatchResult? expected) =>
        Assert.Equal(expected, TournamentRules.ResolveNoShow(readyA, readyB));

    [Theory]
    [InlineData(1, 50)]
    [InlineData(2, 25)]
    [InlineData(3, 10)]
    [InlineData(5, 0)]
    public void Prizes_AreInJewels(int place, int jewels) => Assert.Equal(jewels, TournamentRules.Prize(place));

    [Theory]
    [InlineData(League.Pedra, GameMode.Fit, false)]
    [InlineData(League.Safira, GameMode.Fit, true)]
    [InlineData(League.Safira, GameMode.Fix, true)]
    [InlineData(League.Safira, GameMode.Style, false)]
    [InlineData(League.Rubi, GameMode.Style, true)]
    public void Joining_NeedsSafira_AndTheModeOfTheMonth(League league, GameMode mode, bool allowed) =>
        Assert.Equal(allowed, TournamentRules.CanJoin(league, mode));

    [Theory]
    [InlineData("2026-12-20", "2026-12-25")]
    [InlineData("2026-12-25", "2026-12-25")]
    [InlineData("2026-12-26", "2026-12-25")]
    [InlineData("2026-12-27", "2027-01-01")]
    public void EachGameWeek_HasTheTournamentOfItsFriday(string day, string friday) =>
        Assert.Equal(DateOnly.Parse(friday), TournamentRules.FridayOf(DateOnly.Parse(day)));

    [Fact]
    public void Seasons_ChangeEveryMonth_RotatingFitFixFitStyle()
    {
        var modes = Enumerable.Range(1, 8).Select(m => SeasonRules.For(new DateOnly(2027, (m - 1) % 12 + 1, 10)).Mode).ToList();
        Assert.Equal(modes.Take(4), modes.Skip(4));
        Assert.Equal(2, modes.Take(4).Count(m => m == GameMode.Fit));
        Assert.Contains(GameMode.Fix, modes);
        Assert.Contains(GameMode.Style, modes);
        Assert.Equal("2027-03", SeasonRules.For(new DateOnly(2027, 3, 31)).Key);
    }

    [Fact]
    public void Entries_StopAt8_AndAtTheDeadline()
    {
        var tournament = new Tournament(new DateOnly(2026, 12, 25), GameMode.Fit, "2026-12", T0.AddDays(4), Quarter, T0);
        for (var i = 0; i < TournamentRules.Capacity; i++)
        {
            tournament.AddEntry(T0);
        }

        Assert.Equal("tournament_full", Assert.Throws<DomainException>(() => tournament.AddEntry(T0)).Code);
        Assert.Equal("tournament_closed", Assert.Throws<DomainException>(() => tournament.RemoveEntry(T0.AddDays(5))).Code);
    }

    [Fact]
    public void Ready_OnlyForThePlayers_InTheWindow()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var match = new TournamentMatch(Guid.NewGuid(), 1, 0, a, b);
        var window = TournamentRules.Window(Quarter, 1);

        Assert.Equal("tournament_not_ready_time", Assert.Throws<DomainException>(() => match.MarkReady(a, Quarter.AddMinutes(-1), window)).Code);
        Assert.Equal("tournament_not_player", Assert.Throws<DomainException>(() => match.MarkReady(Guid.NewGuid(), Quarter, window)).Code);

        match.MarkReady(a, Quarter, window);
        match.MarkReady(b, Quarter.AddMinutes(59), window);
        Assert.True(match.BothReady);
    }

    [Fact]
    public void WalkOver_GoesToWhoClickedReady()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var match = new TournamentMatch(Guid.NewGuid(), 1, 0, a, b);
        match.MarkReady(b, Quarter, TournamentRules.Window(Quarter, 1));

        match.ApplyNoShow(Quarter.AddHours(1));

        Assert.Equal((TournamentMatchResult.WalkOver, b), (match.Result, match.WinnerId));
    }

    [Fact]
    public void AnnulledDuel_BringsThePairBackToReady_UntilTheEndOfTheWindow()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var match = new TournamentMatch(Guid.NewGuid(), 1, 0, a, b);
        var window = TournamentRules.Window(Quarter, 1);
        match.MarkReady(a, Quarter, window);
        match.MarkReady(b, Quarter, window);
        match.AttachMatch(Guid.NewGuid());

        match.ResetAfterAnnul();

        Assert.Equal((false, false, (Guid?)null, true), (match.ReadyA, match.ReadyB, match.MatchId, match.Rematch));
        Assert.Equal(window.EndsAt, match.ReadyDeadline(window));
        match.MarkReady(a, Quarter.AddHours(2), window);
        Assert.True(match.ReadyA);
    }

    [Fact]
    public void AResolvedMatch_StaysResolved()
    {
        var a = Guid.NewGuid();
        var match = new TournamentMatch(Guid.NewGuid(), 2, 0, a, Guid.NewGuid());
        match.Resolve(TournamentMatchResult.Played, a, Quarter);
        match.Resolve(TournamentMatchResult.NoShow, null, Quarter);

        Assert.Equal((TournamentMatchResult.Played, a), (match.Result, match.WinnerId));
        Assert.Throws<ArgumentException>(() => new TournamentMatch(Guid.NewGuid(), 1, 0, a).Resolve(TournamentMatchResult.Played, Guid.NewGuid(), Quarter));
    }
}
