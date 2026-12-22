using DevMania.Application.Common;
using DevMania.Application.Features.Duels;
using DevMania.Application.Features.Players;
using DevMania.Application.Features.Social;
using DevMania.Application.Tests.Fakes;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Tests.Features;

// Amigos na Arena: duelo amistoso entre amigos, presença (online / em duelo / offline) e o perfil de um amigo.
public class FriendSocialTests
{
    private readonly DuelTestBed bed = new();
    private readonly RecordingGuildNotifier notifier = new();
    private readonly GameCalendar calendar;
    private readonly FriendlyDuelBoard board = new();
    private readonly FriendDuelService duels;
    private readonly OnlinePresence online = new();
    private readonly PresenceService presence;
    private readonly CancellationToken ct = CancellationToken.None;

    public FriendSocialTests()
    {
        calendar = new GameCalendar(bed.Time);
        var friendly = new FriendlyDuelService(bed.Players, bed.Registry, board, bed.Coordinator, calendar);
        duels = new FriendDuelService(bed.Social, bed.Players, friendly, notifier);
        presence = new PresenceService(online, bed.Registry, bed.Players, bed.UnitOfWork, calendar);
    }

    private void Befriend(Guid a, Guid b)
    {
        var friendship = Friendship.Invite(a, b, bed.Now.AddDays(-3));
        friendship.Accept(b, bed.Now.AddDays(-2));
        bed.Social.Friendships.Add(friendship);
    }

    // ---------- Duelo amistoso ----------

    [Fact]
    public async Task Challenge_RequiresAnAcceptedFriendship()
    {
        var a = bed.AddPlayer("Arthur");
        var b = bed.AddPlayer("Morgana");

        var ex = await Assert.ThrowsAsync<AppException>(() => duels.ChallengeAsync(a, b, GameMode.Fit, ct));
        Assert.Equal((AppErrorKind.Forbidden, "not_friends"), (ex.Kind, ex.Code));

        var pending = Friendship.Invite(a, b, bed.Now);
        bed.Social.Friendships.Add(pending);
        Assert.Equal("not_friends", (await Assert.ThrowsAsync<AppException>(() => duels.ChallengeAsync(a, b, GameMode.Fit, ct))).Code);
    }

    [Fact]
    public async Task Accept_CreatesAFriendlyMatch_AndWarnsTheChallenger()
    {
        var a = bed.AddPlayer("Arthur");
        var b = bed.AddPlayer("Morgana");
        Befriend(a, b);

        var challenge = await duels.ChallengeAsync(a, b, GameMode.Fit, ct);
        Assert.Equal(bed.Now + FriendlyDuelBoard.Lifetime, challenge.ExpiresAt);
        Assert.Contains(notifier.Sent, s => s.Target == b && !s.ToGuild && s.Event == FriendDuelService.ChallengedEvent);

        var started = await duels.AcceptAsync(b, challenge.Id, ct);

        Assert.Equal(MatchKind.Friendly, bed.Registry.Get(started.MatchId)!.Match.Kind);
        Assert.Contains(notifier.Sent, s => s.Target == a && s.Event == FriendDuelService.StartedEvent);
        // Só quem foi desafiado aceita, uma vez.
        Assert.Equal("challenge_not_found", (await Assert.ThrowsAsync<AppException>(() => duels.AcceptAsync(b, challenge.Id, ct))).Code);
    }

    [Fact]
    public async Task Challenge_ExpiresAfterTwoMinutes()
    {
        var a = bed.AddPlayer("Arthur");
        var b = bed.AddPlayer("Morgana");
        Befriend(a, b);
        var challenge = await duels.ChallengeAsync(a, b, GameMode.Fit, ct);

        bed.Time.Advance(TimeSpan.FromMinutes(2));

        Assert.Equal("challenge_not_found", (await Assert.ThrowsAsync<AppException>(() => duels.AcceptAsync(b, challenge.Id, ct))).Code);
        Assert.Null(board.Find(challenge.Id, bed.Now));
    }

    [Fact]
    public async Task Challenge_RefusesAModeLockedForOneOfThem_AndAPlayerInAMatch()
    {
        var a = bed.AddPlayer("Arthur", league: League.Safira);
        var b = bed.AddPlayer("Morgana"); // Pedra: Fix ainda bloqueado
        Befriend(a, b);

        Assert.Equal("mode_locked", (await Assert.ThrowsAsync<AppException>(() => duels.ChallengeAsync(a, b, GameMode.Fix, ct))).Code);

        var (x, y, _) = await bed.StartRankedAsync(); // Arthur e Morgana "de novo", já numa partida
        Befriend(x, a);
        Assert.Equal("in_match", (await Assert.ThrowsAsync<AppException>(() => duels.ChallengeAsync(a, x, GameMode.Fit, ct))).Code);
        Assert.NotEqual(x, y);
    }

    [Fact]
    public async Task Decline_WarnsTheOtherSide_AndTheChallengerCanCancel()
    {
        var a = bed.AddPlayer("Arthur");
        var b = bed.AddPlayer("Morgana");
        Befriend(a, b);

        var first = await duels.ChallengeAsync(a, b, GameMode.Fit, ct);
        await duels.DeclineAsync(b, first.Id, ct);
        Assert.Contains(notifier.Sent, s => s.Target == a && s.Event == FriendDuelService.DeclinedEvent);

        var second = await duels.ChallengeAsync(a, b, GameMode.Fit, ct);
        await duels.DeclineAsync(a, second.Id, ct);
        Assert.Contains(notifier.Sent, s => s.Target == b && s.Event == FriendDuelService.DeclinedEvent);
        Assert.Null(board.Find(second.Id, bed.Now));
    }

    // ---------- Presença ----------

    [Fact]
    public async Task Status_InDuelBeatsOnline_AndTheLastDisconnectSavesLastSeen()
    {
        var a = bed.AddPlayer("Arthur");
        Assert.Equal(FriendPresence.Offline, presence.StatusOf(a));

        presence.Connected(a);
        presence.Connected(a); // duas abas
        Assert.Equal(FriendPresence.Online, presence.StatusOf(a));

        await presence.DisconnectedAsync(a, ct);
        Assert.Equal(FriendPresence.Online, presence.StatusOf(a));
        Assert.Null(bed.Players.Profiles.Single(p => p.UserId == a).LastSeenAt);

        await presence.DisconnectedAsync(a, ct);
        Assert.Equal(FriendPresence.Offline, presence.StatusOf(a));
        Assert.Equal(bed.Now, bed.Players.Profiles.Single(p => p.UserId == a).LastSeenAt);

        var (x, _, _) = await bed.StartRankedAsync();
        Assert.Equal(FriendPresence.InDuel, presence.StatusOf(x));
    }

    [Fact]
    public async Task FriendList_CarriesStatusLeagueAndLastSeen()
    {
        var a = bed.AddPlayer("Arthur");
        var b = bed.AddPlayer("Morgana", league: League.Safira);
        var c = bed.AddPlayer("Lancelot");
        Befriend(a, b);
        Befriend(a, c);
        presence.Connected(b);
        presence.Connected(c);
        await presence.DisconnectedAsync(c, ct);

        var friends = new FriendService(bed.Social, bed.Players, new FakeIdentityService(), bed.UnitOfWork, calendar, presence);
        var list = (await friends.ListAsync(a, ct)).Friends;

        var morgana = list.Single(f => f.UserId == b);
        Assert.Equal((FriendPresence.Online, League.Safira, (DateTime?)null), (morgana.Presence, morgana.League, morgana.LastSeenAt));
        var lancelot = list.Single(f => f.UserId == c);
        Assert.Equal((FriendPresence.Offline, (DateTime?)bed.Now), (lancelot.Presence, lancelot.LastSeenAt));
    }

    // ---------- Perfil de amigo ----------

    [Fact]
    public async Task FriendProfile_OnlyForFriends_WithHeadToHead()
    {
        var a = bed.AddPlayer("Arthur");
        var b = bed.AddPlayer("Morgana");
        var queries = new FakeOverviewQueries { Results = (6, 2), Friendly = (3, 1), GuildTag = "OPV", GuildName = "Ordem do PR" };
        var service = new PlayerOverviewService(bed.Players, bed.Masters, bed.Social, bed.Shop, queries, new LedgerDescriber(queries),
            calendar, presence);

        var ex = await Assert.ThrowsAsync<AppException>(() => service.GetFriendProfileAsync(a, b, ct));
        Assert.Equal((AppErrorKind.Forbidden, "not_friends"), (ex.Kind, ex.Code));

        Befriend(a, b);
        presence.Connected(b);
        var profile = await service.GetFriendProfileAsync(a, b, ct);

        Assert.Equal(("Morgana", "OPV", "Ordem do PR"), (profile.Profile.DisplayName, profile.Profile.GuildTag, profile.GuildName));
        Assert.Equal(FriendPresence.Online, profile.Presence);
        Assert.Equal(0.75, profile.WinRate);
        // Contado do ponto de vista de quem vê: a consulta recebe (amigo, eu).
        Assert.Equal((1, 3), (profile.HeadToHead.MyWins, profile.HeadToHead.TheirWins));
        Assert.Equal(bed.Now.AddDays(-2), profile.FriendsSince);
    }
}
