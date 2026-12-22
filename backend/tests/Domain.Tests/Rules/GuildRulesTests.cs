using DevMania.Domain.Common;
using DevMania.Domain.Enums;
using DevMania.Domain.Guilds;

namespace DevMania.Domain.Tests.Rules;

public class GuildRulesTests
{
    [Theory]
    [InlineData(QuestKind.Daily, Difficulty.Easy, null, 10)]
    [InlineData(QuestKind.Daily, Difficulty.Medium, null, 20)]
    [InlineData(QuestKind.Daily, Difficulty.Hard, null, 40)]
    [InlineData(QuestKind.Weekly, null, 3, 30)]
    [InlineData(QuestKind.Weekly, null, null, 10)]
    public void BossDamage_ComesFromTheQuest(QuestKind kind, Difficulty? difficulty, int? level, int expected) =>
        Assert.Equal(expected, GuildRules.QuestDamage(kind, difficulty, level));

    [Theory]
    [InlineData(0, 300, 5)]
    [InlineData(1, 300, 5)]
    [InlineData(8, 2400, 40)]
    public void BossHpAndClanGoal_GrowWithTheMembers(int members, int hp, int goal)
    {
        Assert.Equal(hp, GuildRules.BossHp(GuildRules.HpPerMember, members));
        Assert.Equal(goal, GuildRules.ChallengeGoal(members));
    }

    [Fact]
    public void Bosses_RotateEveryWeek_AndRepeatAfterTheList()
    {
        var sunday = new DateOnly(2026, 12, 20);
        var weeks = Enumerable.Range(0, GuildRules.Bosses.Count + 1).Select(w => GuildRules.BossFor(sunday.AddDays(7 * w))).ToList();

        Assert.Equal(GuildRules.Bosses.Count, weeks.Take(GuildRules.Bosses.Count).Distinct().Count());
        Assert.Equal(weeks[0], weeks[^1]);
    }

    [Fact]
    public void OnlyLeaderAndOfficers_Invite()
    {
        GuildRules.EnsureCanInvite(GuildRole.Leader);
        GuildRules.EnsureCanInvite(GuildRole.Officer);
        Assert.Throws<DomainException>(() => GuildRules.EnsureCanInvite(GuildRole.Member));
    }

    [Theory]
    [InlineData(GuildRole.Leader, GuildRole.Officer, true)]
    [InlineData(GuildRole.Leader, GuildRole.Member, true)]
    [InlineData(GuildRole.Leader, GuildRole.Leader, false)]
    [InlineData(GuildRole.Officer, GuildRole.Member, true)]
    [InlineData(GuildRole.Officer, GuildRole.Officer, false)]
    [InlineData(GuildRole.Member, GuildRole.Member, false)]
    public void Kick_DependsOnTheRoles(GuildRole actor, GuildRole target, bool allowed)
    {
        var error = Record.Exception(() => GuildRules.EnsureCanKick(actor, target));
        Assert.Equal(allowed, error is null);
    }

    [Fact]
    public void OnlyTheLeader_ManagesRoles()
    {
        GuildRules.EnsureLeader(GuildRole.Leader);
        Assert.Throws<DomainException>(() => GuildRules.EnsureLeader(GuildRole.Officer));
    }

    [Fact]
    public void AGuildHoldsUpTo20Members()
    {
        GuildRules.EnsureRoom(GuildRules.MaxMembers - 1);
        Assert.Equal("guild_full", Assert.Throws<DomainException>(() => GuildRules.EnsureRoom(GuildRules.MaxMembers)).Code);
    }

    [Theory]
    [InlineData("ab", "DM", "invalid_guild_name")]
    [InlineData("Os Devs", "D", "invalid_guild_tag")]
    [InlineData("Os Devs", "DEV!", "invalid_guild_tag")]
    public void Guild_ValidatesNameAndTag(string name, string tag, string code) =>
        Assert.Equal(code, Assert.Throws<DomainException>(() => Guild.Create(name, tag, null, Guid.NewGuid(), DateTime.UtcNow)).Code);

    [Theory]
    [InlineData("caveira", "azul")]
    [InlineData("shield", "rosa")]
    public void Guild_TakesOnlyAnEmblemFromTheList(string icon, string color) =>
        Assert.Equal("invalid_guild_emblem",
            Assert.Throws<DomainException>(() => Guild.Create("Os Devs", "DEV", null, Guid.NewGuid(), DateTime.UtcNow, icon, color)).Code);

    [Fact]
    public void Guild_DefaultsTheEmblem_AndKeepsTheChosenOne()
    {
        var plain = Guild.Create("Os Devs", "DEV", null, Guid.NewGuid(), DateTime.UtcNow);
        var chosen = Guild.Create("Os Devs", "DEV", null, Guid.NewGuid(), DateTime.UtcNow, "flame", "vermelho");
        Assert.Equal(("shield", "azul"), (plain.EmblemIcon, plain.EmblemColor));
        Assert.Equal(("flame", "vermelho"), (chosen.EmblemIcon, chosen.EmblemColor));
    }

    [Fact]
    public void AverageLeague_RoundsTheMean_IgnoringWhoHasNone()
    {
        Assert.Equal(League.Safira, GuildRules.AverageLeague([League.Pedra, League.Rubi, null]));
        Assert.Equal(League.Safira, GuildRules.AverageLeague([League.Pedra, League.Safira]));
        Assert.Null(GuildRules.AverageLeague([null]));
    }

    [Fact]
    public void Guild_NormalizesTheTag() =>
        Assert.Equal("DEV", Guild.Create("Os Devs", " dev ", null, Guid.NewGuid(), DateTime.UtcNow).Tag);

    [Fact]
    public void Invite_IsAnsweredOnce()
    {
        var invite = new GuildInvite(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        invite.Answer(true, DateTime.UtcNow);
        Assert.Equal("invite_answered", Assert.Throws<DomainException>(() => invite.Answer(false, DateTime.UtcNow)).Code);
    }
}
