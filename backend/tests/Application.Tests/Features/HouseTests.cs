using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Guilds;
using DevMania.Application.Features.Social;
using DevMania.Application.Features.World;
using DevMania.Application.Tests.Fakes;
using DevMania.Domain.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Tests.Features;

public sealed class HouseChatTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 22, 15, 0, 0, TimeSpan.Zero);
    private readonly FakeTimeProvider time = new(Start);
    private readonly InMemoryChat chat = new();
    private readonly InMemoryPlayers players = new();
    private readonly HouseChatStore store = new();
    private readonly ChatService service;
    private readonly Guid user = Guid.NewGuid();
    private readonly string room;
    private readonly CancellationToken ct = CancellationToken.None;

    public HouseChatTests()
    {
        var calendar = new GameCalendar(time);
        service = new ChatService(chat, new InMemoryGuilds(), players, new FakeUnitOfWork(), new ChatThrottle(calendar), calendar, store);
        players.Add(PlayerProfile.Create(user, "Arthur", 1, Start.UtcDateTime));
        room = $"casa:{user}";
    }

    [Fact]
    public async Task HouseLines_StayInMemory_OnePerSecond()
    {
        var line = await service.SendRoomAsync(user, room, "  bem-vindos  ", ct);
        Assert.Equal(("Arthur", "bem-vindos", room), (line.DisplayName, line.Text, line.Channel));

        var error = await Assert.ThrowsAsync<AppException>(() => service.SendRoomAsync(user, room, "de novo", ct));
        Assert.Equal((AppErrorKind.TooManyRequests, "chat_too_fast"), (error.Kind, error.Code));

        Assert.Empty(chat.Messages);
        Assert.Equal(["bem-vindos"], store.History(room).Select(l => l.Text));
    }

    [Fact]
    public async Task LongMessages_AreCut_EmptyOnesRefused_TavernIsNotAHouse()
    {
        var line = await service.SendRoomAsync(user, room, new string('a', 500), ct);
        Assert.Equal(ChatMessage.TextMax, line.Text.Length);

        time.Advance(TimeSpan.FromSeconds(2));
        await Assert.ThrowsAsync<DomainException>(() => service.SendRoomAsync(user, room, "   ", ct));
        await Assert.ThrowsAsync<AppException>(() => service.SendRoomAsync(user, "taberna:papo", "oi", ct));
    }

    [Fact]
    public void Store_KeepsTheLast50_AndClears()
    {
        for (var i = 0; i < 60; i++)
        {
            store.Add(new ChatLineDto(store.NextId(), room, user, "Arthur", $"m{i}", Start.UtcDateTime));
        }

        var history = store.History(room);
        Assert.Equal(HouseChatStore.HistorySize, history.Count);
        Assert.Equal("m10", history[0].Text);
        Assert.Empty(store.History("casa:outra"));

        store.Clear(room);
        Assert.Empty(store.History(room));
    }
}

public sealed class HousePresenceTests
{
    private static readonly AvatarAppearanceDto Look = new("cavaleiro-1", null, false);
    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 22, 12, 12, 0, TimeSpan.Zero));

    [Fact]
    public void JoinedAt_IsTheFirstEntry_AndSurvivesAnotherTab()
    {
        var presence = new WorldPresence(new GameCalendar(time));
        var host = Guid.NewGuid();
        var room = $"casa:{host}";

        var (_, first, _, _) = presence.Join(room, host, "c1", "Arthur", Look, 3, 4);
        time.Advance(TimeSpan.FromMinutes(5));
        var (_, again, joined, _) = presence.Join(room, host, "c2", "Arthur", Look, 3, 4);

        Assert.False(joined);
        Assert.Equal(new DateTime(2026, 12, 22, 12, 12, 0, DateTimeKind.Utc), first.JoinedAt);
        Assert.Equal(first.JoinedAt, again.JoinedAt);

        var (_, elsewhere, _, _) = presence.Join("taberna:papo", host, "c2", "Arthur", Look, 3, 4);
        Assert.Equal(time.GetUtcNow().UtcDateTime, elsewhere.JoinedAt);
    }
}

public sealed class FriendSkinTests
{
    [Fact]
    public async Task Friends_ComeWithTheirEquippedSkin()
    {
        var start = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        var time = new FakeTimeProvider(start);
        var calendar = new GameCalendar(time);
        var shop = new InMemoryShop();
        var social = new InMemorySocial(shop);
        var players = new InMemoryPlayers();
        var (arthur, morgana) = (Guid.NewGuid(), Guid.NewGuid());
        players.Add(PlayerProfile.Create(arthur, "Arthur", null, start.UtcDateTime));
        players.Add(PlayerProfile.Create(morgana, "Morgana", null, start.UtcDateTime));

        var vampire = Item.CreateStarter(41, "Vampiro", "Da noite.", ItemSlot.Skin, "vampiro-1");
        shop.Items.Add(vampire);
        shop.Add(EquippedItem.Equip(morgana, vampire));
        var friendship = Friendship.Invite(arthur, morgana, start.UtcDateTime);
        friendship.Accept(morgana, start.UtcDateTime);
        social.Add(friendship);

        var service = new FriendService(social, players, new FakeIdentityService(), new FakeUnitOfWork(), calendar, null, shop);
        var friend = Assert.Single((await service.ListAsync(arthur, CancellationToken.None)).Friends);

        Assert.Equal("vampiro-1", friend.Skin);
    }
}
