using DevMania.Application.Features.Duels;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Guilds;
using DevMania.Application.Features.Social;
using DevMania.Application.Tests.Fakes;
using DevMania.Domain.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Guilds;
using Microsoft.Extensions.Logging.Abstractions;

namespace DevMania.Application.Tests.Features;

public class GuildTests
{
    private readonly DuelTestBed bed = new();
    private readonly InMemoryGuilds guilds = new();
    private readonly FakeIdentityService identity = new();
    private readonly RecordingGuildNotifier notifier = new();
    private readonly GuildEventService events;
    private readonly GuildService service;
    private readonly OnlinePresence online = new();
    private readonly CancellationToken ct = CancellationToken.None;

    public GuildTests()
    {
        var calendar = new GameCalendar(bed.Time);
        events = new GuildEventService(guilds, bed.Players, bed.Ledger, bed.Social, bed.UnitOfWork, calendar,
            NullLogger<GuildEventService>.Instance);
        var friendly = new FriendlyDuelService(bed.Players, bed.Registry, new FriendlyDuelBoard(), bed.Coordinator, calendar);
        var presence = new PresenceService(online, bed.Registry, bed.Players, bed.UnitOfWork, calendar);
        service = new GuildService(guilds, bed.Players, bed.Ledger, bed.Social, identity, bed.UnitOfWork, events, friendly, notifier, calendar,
            presence, bed.Shop);
    }

    private Guid Player(string userName, int gold = 0)
    {
        var user = identity.Seed($"{userName}@devmania.dev", userName, "senha123");
        var profile = PlayerProfile.Create(user.Id, userName, 1, bed.Now);
        if (gold > 0) profile.Post(Currency.Gold, gold, LedgerReason.DevGrant, null, null, bed.Now);
        bed.Players.Add(profile);
        return user.Id;
    }

    private async Task<(Guid Leader, Guid GuildId)> GuildAsync()
    {
        var leader = Player("arthur", 150);
        var mine = await service.CreateAsync(leader, new CreateGuildRequest { Name = "Os Devs", Tag = "dev" }, ct);
        return (leader, mine.Guild!.Id);
    }

    private async Task<Guid> JoinAsync(Guid inviter, string userName)
    {
        var member = Player(userName);
        await service.InviteAsync(inviter, new GuildInviteRequest { UserName = userName }, ct);
        await service.AnswerInviteAsync(member, guilds.Invites.Last(i => i.UserId == member).Id, true, ct);
        return member;
    }

    [Fact]
    public async Task Creating_Costs100Gold_ThroughTheLedger_AndMakesTheLeader()
    {
        var (leader, guildId) = await GuildAsync();

        Assert.Equal(50, bed.Players.Profiles.Single(p => p.UserId == leader).GoldBalance);
        Assert.Single(bed.Ledger.Entries, e => e.Reason == LedgerReason.GuildCreation && e.Amount == -GuildRules.CreationCost);
        Assert.Equal((guildId, GuildRole.Leader), (guilds.Members.Single().GuildId, guilds.Members.Single().Role));
        Assert.Equal("DEV", guilds.Guilds.Single().Tag);
    }

    [Fact]
    public async Task Creating_WithoutGold_Fails()
    {
        var poor = Player("pobre", 20);
        await Assert.ThrowsAsync<InsufficientFundsException>(() =>
            service.CreateAsync(poor, new CreateGuildRequest { Name = "Sem Ouro", Tag = "SO" }, ct));
        Assert.Empty(guilds.Guilds);
    }

    [Fact]
    public async Task Invite_GoesToTheInbox_AndAcceptingJoinsAsMember()
    {
        var (leader, guildId) = await GuildAsync();
        var morgana = Player("morgana");

        await service.InviteAsync(leader, new GuildInviteRequest { UserName = "morgana" }, ct);
        var message = bed.Social.Messages.Single(m => m.UserId == morgana && m.Kind == InboxKind.GuildInvite);
        var mine = await service.AnswerInviteAsync(morgana, message.RefId!.Value, true, ct);

        Assert.Equal((guildId, GuildRole.Member), (mine.Guild!.Id, mine.Guild.MyRole));
        Assert.NotNull(message.ReadAt);
        Assert.Contains(notifier.Sent, s => s.Target == guildId && s.Event == GuildService.ChangedEvent);
    }

    [Fact]
    public async Task Invite_OnlyByLeaderOrOfficer_OncePerPlayer()
    {
        var (leader, _) = await GuildAsync();
        var member = await JoinAsync(leader, "morgana");
        Player("merlin");

        await Assert.ThrowsAsync<DomainException>(() => service.InviteAsync(member, new GuildInviteRequest { UserName = "merlin" }, ct));

        await service.InviteAsync(leader, new GuildInviteRequest { UserName = "merlin" }, ct);
        Assert.Equal("invite_pending",
            (await Assert.ThrowsAsync<AppException>(() => service.InviteAsync(leader, new GuildInviteRequest { UserName = "merlin" }, ct))).Code);
        Assert.Equal("already_in_guild",
            (await Assert.ThrowsAsync<AppException>(() => service.InviteAsync(leader, new GuildInviteRequest { UserName = "morgana" }, ct))).Code);
    }

    [Fact]
    public async Task Join_FromTheSearch_EntersAsMember_WithoutAnInvite()
    {
        var (_, guildId) = await GuildAsync();
        var morgana = Player("morgana");

        var mine = await service.JoinAsync(morgana, guildId, ct);

        Assert.Equal((guildId, GuildRole.Member), (mine.Guild!.Id, mine.Guild.MyRole));
        Assert.Empty(guilds.Invites);
        Assert.Contains(notifier.Sent, s => s.Target == guildId && s.Event == GuildService.ChangedEvent);
        Assert.Equal("already_in_guild", (await Assert.ThrowsAsync<AppException>(() => service.JoinAsync(morgana, guildId, ct))).Code);
    }

    [Fact]
    public async Task Join_AFullOrMissingGuild_IsRefused()
    {
        var (_, guildId) = await GuildAsync();
        for (var i = 1; i < GuildRules.MaxMembers; i++)
        {
            guilds.Members.Add(new GuildMember(guildId, Guid.NewGuid(), GuildRole.Member, bed.Now));
        }

        var late = Player("atrasado");
        Assert.Equal("guild_full", (await Assert.ThrowsAsync<DomainException>(() => service.JoinAsync(late, guildId, ct))).Code);
        Assert.Equal("guild_not_found", (await Assert.ThrowsAsync<AppException>(() => service.JoinAsync(late, Guid.NewGuid(), ct))).Code);
    }

    [Fact]
    public async Task AFullGuild_TakesNoInvite_NorANewMember()
    {
        var (leader, guildId) = await GuildAsync();
        var late = Player("atrasado");
        await service.InviteAsync(leader, new GuildInviteRequest { UserName = "atrasado" }, ct);
        for (var i = 1; i < GuildRules.MaxMembers; i++)
        {
            guilds.Members.Add(new GuildMember(guildId, Guid.NewGuid(), GuildRole.Member, bed.Now));
        }

        Player("outro");
        Assert.Equal("guild_full",
            (await Assert.ThrowsAsync<DomainException>(() => service.InviteAsync(leader, new GuildInviteRequest { UserName = "outro" }, ct))).Code);
        Assert.Equal("guild_full",
            (await Assert.ThrowsAsync<DomainException>(() => service.AnswerInviteAsync(late, guilds.Invites.Single().Id, true, ct))).Code);
    }

    [Fact]
    public async Task Roles_LeaderPromotes_OfficerKicksMembersOnly_LeaderMustTransferToLeave()
    {
        var (leader, _) = await GuildAsync();
        var officer = await JoinAsync(leader, "morgana");
        var member = await JoinAsync(leader, "merlin");

        await service.SetRoleAsync(leader, officer, GuildRole.Officer, ct);
        await Assert.ThrowsAsync<DomainException>(() => service.KickAsync(officer, leader, ct));
        await Assert.ThrowsAsync<AppException>(() => service.LeaveAsync(leader, ct));

        await service.KickAsync(officer, member, ct);
        Assert.DoesNotContain(guilds.Members, m => m.UserId == member);

        await service.SetRoleAsync(leader, officer, GuildRole.Leader, ct);
        Assert.Equal(officer, guilds.Guilds.Single().OwnerId);
        Assert.Equal(GuildRole.Officer, guilds.Members.Single(m => m.UserId == leader).Role);
    }

    [Fact]
    public async Task WeekRewards_ArePaidOnce_ToWhoTookPart()
    {
        var (leader, guildId) = await GuildAsync();
        var member = await JoinAsync(leader, "morgana");
        var (startsAt, endsAt) = GameCalendar.WeekBoundsUtc(bed.Now.AddDays(-7));
        var lastWeek = new WorldEvent("Chefe", "lider", "Teste", 10, startsAt, endsAt);
        guilds.Events.Add(lastWeek);

        // Dois membros: chefe com 20 de vida e desafio de 10 atividades.
        for (var i = 0; i < 10; i++)
        {
            guilds.Activities.Add(new GuildActivity(guildId, i % 2 == 0 ? leader : member, $"quest:{i}", 5, startsAt.AddHours(i + 1)));
        }

        var first = await events.CloseEndedAsync(ct);
        var second = await events.CloseEndedAsync(ct);

        Assert.Equal((4, 0), (first, second));
        Assert.Equal(4, bed.Ledger.Entries.Count(e => e.Reason == LedgerReason.GuildReward));
        Assert.Equal(GuildRules.EventReward + GuildRules.ChallengeReward,
            bed.Ledger.Entries.Where(e => e.Reason == LedgerReason.GuildReward && e.UserId == member).Sum(e => e.Amount));
        var rewards = bed.Social.Messages.Where(m => m.Kind == InboxKind.GuildReward).ToList();
        Assert.All(rewards, m => Assert.Equal(Currency.Gold, m.Currency));
        Assert.Contains(rewards, m => m.Amount == GuildRules.EventReward);
        Assert.Contains(rewards, m => m.Amount == GuildRules.ChallengeReward);
        Assert.NotNull(lastWeek.ClosedAt);
    }

    [Fact]
    public async Task WeekRewards_NotPaid_WhenTheGoalsWereMissed()
    {
        var (leader, guildId) = await GuildAsync();
        var (startsAt, endsAt) = GameCalendar.WeekBoundsUtc(bed.Now.AddDays(-7));
        guilds.Events.Add(new WorldEvent("Chefe", "lider", "Teste", GuildRules.HpPerMember, startsAt, endsAt));
        guilds.Activities.Add(new GuildActivity(guildId, leader, "quest:1", 10, startsAt.AddHours(1)));

        Assert.Equal(0, await events.CloseEndedAsync(ct));
        Assert.DoesNotContain(bed.Ledger.Entries, e => e.Reason == LedgerReason.GuildReward);
    }

    [Fact]
    public async Task ActivityRecorder_CountsEachSourceOnce_OnlyForMembers()
    {
        var (leader, _) = await GuildAsync();
        var recorder = new GuildActivityRecorder(guilds);

        await recorder.RecordAsync(leader, GuildActivityRecorder.QuestKey(7), 20, bed.Now, ct);
        await recorder.RecordAsync(Guid.NewGuid(), GuildActivityRecorder.QuestKey(7), 20, bed.Now, ct);

        Assert.Single(guilds.Activities);
        await Assert.ThrowsAsync<UniqueConstraintViolationException>(() =>
            recorder.RecordAsync(leader, GuildActivityRecorder.QuestKey(7), 20, bed.Now, ct));
    }

    [Fact]
    public async Task FriendlyDuel_BetweenMembers_HasNoRating()
    {
        var (leader, _) = await GuildAsync();
        var member = await JoinAsync(leader, "morgana");
        foreach (var id in new[] { leader, member })
        {
            bed.Players.AddRatings(PlayerModeRating.CreateInitial(id));
            var league = PlayerLeague.CreateUnplaced(id);
            league.CompletePlacement(150);
            bed.Players.Add(league);
        }

        var challenge = await service.ChallengeAsync(leader, new GuildDuelRequest { OpponentId = member, Mode = GameMode.Fit }, ct);
        var started = await service.AcceptDuelAsync(member, challenge.Id, ct);

        Assert.Equal(MatchKind.Friendly, bed.Registry.Get(started.MatchId)!.Match.Kind);
        Assert.Contains(notifier.Sent, s => s.Target == leader && s.Event == GuildService.DuelStartedEvent);
        Assert.Equal("challenge_not_found",
            (await Assert.ThrowsAsync<AppException>(() => service.AcceptDuelAsync(member, challenge.Id, ct))).Code);
    }

    [Fact]
    public async Task Creating_KeepsTheChosenEmblem_AndTheDetailShowsIt()
    {
        var leader = Player("arthur", 150);
        var mine = await service.CreateAsync(leader,
            new CreateGuildRequest { Name = "Os Devs", Tag = "dev", EmblemIcon = "flame", EmblemColor = "vermelho" }, ct);
        Assert.Equal(("flame", "vermelho"), (mine.Guild!.EmblemIcon, mine.Guild.EmblemColor));
    }

    [Fact]
    public async Task Detail_BringsSkinLeaguePresenceAndFriendship()
    {
        var (leader, _) = await GuildAsync();
        var friend = await JoinAsync(leader, "morgana");
        var stranger = await JoinAsync(leader, "merlin");
        var league = PlayerLeague.CreateUnplaced(friend);
        league.ForceDivision(League.Safira, 2);
        bed.Players.Add(league);
        var vampire = Item.CreateStarter(41, "Vampiro", "Da noite.", ItemSlot.Skin, "vampiro-1");
        bed.Shop.Items.Add(vampire);
        bed.Shop.Add(EquippedItem.Equip(friend, vampire));
        var friendship = Friendship.Invite(leader, friend, bed.Now);
        friendship.Accept(friend, bed.Now);
        bed.Social.Add(friendship);
        online.Connected(friend);

        var members = (await service.GetMineAsync(leader, ct)).Guild!.Members;
        var f = members.Single(m => m.UserId == friend);
        var s = members.Single(m => m.UserId == stranger);

        Assert.Equal(("vampiro-1", League.Safira, 2, FriendPresence.Online, true), (f.Skin, f.League, f.Division, f.Presence, f.IsFriend));
        Assert.Equal((FriendPresence.Offline, false), (s.Presence, s.IsFriend));
    }

    [Fact]
    public async Task Event_RanksTheTopFiveByDamage()
    {
        var (leader, guildId) = await GuildAsync();
        var names = new[] { "a1", "a2", "a3", "a4", "a5" };
        var ids = new List<Guid> { leader };
        foreach (var name in names) ids.Add(await JoinAsync(leader, name));
        for (var i = 0; i < ids.Count; i++)
        {
            guilds.Activities.Add(new GuildActivity(guildId, ids[i], $"quest:{i}", (i + 1) * 10, bed.Now));
        }

        var top = (await service.GetMineAsync(leader, ct)).Guild!.Event!.Top;

        Assert.Equal(5, top.Count);
        Assert.Equal([60, 50, 40, 30, 20], top.Select(t => t.Damage));
        Assert.Equal("a5", top[0].DisplayName);
        Assert.DoesNotContain(top, t => t.UserId == leader);
    }

    [Fact]
    public async Task OpenInvites_ListOnlyTheUnanswered()
    {
        var (leader, _) = await GuildAsync();
        var target = Player("morgana");
        await service.InviteAsync(leader, new GuildInviteRequest { UserName = "morgana" }, ct);

        var invite = Assert.Single(await service.InvitesAsync(target, ct));
        Assert.Equal(("Os Devs", "DEV", "arthur", 1), (invite.Name, invite.Tag, invite.FromName, invite.Members));

        await service.AnswerInviteAsync(target, invite.Id, false, ct);
        Assert.Empty(await service.InvitesAsync(target, ct));
    }

    [Fact]
    public async Task Availability_TellsNameAndTagApart()
    {
        await GuildAsync();
        Assert.Equal(new GuildAvailabilityDto(true, false), await service.AvailabilityAsync(" Os Devs ", "ZZ", ct));
        Assert.Equal(new GuildAvailabilityDto(false, true), await service.AvailabilityAsync("Outra", "dev", ct));
        Assert.Equal(new GuildAvailabilityDto(false, false), await service.AvailabilityAsync("", null, ct));
    }

    [Fact]
    public async Task Search_ShowsEmblemAndAverageLeague()
    {
        var (leader, _) = await GuildAsync();
        var member = await JoinAsync(leader, "morgana");
        foreach (var (id, l) in new[] { (leader, League.Pedra), (member, League.Rubi) })
        {
            var league = PlayerLeague.CreateUnplaced(id);
            league.ForceDivision(l, 1);
            bed.Players.Add(league);
        }

        var found = Assert.Single(await service.SearchAsync(null, ct));
        Assert.Equal(("shield", "azul", League.Safira, 2), (found.EmblemIcon, found.EmblemColor, found.AverageLeague, found.Members));
    }

    [Fact]
    public async Task DecliningADuel_TellsWhoChallenged()
    {
        var (leader, _) = await GuildAsync();
        var member = await JoinAsync(leader, "morgana");
        foreach (var id in new[] { leader, member })
        {
            bed.Players.AddRatings(PlayerModeRating.CreateInitial(id));
            var league = PlayerLeague.CreateUnplaced(id);
            league.CompletePlacement(150);
            bed.Players.Add(league);
        }

        var challenge = await service.ChallengeAsync(leader, new GuildDuelRequest { OpponentId = member, Mode = GameMode.Fit }, ct);
        Assert.Equal("Guild", challenge.Kind);
        await service.DeclineDuelAsync(member, challenge.Id, ct);

        Assert.Contains(notifier.Sent, s => s.Target == leader && !s.ToGuild && s.Event == GuildService.DuelDeclinedEvent);
    }

    [Fact]
    public async Task ActivityRecorder_NotifiesTheGuild_OnlyAfterSomethingWasRecorded()
    {
        var (leader, guildId) = await GuildAsync();
        var recorder = new GuildActivityRecorder(guilds, notifier);

        await recorder.NotifyAsync();
        Assert.DoesNotContain(notifier.Sent, s => s.Event == GuildService.ProgressEvent);

        await recorder.RecordAsync(leader, GuildActivityRecorder.QuestKey(9), 20, bed.Now, ct);
        await recorder.NotifyAsync();
        await recorder.NotifyAsync();
        Assert.Single(notifier.Sent, s => s.Target == guildId && s.ToGuild && s.Event == GuildService.ProgressEvent);
    }
}
