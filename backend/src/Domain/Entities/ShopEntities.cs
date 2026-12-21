using DevMania.Domain.Common;
using DevMania.Domain.Enums;

namespace DevMania.Domain.Entities;

public class Item
{
    public const int NameMaxLength = 80;
    public const int DescriptionMaxLength = 300;

    private Item()
    {
    }

    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public ItemType Type { get; private set; }
    public ItemSlot Slot { get; private set; }
    public ItemRarity Rarity { get; private set; }
    public int? PriceGold { get; private set; }
    public int? PriceJewel { get; private set; }

    public string? AssetUrl { get; private set; }

    public int LayerOrder { get; private set; }

    public bool IsActive { get; private set; }

    // Brinde de toda conta nova: não tem preço e não é vendido.
    public bool IsStarter { get; private set; }

    public static Item Create(int id, string name, string description, ItemType type, ItemSlot slot, ItemRarity rarity,
        int price, int layerOrder, string? assetUrl = null)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > NameMaxLength)
        {
            throw new ArgumentException($"O nome do item deve ter de 1 a {NameMaxLength} caracteres.", nameof(name));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(price);
        ValidateSlot(type, slot);

        var currency = CurrencyFor(rarity);
        return new Item
        {
            Id = id,
            Name = name,
            Description = description,
            Type = type,
            Slot = slot,
            Rarity = rarity,
            PriceGold = currency == Currency.Gold ? price : null,
            PriceJewel = currency == Currency.Jewel ? price : null,
            LayerOrder = layerOrder,
            AssetUrl = assetUrl,
            IsActive = true
        };
    }

    public static Item CreateStarter(int id, string name, string description, ItemSlot slot, string assetUrl)
    {
        ValidateSlot(ItemType.Skin, slot);
        return new Item
        {
            Id = id,
            Name = name,
            Description = description,
            Type = ItemType.Skin,
            Slot = slot,
            Rarity = ItemRarity.Common,
            AssetUrl = assetUrl,
            IsActive = true,
            IsStarter = true
        };
    }

    // Sai da loja; quem já tem continua tendo.
    public Item Retire()
    {
        IsActive = false;
        return this;
    }

    private static void ValidateSlot(ItemType type, ItemSlot slot)
    {
        if ((type == ItemType.Pet) != (slot == ItemSlot.Pet))
        {
            throw new ArgumentException("Pets usam o slot Pet, e só eles.", nameof(slot));
        }
    }

    public static Currency CurrencyFor(ItemRarity rarity) =>
        rarity >= ItemRarity.Epic ? Currency.Jewel : Currency.Gold;

    public Currency Currency => PriceJewel is not null ? Currency.Jewel : Currency.Gold;

    public int Price => PriceGold ?? PriceJewel ?? 0;

    public (LedgerEntry Entry, InventoryItem Owned) SellTo(PlayerProfile buyer, DateTime nowUtc)
    {
        if (!IsActive || IsStarter)
        {
            throw new DomainException("Este item não está à venda.", "item_unavailable");
        }

        var entry = buyer.Post(Currency, -Price, LedgerReason.ItemPurchase, "Item", Id.ToString(), nowUtc);
        return (entry, new InventoryItem(buyer.UserId, Id, nowUtc));
    }
}

public class InventoryItem
{
    private InventoryItem()
    {
    }

    internal InventoryItem(Guid userId, int itemId, DateTime acquiredAt)
    {
        UserId = userId;
        ItemId = itemId;
        AcquiredAt = acquiredAt;
    }

    public static InventoryItem Grant(Guid userId, Item item, DateTime acquiredAt) => new(userId, item.Id, acquiredAt);

    public Guid UserId { get; private set; }
    public int ItemId { get; private set; }
    public DateTime AcquiredAt { get; private set; }
}

public class EquippedItem
{
    private EquippedItem()
    {
    }

    public Guid UserId { get; private set; }
    public ItemSlot Slot { get; private set; }
    public int ItemId { get; private set; }

    public static EquippedItem Equip(Guid userId, Item item) => new() { UserId = userId, Slot = item.Slot, ItemId = item.Id };

    public void Replace(Item item)
    {
        if (item.Slot != Slot)
        {
            throw new DomainException("Esse item não vai nesse slot.", "wrong_slot");
        }

        ItemId = item.Id;
    }
}
