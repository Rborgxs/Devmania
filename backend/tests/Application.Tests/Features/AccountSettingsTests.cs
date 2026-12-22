using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Auth;
using DevMania.Application.Features.Players;
using DevMania.Application.Features.Social;
using DevMania.Application.Tests.Fakes;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Guilds;
using Microsoft.Extensions.Logging.Abstractions;

namespace DevMania.Application.Tests.Features;

// Configurações: avisos do inbox, trocar senha, sair de todos os dispositivos e excluir a conta.
public class AccountSettingsTests
{
    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 22, 15, 0, 0, TimeSpan.Zero));
    private readonly FakeIdentityService identity = new();
    private readonly InMemoryPlayers players = new();
    private readonly InMemorySocial social = new();
    private readonly InMemoryGuilds guilds = new();
    private readonly FakeUnitOfWork unitOfWork = new();
    private readonly AuthService auth;
    private readonly AccountService account;
    private readonly GameCalendar calendar;
    private readonly CancellationToken ct = CancellationToken.None;

    public AccountSettingsTests()
    {
        calendar = new GameCalendar(time);
        var shop = new InMemoryShop();
        var masters = new InMemoryMasters();
        var playerService = new PlayerService(identity, players, masters, social, shop, unitOfWork, calendar);
        auth = new AuthService(identity, new InMemoryEmailCodes(), players, new InMemoryLedger(), masters, unitOfWork, new FakeJwtTokenService(),
            new CapturingEmailSender(), new FixedRandom(code: "482915"), calendar, playerService, social, shop, NullLogger<AuthService>.Instance);
        account = new AccountService(identity, players, social, guilds, new DevMania.Application.Features.Duels.MatchRegistry(), unitOfWork);
    }

    private Guid Player(string userName, string password = "excalibur1")
    {
        var user = identity.Seed($"{userName}@devmania.dev", userName, password);
        players.Add(PlayerProfile.Create(user.Id, userName, 1, time.GetUtcNow().UtcDateTime));
        return user.Id;
    }

    // ---------- Avisos ----------

    [Fact]
    public async Task Settings_DefaultToAllOn_AndPartialUpdatesKeepTheRest()
    {
        var a = Player("arthur");
        Assert.Equal(new PlayerSettingsDto(true, true, true, true), await account.GetSettingsAsync(a, ct));

        var updated = await account.UpdateSettingsAsync(a, new UpdatePlayerSettingsRequest { PetCare = false }, ct);
        Assert.Equal(new PlayerSettingsDto(true, true, true, false), updated);
        Assert.Equal(new PlayerSettingsDto(true, true, true, false), await account.GetSettingsAsync(a, ct));
    }

    [Fact]
    public async Task InviteNotice_Respects_TheSetting_ButTheFriendshipStaysPending()
    {
        var a = Player("arthur");
        var b = Player("morgana");
        await account.UpdateSettingsAsync(b, new UpdatePlayerSettingsRequest { Invites = false }, ct);
        var friends = new FriendService(social, players, identity, unitOfWork, calendar);

        await friends.InviteAsync(a, "morgana", ct);

        Assert.DoesNotContain(social.Messages, m => m.UserId == b && m.Kind == InboxKind.FriendInvite);
        // O convite continua valendo em Amigos.
        var pending = Assert.Single((await friends.ListAsync(b, ct)).Incoming);
        Assert.Equal(a, pending.UserId);
    }

    [Fact]
    public async Task Gate_FiltersOnlyTheKindsWithASetting()
    {
        var a = Player("arthur");
        await account.UpdateSettingsAsync(a, new UpdatePlayerSettingsRequest { MentorTips = false, Events = false, PetCare = false, Invites = false }, ct);
        var now = time.GetUtcNow().UtcDateTime;

        foreach (var kind in Enum.GetValues<InboxKind>())
        {
            await social.AddNoticeAsync(InboxMessage.Create(a, kind, "t", "b", now), ct);
        }

        Assert.Equal([InboxKind.Welcome, InboxKind.WeekResult, InboxKind.GuildReward],
            social.Messages.Where(m => m.UserId == a).Select(m => m.Kind).Order().ToArray());
    }

    // ---------- Senha e sessões ----------

    [Fact]
    public async Task ChangePassword_ChecksTheCurrentOne_AppliesThePolicy_AndRotatesTheStamp()
    {
        var a = Player("arthur");
        var before = await identity.GetSecurityStampAsync(a, ct);

        var wrong = await Assert.ThrowsAsync<AppException>(() =>
            auth.ChangePasswordAsync(a, new ChangePasswordRequest { CurrentPassword = "errada123", NewPassword = "camelot99" }, ct));
        Assert.Equal("wrong_password", wrong.Code);

        var weak = await Assert.ThrowsAsync<AppException>(() =>
            auth.ChangePasswordAsync(a, new ChangePasswordRequest { CurrentPassword = "excalibur1", NewPassword = "curta" }, ct));
        Assert.Equal("invalid_password", weak.Code);
        Assert.Equal(before, await identity.GetSecurityStampAsync(a, ct));

        var response = await auth.ChangePasswordAsync(a, new ChangePasswordRequest { CurrentPassword = "excalibur1", NewPassword = "camelot99" }, ct);
        Assert.False(string.IsNullOrEmpty(response.AccessToken));
        Assert.NotEqual(before, await identity.GetSecurityStampAsync(a, ct));
        Assert.Equal(CredentialCheckStatus.Success, (await identity.CheckCredentialsAsync("arthur", "camelot99", ct)).Status);
    }

    [Fact]
    public async Task LogoutAll_RotatesTheStamp()
    {
        var a = Player("arthur");
        var before = await identity.GetSecurityStampAsync(a, ct);
        await auth.LogoutAllAsync(a, ct);
        Assert.NotEqual(before, await identity.GetSecurityStampAsync(a, ct));
    }

    // ---------- Excluir conta ----------

    [Fact]
    public async Task Delete_RequiresTheRightUserName()
    {
        var a = Player("arthur");
        var ex = await Assert.ThrowsAsync<AppException>(() => account.DeleteAsync(a, new DeleteAccountRequest { UserName = "lancelot" }, ct));
        Assert.Equal("username_mismatch", ex.Code);
        Assert.Empty(identity.Anonymized);
    }

    [Fact]
    public async Task Delete_AnonymizesTheProfile_RemovesFriendships_AndEndsTheSessions()
    {
        var a = Player("arthur");
        var b = Player("morgana");
        var friendship = Friendship.Invite(a, b, time.GetUtcNow().UtcDateTime);
        friendship.Accept(b, time.GetUtcNow().UtcDateTime);
        social.Friendships.Add(friendship);
        var before = await identity.GetSecurityStampAsync(a, ct);

        await account.DeleteAsync(a, new DeleteAccountRequest { UserName = "@Arthur" }, ct);

        Assert.Equal("Jogador excluído", players.Profiles.Single(p => p.UserId == a).DisplayName);
        Assert.Empty(social.Friendships);
        Assert.Contains(a, identity.Anonymized);
        Assert.NotEqual(before, await identity.GetSecurityStampAsync(a, ct));
        Assert.Null(await identity.FindByUserNameAsync("arthur", ct));
    }

    [Fact]
    public async Task Delete_ALeaderWithMembers_MustTransferFirst()
    {
        var a = Player("arthur");
        var b = Player("morgana");
        var guild = Guild.Create("Távola", "TAV", null, a, time.GetUtcNow().UtcDateTime);
        guilds.Add(guild);
        guilds.Members.Add(new GuildMember(guild.Id, a, GuildRole.Leader, time.GetUtcNow().UtcDateTime));
        guilds.Members.Add(new GuildMember(guild.Id, b, GuildRole.Member, time.GetUtcNow().UtcDateTime));

        var ex = await Assert.ThrowsAsync<AppException>(() => account.DeleteAsync(a, new DeleteAccountRequest { UserName = "arthur" }, ct));
        Assert.Equal("leader_must_transfer", ex.Code);
    }
}
