using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Players;
using DevMania.Application.Tests.Fakes;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Tests.Features;

// Buscar amigo pelo @nome: o perfil público aparece antes do convite, com a relação entre os dois.
public class PlayerLookupTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 15, 0, 0, TimeSpan.Zero);
    private readonly FakeTimeProvider time = new(Now);
    private readonly FakeIdentityService identity = new();
    private readonly InMemoryPlayers players = new();
    private readonly InMemoryShop shop = new();
    private readonly InMemorySocial social;
    private readonly FakeOverviewQueries queries = new();
    private readonly PlayerLookupService lookup;
    private readonly Guid me;
    private readonly Guid other;
    private readonly CancellationToken ct = CancellationToken.None;

    public PlayerLookupTests()
    {
        social = new InMemorySocial(shop);
        var calendar = new GameCalendar(time);
        var overview = new PlayerOverviewService(players, new InMemoryMasters(), social, shop, queries, new LedgerDescriber(queries), calendar);
        lookup = new PlayerLookupService(identity, social, queries, overview);
        me = AddPlayer("eu@x.dev", "eu");
        other = AddPlayer("noite@x.dev", "noitedev", League.Pedra);
    }

    private Guid AddPlayer(string email, string userName, League league = League.Rubi)
    {
        var id = identity.Seed(email, userName, "senha1234").Id;
        players.Add(PlayerProfile.Create(id, userName, null, Now.UtcDateTime));
        var placement = PlayerLeague.CreateUnplaced(id);
        placement.ForceDivision(league, 2);
        players.Add(placement);
        players.AddRatings(PlayerModeRating.CreateInitial(id));
        return id;
    }

    [Fact]
    public async Task FindsThePlayerByUserName_WithThePublicProfile_AndNoRelationYet()
    {
        var result = await lookup.LookupAsync(me, "@noitedev", ct);

        Assert.Equal(other, result.Profile.UserId);
        Assert.Equal("noitedev", result.UserName);
        Assert.Equal(PlayerRelation.None, result.Relation);
        Assert.Null(result.FriendshipId);
        // Pedra: o rating fica oculto para quem não é o próprio jogador.
        Assert.Null(result.Profile.Ratings.Fit);
        // A busca não manda convite nenhum.
        Assert.Empty(social.Friendships);
    }

    [Fact]
    public async Task ShowsTheRelation_Outgoing_Incoming_Friend_AndSelf()
    {
        var invite = Friendship.Invite(me, other, Now.UtcDateTime);
        social.Add(invite);
        Assert.Equal(PlayerRelation.Outgoing, (await lookup.LookupAsync(me, "noitedev", ct)).Relation);

        var incoming = await lookup.LookupAsync(other, "eu", ct);
        Assert.Equal(PlayerRelation.Incoming, incoming.Relation);
        Assert.Equal(invite.Id, incoming.FriendshipId);

        invite.Accept(other, Now.UtcDateTime);
        Assert.Equal(PlayerRelation.Friend, (await lookup.LookupAsync(me, "noitedev", ct)).Relation);
        Assert.Equal(PlayerRelation.Self, (await lookup.LookupAsync(me, "eu", ct)).Relation);
    }

    [Fact]
    public async Task UnknownOrEmptyName_IsRefused()
    {
        var missing = await Assert.ThrowsAsync<AppException>(() => lookup.LookupAsync(me, "ninguem", ct));
        Assert.Equal("player_not_found", missing.Code);
        var empty = await Assert.ThrowsAsync<AppException>(() => lookup.LookupAsync(me, "  ", ct));
        Assert.Equal("invalid_username", empty.Code);
    }
}
