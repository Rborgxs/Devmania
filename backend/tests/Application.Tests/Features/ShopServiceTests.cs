using DevMania.Application.Common;
using DevMania.Application.Features.Shop;
using DevMania.Application.Tests.Fakes;
using DevMania.Domain.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Tests.Features;

public sealed class ShopServiceTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 17, 15, 0, 0, TimeSpan.Zero);

    private readonly InMemoryPlayers players = new();
    private readonly InMemoryShop shop = new();
    private readonly InMemoryLedger ledger = new();
    private readonly FakeUnitOfWork unitOfWork = new();
    private readonly ShopService service;
    private readonly DevWalletService wallet;
    private readonly Guid userId = Guid.NewGuid();

    public ShopServiceTests()
    {
        var calendar = new GameCalendar(new FakeTimeProvider(Start));
        service = new ShopService(shop, players, ledger, unitOfWork, calendar);
        wallet = new DevWalletService(players, ledger, unitOfWork, calendar);

        var profile = PlayerProfile.Create(userId, "Arthur", null, Start.UtcDateTime);
        profile.GrantSignupBonus(Start.UtcDateTime); // 50 de ouro
        players.Add(profile);

        shop.Items.AddRange([
            Item.Create(1, "Espada de treino", "Básica.", ItemType.Skin, ItemSlot.Weapon, ItemRarity.Common, 40, 50),
            Item.Create(2, "Espada rúnica", "Brilha.", ItemType.Skin, ItemSlot.Weapon, ItemRarity.Rare, 45, 50),
            Item.Create(3, "Capa do dragão", "Épica.", ItemType.Skin, ItemSlot.Back, ItemRarity.Epic, 30, 10),
            Item.Create(4, "Coruja", "Um pet.", ItemType.Pet, ItemSlot.Pet, ItemRarity.Common, 10, 90),
            Item.CreateStarter(28, "Cavaleiro", "Brinde.", ItemSlot.Skin, "cavaleiro-1"),
            Item.Create(31, "Cavaleiro de Prata", "Nível 2.", ItemType.Skin, ItemSlot.Skin, ItemRarity.Rare, 40, 0, "cavaleiro-2"),
            Item.Create(5, "Elmo antigo", "Saiu da loja.", ItemType.Skin, ItemSlot.Head, ItemRarity.Common, 10, 40).Retire()
        ]);
    }

    private PlayerProfile Profile => players.Profiles.Single();

    [Fact]
    public async Task Catalog_HidesStarterAndRetiredItems()
    {
        var catalog = await service.ListAsync(userId, null, null, CancellationToken.None);
        Assert.DoesNotContain(catalog, i => i.Id is 28 or 5);
        Assert.Contains(catalog, i => i.Id == 31);
    }

    [Fact]
    public async Task StarterAndRetiredItems_AreNotForSale()
    {
        Assert.Equal("item_unavailable", (await Assert.ThrowsAsync<DomainException>(() => service.PurchaseAsync(userId, 28, CancellationToken.None))).Code);
        Assert.Equal("item_unavailable", (await Assert.ThrowsAsync<DomainException>(() => service.PurchaseAsync(userId, 5, CancellationToken.None))).Code);
        Assert.Equal(50, Profile.GoldBalance);
    }

    [Fact]
    public async Task Skin_IsBoughtAndSwapped_ButNeverLeftEmpty()
    {
        shop.Add(InventoryItem.Grant(userId, shop.Items.Single(i => i.Id == 28), Start.UtcDateTime));
        shop.Add(EquippedItem.Equip(userId, shop.Items.Single(i => i.Id == 28)));

        await service.PurchaseAsync(userId, 31, CancellationToken.None);
        var swapped = await service.EquipAsync(userId, ItemSlot.Skin, 31, CancellationToken.None);
        Assert.Equal(31, swapped.Equipped.Single(e => e.Slot == ItemSlot.Skin).ItemId);
        Assert.Equal(10, Profile.GoldBalance);

        var empty = await Assert.ThrowsAsync<AppException>(() => service.UnequipAsync(userId, ItemSlot.Skin, CancellationToken.None));
        Assert.Equal("skin_required", empty.Code);
    }

    [Fact]
    public async Task Purchase_DebitsTheLedger_AndAddsToTheInventory()
    {
        var result = await service.PurchaseAsync(userId, 1, CancellationToken.None);

        Assert.Equal((10, 0), (result.Wallet.Gold, result.Wallet.Jewels));
        Assert.True(result.Item.Owned);
        var entry = Assert.Single(ledger.Entries);
        Assert.Equal((Currency.Gold, -40, LedgerReason.ItemPurchase, "1", 10), (entry.Currency, entry.Amount, entry.Reason, entry.RefId, entry.BalanceAfter));
        Assert.Single(shop.Inventory);
        Assert.Equal(1, unitOfWork.TransactionCount);
    }

    [Fact]
    public async Task Purchase_SameItemTwice_IsRefused()
    {
        await service.PurchaseAsync(userId, 4, CancellationToken.None);

        var error = await Assert.ThrowsAsync<AppException>(() => service.PurchaseAsync(userId, 4, CancellationToken.None));

        Assert.Equal(("item_owned", AppErrorKind.Conflict), (error.Code, error.Kind));
        Assert.Equal(40, Profile.GoldBalance);
    }

    [Fact]
    public async Task Purchase_WithoutEnoughGold_ChangesNothing()
    {
        await service.PurchaseAsync(userId, 1, CancellationToken.None);

        var error = await Assert.ThrowsAsync<InsufficientFundsException>(() => service.PurchaseAsync(userId, 2, CancellationToken.None));

        Assert.Equal("insufficient_funds", error.Code);
        Assert.Equal(10, Profile.GoldBalance);
        Assert.Single(shop.Inventory);
    }

    [Fact]
    public async Task EpicItem_CostsJewels()
    {
        await Assert.ThrowsAsync<InsufficientFundsException>(() => service.PurchaseAsync(userId, 3, CancellationToken.None));

        var granted = await wallet.GrantAsync(userId, Currency.Jewel, 30, CancellationToken.None);
        Assert.Equal(30, granted.Jewels);

        var result = await service.PurchaseAsync(userId, 3, CancellationToken.None);

        Assert.Equal((50, 0), (result.Wallet.Gold, result.Wallet.Jewels));
        Assert.Equal([LedgerReason.DevGrant, LedgerReason.ItemPurchase], ledger.Entries.Select(e => e.Reason).ToArray());
    }

    [Fact]
    public async Task UnknownItem_IsNotFound()
    {
        var error = await Assert.ThrowsAsync<AppException>(() => service.PurchaseAsync(userId, 99, CancellationToken.None));
        Assert.Equal("item_not_found", error.Code);
    }

    [Fact]
    public async Task Equip_RequiresOwningTheItem_AndTheRightSlot()
    {
        var notOwned = await Assert.ThrowsAsync<AppException>(() => service.EquipAsync(userId, ItemSlot.Weapon, 1, CancellationToken.None));
        Assert.Equal("item_not_owned", notOwned.Code);

        await service.PurchaseAsync(userId, 1, CancellationToken.None);
        var wrongSlot = await Assert.ThrowsAsync<AppException>(() => service.EquipAsync(userId, ItemSlot.Head, 1, CancellationToken.None));
        Assert.Equal("wrong_slot", wrongSlot.Code);

        var inventory = await service.EquipAsync(userId, ItemSlot.Weapon, 1, CancellationToken.None);

        Assert.Equal((ItemSlot.Weapon, 1), (inventory.Equipped.Single().Slot, inventory.Equipped.Single().ItemId));
        Assert.True(inventory.Items.Single().Item.Equipped);
    }

    [Fact]
    public async Task Equip_ReplacesTheItemOfTheSlot_AndUnequipEmptiesIt()
    {
        await wallet.GrantAsync(userId, Currency.Gold, 100, CancellationToken.None);
        await service.PurchaseAsync(userId, 1, CancellationToken.None);
        await service.PurchaseAsync(userId, 2, CancellationToken.None);
        await service.EquipAsync(userId, ItemSlot.Weapon, 1, CancellationToken.None);

        var swapped = await service.EquipAsync(userId, ItemSlot.Weapon, 2, CancellationToken.None);
        Assert.Equal(2, swapped.Equipped.Single().ItemId);
        Assert.Single(shop.Equipped);

        var empty = await service.UnequipAsync(userId, ItemSlot.Weapon, CancellationToken.None);
        Assert.Empty(empty.Equipped);
        Assert.Equal(2, empty.Items.Count);
    }

    [Fact]
    public async Task List_FiltersAndMarksOwned()
    {
        await service.PurchaseAsync(userId, 4, CancellationToken.None);

        var pets = await service.ListAsync(userId, ItemType.Pet, null, CancellationToken.None);
        var weapons = await service.ListAsync(userId, null, ItemSlot.Weapon, CancellationToken.None);

        Assert.True(Assert.Single(pets).Owned);
        Assert.Equal([1, 2], weapons.Select(i => i.Id).ToArray());
        Assert.Equal((Currency.Jewel, 30), (await service.ListAsync(userId, null, ItemSlot.Back, CancellationToken.None)).Select(i => (i.Currency, i.Price)).Single());
    }
}
