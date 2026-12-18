using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Tests.Entities;

public class LeagueEntitiesTests
{
    private static readonly DateTime Now = new(2026, 12, 15, 15, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Member_ReadyForGroup_OnlyFromTheFifthMatch()
    {
        var member = LeagueGroupMember.Start(1, Guid.NewGuid(), League.Pedra, 3, Now);

        for (var i = 1; i <= 4; i++)
        {
            member.RecordMatch(100m);
            Assert.False(member.ReadyForGroup);
        }

        member.RecordMatch(0m);
        Assert.True(member.ReadyForGroup);
        Assert.Equal(5, member.MatchesPlayed);
        Assert.Equal(400m, member.Bits);
    }

    [Fact]
    public void Member_OnlyTheFirst20MatchesAddBits_ButAllCountForTheMinimum()
    {
        var member = LeagueGroupMember.Start(1, Guid.NewGuid(), League.Safira, 2, Now);

        for (var i = 0; i < 20; i++)
        {
            Assert.Equal(125m, member.RecordMatch(125m));
        }

        Assert.Equal(0m, member.RecordMatch(125m));
        Assert.Equal(2500m, member.Bits);
        Assert.Equal(20, member.MatchesCounted);
        Assert.Equal(21, member.MatchesPlayed);
    }

    [Fact]
    public void JoinGroup_TakesTheGroupDivision_AndFillsAVacancy()
    {
        var group = LeagueGroup.Create(7, League.Pedra, 2, Now);
        var member = LeagueGroupMember.Start(7, Guid.NewGuid(), League.Pedra, 3, Now);

        member.JoinGroup(group, Now);

        Assert.Equal(1, group.MemberCount);
        Assert.Equal(2, member.Division);
        Assert.Same(group, member.Group);
        Assert.Throws<InvalidOperationException>(() => member.JoinGroup(group, Now));
    }

    [Fact]
    public void Group_Holds30_ExceptCristal()
    {
        var group = LeagueGroup.Create(1, League.Rubi, 1, Now);
        for (var i = 0; i < LeagueRules.GroupSize; i++)
        {
            LeagueGroupMember.Start(1, Guid.NewGuid(), League.Rubi, 1, Now).JoinGroup(group, Now);
        }

        Assert.False(group.HasRoom);
        Assert.Throws<InvalidOperationException>(() =>
            LeagueGroupMember.Start(1, Guid.NewGuid(), League.Rubi, 1, Now).JoinGroup(group, Now));

        var cristal = LeagueGroup.Create(1, League.Cristal, 1, Now);
        for (var i = 0; i < 150; i++)
        {
            LeagueGroupMember.Start(1, Guid.NewGuid(), League.Cristal, 1, Now).JoinGroup(cristal, Now);
        }

        Assert.True(cristal.HasRoom);
        Assert.Equal(150, cristal.MemberCount);
    }

    [Fact]
    public void GroupOfAnotherWeek_IsRefused()
    {
        var group = LeagueGroup.Create(2, League.Pedra, 2, Now);
        var member = LeagueGroupMember.Start(1, Guid.NewGuid(), League.Pedra, 2, Now);

        Assert.Throws<InvalidOperationException>(() => member.JoinGroup(group, Now));
    }

    [Theory]
    [InlineData(WeeklyOutcome.Promoted, League.Madeira, 1, League.Pedra, 4)]
    [InlineData(WeeklyOutcome.Relegated, League.Pedra, 4, League.Madeira, 1)]
    [InlineData(WeeklyOutcome.Stays, League.Safira, 3, League.Safira, 3)]
    [InlineData(WeeklyOutcome.NotRanked, League.Safira, 3, League.Safira, 3)]
    [InlineData(WeeklyOutcome.Promoted, League.Diamante, 1, League.Cristal, 1)]
    [InlineData(WeeklyOutcome.Relegated, League.Cristal, 1, League.Diamante, 1)]
    public void PlayerLeague_AppliesTheWeeklyOutcome(WeeklyOutcome outcome, League from, int fromDivision, League to, int toDivision)
    {
        var league = PlacedAt(from, fromDivision);

        league.ApplyWeeklyOutcome(outcome);

        Assert.Equal(to, league.League);
        Assert.Equal(toDivision, league.Division);
    }

    [Fact]
    public void Week_ClosesOnce_AndCanEndEarly()
    {
        var week = LeagueWeek.Create(Now.AddDays(-2), Now.AddDays(5));
        Assert.True(week.Contains(Now));

        week.EndNow(Now);
        Assert.Equal(Now, week.EndsAt);
        Assert.False(week.Contains(Now));

        week.Close(Now);
        Assert.Equal(LeagueWeekStatus.Closed, week.Status);
        Assert.Throws<InvalidOperationException>(() => week.Close(Now));
    }

    /// <summary>Monta a liga pela colocação e ajusta a divisão com as próprias regras semanais.</summary>
    internal static PlayerLeague PlacedAt(League league, int division)
    {
        var player = PlayerLeague.CreateUnplaced(Guid.NewGuid());
        player.CompletePlacement(0); // Madeira 4

        while (player.League != league || player.Division != division)
        {
            player.ApplyWeeklyOutcome(WeeklyOutcome.Promoted);
        }

        return player;
    }
}
