using DevMania.Application.Common;
using DevMania.Application.Features.Pets;
using DevMania.Application.Features.Shop;
using DevMania.Application.Features.World;
using DevMania.Application.Tests.Fakes;
using DevMania.Domain.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Tests.Features;

public sealed class PetServiceTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 17, 15, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider time = new(Start);
    private readonly InMemoryPlayers players = new();
    private readonly InMemoryShop shop = new();
    private readonly InMemoryLedger ledger = new();
    private readonly FakeUnitOfWork unitOfWork = new();
    private readonly ShopService store;
    private readonly PetService pets;
    private readonly Guid userId = Guid.NewGuid();

    public PetServiceTests()
    {
        var calendar = new GameCalendar(time);
        store = new ShopService(shop, players, ledger, unitOfWork, calendar);
        pets = new PetService(shop, players, ledger, unitOfWork, calendar);

        var profile = PlayerProfile.Create(userId, "Arthur", null, Start.UtcDateTime);
        profile.GrantSignupBonus(Start.UtcDateTime); // 50 de ouro
        players.Add(profile);

        shop.Items.AddRange([
            Item.Create(19, "Sapo Compilador", "Coaxa.", ItemType.Pet, ItemSlot.Pet, ItemRarity.Common, 30, 0),
            Item.Create(1, "Espada", "Básica.", ItemType.Skin, ItemSlot.Weapon, ItemRarity.Common, 5, 50)
        ]);
    }

    private PlayerProfile Profile => players.Profiles.Single();

    [Fact]
    public async Task BuyingAPet_CreatesItsState_ButASkinDoesNot()
    {
        await store.PurchaseAsync(userId, 19, CancellationToken.None);
        await store.PurchaseAsync(userId, 1, CancellationToken.None);

        var pet = Assert.Single(shop.Pets);
        Assert.Equal((19, 100, 100), (pet.ItemId, pet.Hunger, pet.Happiness));
    }

    [Fact]
    public async Task BuyingAPet_WithANickname_SavesIt()
    {
        await store.PurchaseAsync(userId, 19, "  Bolinha ", CancellationToken.None);

        var pet = Assert.Single(await pets.ListAsync(userId, CancellationToken.None));
        Assert.Equal(("Bolinha", "Sapo Compilador"), (pet.Nickname, pet.Name));
    }

    [Fact]
    public async Task BuyingAPet_WithAnInvalidNickname_ChargesNothing()
    {
        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            store.PurchaseAsync(userId, 19, new string('a', 21), CancellationToken.None));

        Assert.Equal("invalid_pet_name", ex.Code);
        Assert.Equal(50, Profile.GoldBalance);
        Assert.Empty(shop.Pets);
    }

    [Fact]
    public async Task Rename_ChangesTheNickname_OnlyForOwnedPets()
    {
        await store.PurchaseAsync(userId, 19, CancellationToken.None);

        var renamed = await pets.RenameAsync(userId, 19, "Sapinho", CancellationToken.None);
        Assert.Equal("Sapinho", renamed.Nickname);

        var invalid = await Assert.ThrowsAsync<DomainException>(() => pets.RenameAsync(userId, 19, "   ", CancellationToken.None));
        Assert.Equal("invalid_pet_name", invalid.Code);

        var notOwned = await Assert.ThrowsAsync<AppException>(() => pets.RenameAsync(userId, 1, "Espadinha", CancellationToken.None));
        Assert.Equal("pet_not_owned", notOwned.Code);
    }

    [Fact]
    public async Task List_ShowsTheDecay_AndAdoptsOldPets()
    {
        // Pet comprado antes do cuidado existir: sem estado.
        shop.Inventory.Add(new InventoryItemFactory().Create(userId, 19, Start.UtcDateTime));

        var first = Assert.Single(await pets.ListAsync(userId, CancellationToken.None));
        Assert.Equal(100, first.Hunger);
        Assert.Single(shop.Pets);

        time.Advance(TimeSpan.FromHours(36));
        var later = Assert.Single(await pets.ListAsync(userId, CancellationToken.None));
        Assert.Equal((28, 28, true), (later.Hunger, later.Happiness, later.Sad));
    }

    [Fact]
    public async Task Feed_CostsFiveGold_ThroughTheLedger()
    {
        await store.PurchaseAsync(userId, 19, CancellationToken.None); // 50 - 30 = 20
        time.Advance(TimeSpan.FromHours(30));

        var result = await pets.CareAsync(userId, 19, PetCareAction.Feed, CancellationToken.None);

        Assert.Equal(80, result.Pet.Hunger);
        Assert.Equal(15, result.Wallet.Gold);
        Assert.Equal(LedgerReason.PetFood, ledger.Entries.Last().Reason);
        Assert.Equal(-5, ledger.Entries.Last().Amount);
    }

    [Fact]
    public async Task Feed_WithoutGold_ChangesNothing()
    {
        await store.PurchaseAsync(userId, 19, CancellationToken.None); // 20 de ouro
        for (var i = 0; i < 4; i++) await pets.CareAsync(userId, 19, PetCareAction.Feed, CancellationToken.None); // 0

        await Assert.ThrowsAnyAsync<DomainException>(() => pets.CareAsync(userId, 19, PetCareAction.Feed, CancellationToken.None));
        Assert.Equal(0, Profile.GoldBalance);
    }

    [Fact]
    public async Task Play_IsFree_OncePerHour()
    {
        await store.PurchaseAsync(userId, 19, CancellationToken.None);
        time.Advance(TimeSpan.FromHours(10));

        var played = await pets.CareAsync(userId, 19, PetCareAction.Play, CancellationToken.None);
        Assert.Equal((100, 20), (played.Pet.Happiness, played.Wallet.Gold));
        Assert.NotNull(played.Pet.CanPlayAt);

        var ex = await Assert.ThrowsAsync<DomainException>(() => pets.CareAsync(userId, 19, PetCareAction.Play, CancellationToken.None));
        Assert.Equal("pet_tired", ex.Code);
    }

    [Fact]
    public async Task CaringForAPetYouDoNotOwn_IsNotFound()
    {
        var ex = await Assert.ThrowsAsync<AppException>(() => pets.CareAsync(userId, 19, PetCareAction.Feed, CancellationToken.None));
        Assert.Equal("pet_not_owned", ex.Code);
    }

    private sealed class InventoryItemFactory
    {
        public InventoryItem Create(Guid user, int itemId, DateTime at) =>
            (InventoryItem)Activator.CreateInstance(typeof(InventoryItem), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance,
                null, [user, itemId, at], null)!;
    }
}

public sealed class WorldPresenceTests
{
    private const string Tavern = WorldPresence.Tavern;
    private static readonly AvatarAppearanceDto Look = new("orc-2", "ovelha", false);
    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 17, 15, 0, 0, TimeSpan.Zero));
    private readonly WorldPresence presence;
    private readonly Guid a = Guid.NewGuid(), b = Guid.NewGuid();

    public WorldPresenceTests() => presence = new WorldPresence(new GameCalendar(time));

    [Fact]
    public void Join_ReturnsWhoIsAlreadyInTheSameRoom()
    {
        var first = presence.Join(Tavern, a, "c1", "Arthur", Look, 3, 4);
        var other = presence.Join($"casa:{a}", b, "c2", "Morgana", Look, 5, 6);
        Assert.Empty(first.Others);
        Assert.Empty(other.Others);

        var second = presence.Join(Tavern, b, "c2", "Morgana", Look, 5, 6);
        Assert.Equal($"casa:{a}", second.Previous);
        Assert.Equal(a, Assert.Single(second.Others).UserId);
    }

    [Fact]
    public void Position_IsKeptInsideTheRoom()
    {
        var (_, me, _, _) = presence.Join(Tavern, a, "c1", "Arthur", Look, -5, 99);
        Assert.Equal((0, WorldPresence.SizeOf(Tavern).Height - 0.01), (me.X, me.Y));

        time.Advance(TimeSpan.FromSeconds(1));
        var (room, move) = presence.Move(a, 50, -3, "cima", true)!.Value;
        Assert.Equal((Tavern, WorldPresence.SizeOf(Tavern).Width - 0.01, 0.0), (room, move.X, move.Y));
    }

    [Fact]
    public void AtMostTenMovesPerSecond()
    {
        presence.Join(Tavern, a, "c1", "Arthur", Look, 3, 4);

        Assert.NotNull(presence.Move(a, 3.1, 4, "baixo", true));
        Assert.Null(presence.Move(a, 3.2, 4, "baixo", true));

        time.Advance(TimeSpan.FromMilliseconds(100));
        Assert.NotNull(presence.Move(a, 3.3, 4, "baixo", true));
    }

    [Fact]
    public void InvalidDirection_IsRefused()
    {
        presence.Join(Tavern, a, "c1", "Arthur", Look, 3, 4);
        Assert.Throws<AppException>(() => presence.Move(a, 3, 4, "N", true));
    }

    [Fact]
    public void LeavesOnlyWhenTheLastTabCloses()
    {
        presence.Join(Tavern, a, "c1", "Arthur", Look, 3, 4);
        var again = presence.Join(Tavern, a, "c2", "Arthur", Look, 3, 4);
        Assert.False(again.Joined);

        Assert.Null(presence.Leave(a, "c1"));
        Assert.Equal(Tavern, presence.Leave(a, "c2"));
        Assert.Equal(0, presence.Count(Tavern));
    }

    [Fact]
    public void MovingOutsideAnyRoom_IsIgnored() => Assert.Null(presence.Move(a, 1, 1, "baixo", false));

    [Theory]
    [InlineData("taberna:javascript", true)]
    [InlineData("taberna:papo", true)]
    [InlineData("taberna", false)]
    [InlineData("taberna:xadrez", false)]
    [InlineData("casa:6f9619ff-8b86-d011-b42d-00cf4fc964ff", true)]
    [InlineData("casa:x", false)]
    [InlineData("mundo", false)]
    public void Rooms_AreATavernThemeOrAHouse(string room, bool valid) => Assert.Equal(valid, WorldPresence.TryParse(room, out _));
}
