using DevMania.Application.Common;
using DevMania.Application.Features.Pets;
using DevMania.Application.Features.Shop;
using DevMania.Application.Features.World;
using DevMania.Application.Tests.Fakes;
using DevMania.Domain.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Tests.Features;

/// <summary>Veterinário (seção 13.4): compra cria o estado, alimentar cobra pelo livro-razão, brincar tem espera.</summary>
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

    /// <summary>O construtor de InventoryItem é interno ao Domain: monta pelo mesmo caminho da compra.</summary>
    private sealed class InventoryItemFactory
    {
        public InventoryItem Create(Guid user, int itemId, DateTime at) =>
            (InventoryItem)Activator.CreateInstance(typeof(InventoryItem), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance,
                null, [user, itemId, at], null)!;
    }
}

/// <summary>Presença na Taberna (seções 9.3 e 13.1).</summary>
public sealed class TavernPresenceTests
{
    private static readonly AvatarAppearanceDto Look = new([1, 5], 9, false);
    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 17, 15, 0, 0, TimeSpan.Zero));
    private readonly TavernPresence tavern;
    private readonly Guid a = Guid.NewGuid(), b = Guid.NewGuid();

    public TavernPresenceTests() => tavern = new TavernPresence(new GameCalendar(time));

    [Fact]
    public void Join_ReturnsWhoIsAlreadyThere()
    {
        var first = tavern.Join(a, "c1", "Arthur", Look, 3, 4);
        var second = tavern.Join(b, "c2", "Morgana", Look, 5, 6);

        Assert.Empty(first.Others);
        Assert.True(second.Joined);
        Assert.Equal(a, Assert.Single(second.Others).UserId);
    }

    [Fact]
    public void Position_IsKeptInsideTheMap()
    {
        var (_, me, _) = tavern.Join(a, "c1", "Arthur", Look, -5, 99);
        Assert.Equal((0, TavernPresence.Height - 0.01), (me.X, me.Y));

        time.Advance(TimeSpan.FromSeconds(1));
        var move = tavern.Move(a, 50, -3, "NE", true)!;
        Assert.Equal((TavernPresence.Width - 0.01, 0), (move.X, move.Y));
    }

    [Fact]
    public void AtMostTenMovesPerSecond()
    {
        tavern.Join(a, "c1", "Arthur", Look, 3, 4);

        Assert.NotNull(tavern.Move(a, 3.1, 4, "SE", true));
        Assert.Null(tavern.Move(a, 3.2, 4, "SE", true));

        time.Advance(TimeSpan.FromMilliseconds(100));
        Assert.NotNull(tavern.Move(a, 3.3, 4, "SE", true));
    }

    [Fact]
    public void InvalidDirection_IsRefused()
    {
        tavern.Join(a, "c1", "Arthur", Look, 3, 4);
        Assert.Throws<AppException>(() => tavern.Move(a, 3, 4, "N", true));
    }

    [Fact]
    public void LeavesOnlyWhenTheLastTabCloses()
    {
        tavern.Join(a, "c1", "Arthur", Look, 3, 4);
        var again = tavern.Join(a, "c2", "Arthur", Look, 3, 4);
        Assert.False(again.Joined);

        Assert.Null(tavern.Leave(a, "c1"));
        Assert.Equal(a, tavern.Leave(a, "c2"));
        Assert.Equal(0, tavern.Count);
    }

    [Fact]
    public void MovingOutsideTheTavern_IsIgnored() => Assert.Null(tavern.Move(a, 1, 1, "SE", false));
}
