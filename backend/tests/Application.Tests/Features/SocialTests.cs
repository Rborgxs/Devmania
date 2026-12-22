using DevMania.Application.Common;
using DevMania.Application.Features.Social;
using DevMania.Application.Tests.Fakes;
using DevMania.Domain.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Tests.Features;

public sealed class StreakServiceTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 17, 15, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider time = new(Start);
    private readonly InMemoryPlayers players = new();
    private readonly InMemoryLedger ledger = new();
    private readonly InMemorySocial social = new();
    private readonly StreakService streaks;
    private readonly Guid userId = Guid.NewGuid();

    public StreakServiceTests()
    {
        streaks = new StreakService(social, players, ledger, new GameCalendar(time));
        var profile = PlayerProfile.Create(userId, "Arthur", null, Start.UtcDateTime);
        profile.GrantSignupBonus(Start.UtcDateTime);
        players.Add(profile);
    }

    [Fact]
    public async Task SevenDaysInARow_Pays20Gold_ThroughTheLedger()
    {
        for (var day = 0; day < 7; day++)
        {
            await streaks.RecordActivityAsync(userId, CancellationToken.None);
            await streaks.RecordActivityAsync(userId, CancellationToken.None);
            time.Advance(TimeSpan.FromDays(1));
        }

        var streak = social.Streaks.Single();
        Assert.Equal((7, 7), (streak.Current, streak.Best));
        var entry = Assert.Single(ledger.Entries, e => e.Reason == LedgerReason.StreakReward);
        Assert.Equal((20, "Streak", "7"), (entry.Amount, entry.RefType, entry.RefId));
        Assert.Equal(70, players.Profiles.Single().GoldBalance);
    }

    [Fact]
    public async Task TheDayFollowsSaoPaulo_NotUtc()
    {
        // 23h em São Paulo (2h UTC do dia seguinte) e 1h depois: dias diferentes.
        time.Now = new DateTimeOffset(2026, 12, 18, 2, 0, 0, TimeSpan.Zero);
        await streaks.RecordActivityAsync(userId, CancellationToken.None);
        time.Advance(TimeSpan.FromHours(1));
        await streaks.RecordActivityAsync(userId, CancellationToken.None);

        Assert.Equal(2, social.Streaks.Single().Current);
    }
}

public sealed class InboxAndFriendsTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 17, 15, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider time = new(Start);
    private readonly FakeIdentityService identity = new();
    private readonly InMemoryPlayers players = new();
    private readonly InMemoryShop shop = new();
    private readonly InMemorySocial social;
    private readonly FakeUnitOfWork unitOfWork = new();
    private readonly FriendService friends;
    private readonly InboxService inbox;
    private readonly PetCareReminderService reminders;
    private readonly Guid arthur;
    private readonly Guid lancelot;

    public InboxAndFriendsTests()
    {
        social = new InMemorySocial(shop);
        var calendar = new GameCalendar(time);
        friends = new FriendService(social, players, identity, unitOfWork, calendar);
        inbox = new InboxService(social, shop, unitOfWork, calendar);
        reminders = new PetCareReminderService(social, shop, unitOfWork, calendar);

        arthur = Seed("arthur", "Arthur");
        lancelot = Seed("lancelot", "Lancelot");
        shop.Items.Add(Item.Create(19, "Sapo Compilador", "Coaxa.", ItemType.Pet, ItemSlot.Pet, ItemRarity.Common, 30, 0, "sapo"));
    }

    private Guid Seed(string userName, string displayName)
    {
        var id = identity.Seed($"{userName}@exemplo.com", userName, "senha12345").Id;
        players.Add(PlayerProfile.Create(id, displayName, null, Start.UtcDateTime));
        return id;
    }

    [Fact]
    public async Task Invite_SendsAMessage_AcceptMakesFriendsOnBothSides()
    {
        var sent = await friends.InviteAsync(arthur, " Lancelot ", CancellationToken.None);
        var pending = Assert.Single(sent.Outgoing);
        Assert.Equal((lancelot, "Lancelot"), (pending.UserId, pending.DisplayName));

        var received = await inbox.ListAsync(lancelot, CancellationToken.None);
        var message = Assert.Single(received.Messages);
        Assert.Equal((InboxKind.FriendInvite, pending.FriendshipId, 1), (message.Kind, message.RefId, received.Unread));
        Assert.Contains("Arthur", message.Title);

        var incoming = Assert.Single((await friends.ListAsync(lancelot, CancellationToken.None)).Incoming);
        Assert.True(incoming.Incoming);

        var accepted = await friends.AcceptAsync(lancelot, incoming.FriendshipId, CancellationToken.None);
        Assert.Equal(arthur, Assert.Single(accepted.Friends).UserId);
        Assert.Equal(lancelot, Assert.Single((await friends.ListAsync(arthur, CancellationToken.None)).Friends).UserId);
        Assert.Equal(0, (await inbox.ListAsync(lancelot, CancellationToken.None)).Unread);
    }

    [Fact]
    public async Task Invite_Twice_OrBack_IsPending_AndFriendsAreAlreadyFriends()
    {
        await friends.InviteAsync(arthur, "lancelot", CancellationToken.None);

        Assert.Equal("invite_pending", (await Assert.ThrowsAsync<AppException>(() => friends.InviteAsync(arthur, "lancelot", CancellationToken.None))).Code);
        Assert.Equal("invite_pending", (await Assert.ThrowsAsync<AppException>(() => friends.InviteAsync(lancelot, "arthur", CancellationToken.None))).Code);

        await friends.AcceptAsync(lancelot, social.Friendships.Single().Id, CancellationToken.None);
        Assert.Equal("already_friends", (await Assert.ThrowsAsync<AppException>(() => friends.InviteAsync(lancelot, "arthur", CancellationToken.None))).Code);
    }

    [Fact]
    public async Task Invite_Self_Unknown_OrBlank_IsRejected()
    {
        Assert.Equal("friend_self", (await Assert.ThrowsAsync<DomainException>(() => friends.InviteAsync(arthur, "arthur", CancellationToken.None))).Code);
        Assert.Equal("player_not_found", (await Assert.ThrowsAsync<AppException>(() => friends.InviteAsync(arthur, "mordred", CancellationToken.None))).Code);
        Assert.Equal("invalid_username", (await Assert.ThrowsAsync<AppException>(() => friends.InviteAsync(arthur, " ", CancellationToken.None))).Code);
        Assert.Empty(social.Friendships);
    }

    [Fact]
    public async Task Decline_RemovesTheInvite_AndReadsTheMessage_StrangersCannotTouchIt()
    {
        await friends.InviteAsync(arthur, "lancelot", CancellationToken.None);
        var id = social.Friendships.Single().Id;
        var mordred = Seed("mordred", "Mordred");

        Assert.Equal("friendship_not_found", (await Assert.ThrowsAsync<AppException>(() => friends.RemoveAsync(mordred, id, CancellationToken.None))).Code);

        var after = await friends.RemoveAsync(lancelot, id, CancellationToken.None);
        Assert.Empty(after.Incoming);
        Assert.Empty(social.Friendships);
        Assert.Equal(0, (await inbox.ListAsync(lancelot, CancellationToken.None)).Unread);
    }

    [Fact]
    public async Task Inbox_MarkRead_OneAndAll_OnlyOwnMessages()
    {
        var now = Start.UtcDateTime;
        social.Add(InboxMessage.Create(arthur, InboxKind.Welcome, "Oi", "Bem-vindo.", now));
        social.Add(InboxMessage.Create(arthur, InboxKind.WeekResult, "Semana", "Subiu.", now.AddMinutes(1)));
        social.Add(InboxMessage.Create(lancelot, InboxKind.Welcome, "Oi", "Bem-vindo.", now));

        var list = await inbox.ListAsync(arthur, CancellationToken.None);
        Assert.Equal((2, 2, InboxKind.WeekResult), (list.Messages.Count, list.Unread, list.Messages[0].Kind));

        var other = social.Messages.Single(m => m.UserId == lancelot).Id;
        Assert.Equal("message_not_found", (await Assert.ThrowsAsync<AppException>(() => inbox.MarkReadAsync(arthur, other, CancellationToken.None))).Code);

        Assert.Equal(1, (await inbox.MarkReadAsync(arthur, list.Messages[0].Id, CancellationToken.None)).Unread);
        Assert.Equal(0, (await inbox.MarkAllReadAsync(arthur, CancellationToken.None)).Unread);
        Assert.Equal(1, (await inbox.ListAsync(lancelot, CancellationToken.None)).Unread);
    }

    [Fact]
    public async Task HouseInvite_OnlyForFriends_AndOnlyFriendsCanVisit()
    {
        var houses = new HouseService(social, players, unitOfWork, new GameCalendar(time));
        Assert.Equal("not_friends", (await Assert.ThrowsAsync<AppException>(() => houses.InviteAsync(arthur, lancelot, CancellationToken.None))).Code);
        Assert.False(await houses.CanVisitAsync(lancelot, arthur, CancellationToken.None));

        await friends.InviteAsync(arthur, "lancelot", CancellationToken.None);
        Assert.False(await houses.CanVisitAsync(lancelot, arthur, CancellationToken.None));
        await friends.AcceptAsync(lancelot, social.Friendships.Single().Id, CancellationToken.None);

        await houses.InviteAsync(arthur, lancelot, CancellationToken.None);
        var message = social.Messages.Single(m => m.Kind == InboxKind.HouseInvite);
        Assert.Equal((lancelot, (Guid?)arthur), (message.UserId, message.RefId));
        Assert.Contains("Arthur", message.Title);
        Assert.True(await houses.CanVisitAsync(lancelot, arthur, CancellationToken.None));
        Assert.True(await houses.CanVisitAsync(arthur, arthur, CancellationToken.None));
    }

    [Fact]
    public async Task PetReminder_OnlyForSadPets_OncePerDay()
    {
        shop.Add(PetState.Adopt(arthur, 19, Start.UtcDateTime));
        Assert.Equal(0, await reminders.SendAsync(CancellationToken.None));

        time.Advance(TimeSpan.FromHours(36));
        Assert.Equal(1, await reminders.SendAsync(CancellationToken.None));
        Assert.Equal(0, await reminders.SendAsync(CancellationToken.None));

        var message = Assert.Single(social.Messages);
        Assert.Equal((arthur, InboxKind.PetCare), (message.UserId, message.Kind));
        Assert.Contains("Sapo Compilador", message.Title);
        Assert.Equal(19, message.ItemId);
        var listed = Assert.Single((await inbox.ListAsync(arthur, CancellationToken.None)).Messages);
        Assert.Equal("sapo", listed.PetAsset);

        time.Advance(TimeSpan.FromDays(1));
        Assert.Equal(1, await reminders.SendAsync(CancellationToken.None));
    }
}
