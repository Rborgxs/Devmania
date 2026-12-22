using DevMania.Domain.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Domain.Tests.Entities;

public class ShopEntitiesTests
{
    [Theory]
    [InlineData("A", "A")]
    [InlineData("  Bolinha  ", "Bolinha")]
    [InlineData("12345678901234567890", "12345678901234567890")]
    public void PetRename_AcceptsOneToTwentyCharacters(string input, string expected)
    {
        var pet = PetState.Adopt(Guid.NewGuid(), 19, DateTime.UtcNow);
        pet.Rename(input);
        Assert.Equal(expected, pet.Nickname);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("123456789012345678901")]
    public void PetRename_RejectsEmptyOrLongerThanTwenty(string? input)
    {
        var pet = PetState.Adopt(Guid.NewGuid(), 19, DateTime.UtcNow);
        var error = Assert.Throws<DomainException>(() => pet.Rename(input));
        Assert.Equal("invalid_pet_name", error.Code);
        Assert.Null(pet.Nickname);
    }

    private static readonly DateTime Now = new(2026, 12, 15, 15, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(ItemRarity.Common, Currency.Gold)]
    [InlineData(ItemRarity.Uncommon, Currency.Gold)]
    [InlineData(ItemRarity.Rare, Currency.Gold)]
    [InlineData(ItemRarity.Epic, Currency.Jewel)]
    [InlineData(ItemRarity.Legendary, Currency.Jewel)]
    [InlineData(ItemRarity.Mythic, Currency.Jewel)]
    public void Item_HasExactlyOnePrice_InTheCurrencyOfItsRarity(ItemRarity rarity, Currency currency)
    {
        var item = Item.Create(1, "Elmo", "Teste", ItemType.Skin, ItemSlot.Head, rarity, 50, 3);

        Assert.Equal(currency, item.Currency);
        Assert.Equal(50, item.Price);
        Assert.True(item.PriceGold is null ^ item.PriceJewel is null);
    }

    [Fact]
    public void Starter_HasNoPrice_AndCannotBeSold()
    {
        var starter = Item.CreateStarter(28, "Cavaleiro", "", ItemSlot.Skin, "cavaleiro-1");
        Assert.True(starter.IsStarter);
        Assert.Equal((null, null, 0), (starter.PriceGold, starter.PriceJewel, starter.Price));

        var buyer = PlayerProfile.Create(Guid.NewGuid(), "Arthur", null, Now);
        Assert.Equal("item_unavailable", Assert.Throws<DomainException>(() => starter.SellTo(buyer, Now)).Code);
    }

    [Fact]
    public void RetiredItem_LeavesTheShop()
    {
        var item = Item.Create(1, "Elmo", "", ItemType.Skin, ItemSlot.Head, ItemRarity.Common, 10, 40).Retire();
        Assert.False(item.IsActive);
    }

    [Fact]
    public void Pets_UseOnlyThePetSlot()
    {
        Assert.Throws<ArgumentException>(() => Item.Create(1, "Lobo", "", ItemType.Pet, ItemSlot.Head, ItemRarity.Rare, 10, 0));
        Assert.Throws<ArgumentException>(() => Item.Create(1, "Elmo", "", ItemType.Skin, ItemSlot.Pet, ItemRarity.Rare, 10, 0));
    }

    [Fact]
    public void Purchase_DebitsTheLedger_AndRefusesWithoutBalance()
    {
        var profile = PlayerProfile.Create(Guid.NewGuid(), "Arthur", 1, Now);
        profile.GrantSignupBonus(Now); // 50 de ouro
        var cheap = Item.Create(1, "Botas", "", ItemType.Skin, ItemSlot.Feet, ItemRarity.Common, 40, 1);
        var jewel = Item.Create(2, "Capa", "", ItemType.Skin, ItemSlot.Back, ItemRarity.Epic, 5, 2);

        var (entry, owned) = cheap.SellTo(profile, Now);

        Assert.Equal(-40, entry.Amount);
        Assert.Equal(LedgerReason.ItemPurchase, entry.Reason);
        Assert.Equal("1", entry.RefId);
        Assert.Equal(10, profile.GoldBalance);
        Assert.Equal(1, owned.ItemId);

        Assert.Throws<InsufficientFundsException>(() => cheap.SellTo(profile, Now));
        Assert.Throws<InsufficientFundsException>(() => jewel.SellTo(profile, Now));
        Assert.Equal(10, profile.GoldBalance);
    }

    [Fact]
    public void Equip_KeepsOneItemPerSlot()
    {
        var userId = Guid.NewGuid();
        var helmet = Item.Create(1, "Elmo", "", ItemType.Skin, ItemSlot.Head, ItemRarity.Common, 10, 3);
        var otherHelmet = Item.Create(2, "Chapéu", "", ItemType.Skin, ItemSlot.Head, ItemRarity.Common, 10, 3);
        var boots = Item.Create(3, "Botas", "", ItemType.Skin, ItemSlot.Feet, ItemRarity.Common, 10, 1);

        var equipped = EquippedItem.Equip(userId, helmet);
        equipped.Replace(otherHelmet);

        Assert.Equal(ItemSlot.Head, equipped.Slot);
        Assert.Equal(2, equipped.ItemId);
        var error = Assert.Throws<DomainException>(() => equipped.Replace(boots));
        Assert.Equal("wrong_slot", error.Code);
    }
}
