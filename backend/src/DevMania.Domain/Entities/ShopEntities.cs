using DevMania.Domain.Common;
using DevMania.Domain.Enums;

namespace DevMania.Domain.Entities;

/// <summary>
/// Item do catálogo da loja (tabela Items, seção 11.5). Tem um preço só, em ouro ou em joias,
/// conforme a raridade (Apêndice A.8): Comum, Incomum e Rara em ouro; Épica, Lendária e Mítica em joias.
/// </summary>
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

    /// <summary>Arte do item; nula até a fase 5 (avatar em camadas).</summary>
    public string? AssetUrl { get; private set; }

    /// <summary>Ordem de desenho da camada do avatar (seção 13.3).</summary>
    public int LayerOrder { get; private set; }

    public bool IsActive { get; private set; }

    public static Item Create(int id, string name, string description, ItemType type, ItemSlot slot, ItemRarity rarity,
        int price, int layerOrder, string? assetUrl = null)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > NameMaxLength)
        {
            throw new ArgumentException($"O nome do item deve ter de 1 a {NameMaxLength} caracteres.", nameof(name));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(price);
        if ((type == ItemType.Pet) != (slot == ItemSlot.Pet))
        {
            throw new ArgumentException("Pets usam o slot Pet, e só eles.", nameof(slot));
        }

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

    /// <summary>Moeda de cada raridade (seção 6.1 e Apêndice A.8).</summary>
    public static Currency CurrencyFor(ItemRarity rarity) =>
        rarity >= ItemRarity.Epic ? Currency.Jewel : Currency.Gold;

    public Currency Currency => PriceJewel is not null ? Currency.Jewel : Currency.Gold;

    public int Price => PriceGold ?? PriceJewel ?? throw new InvalidOperationException($"O item {Id} está sem preço.");

    /// <summary>
    /// Compra: debita o preço no livro-razão do jogador (recusa se faltar saldo) e devolve o
    /// lançamento e o item do inventário, para serem gravados juntos na mesma transação.
    /// </summary>
    public (LedgerEntry Entry, InventoryItem Owned) SellTo(PlayerProfile buyer, DateTime nowUtc)
    {
        if (!IsActive)
        {
            throw new DomainException("Este item não está mais à venda.", "item_unavailable");
        }

        var entry = buyer.Post(Currency, -Price, LedgerReason.ItemPurchase, "Item", Id.ToString(), nowUtc);
        return (entry, new InventoryItem(buyer.UserId, Id, nowUtc));
    }
}

/// <summary>Item que o jogador possui (tabela Inventory). Única por (UserId, ItemId).</summary>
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

    public Guid UserId { get; private set; }
    public int ItemId { get; private set; }
    public DateTime AcquiredAt { get; private set; }
}

/// <summary>Item equipado num slot (tabela EquippedItems). Única por (UserId, Slot).</summary>
public class EquippedItem
{
    private EquippedItem()
    {
    }

    public Guid UserId { get; private set; }
    public ItemSlot Slot { get; private set; }
    public int ItemId { get; private set; }

    public static EquippedItem Equip(Guid userId, Item item) => new() { UserId = userId, Slot = item.Slot, ItemId = item.Id };

    /// <summary>Troca o item do slot; o novo precisa ser do mesmo slot.</summary>
    public void Replace(Item item)
    {
        if (item.Slot != Slot)
        {
            throw new DomainException("Esse item não vai nesse slot.", "wrong_slot");
        }

        ItemId = item.Id;
    }
}
