using System.ComponentModel.DataAnnotations;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Dtos;

/// <summary>Item da loja com o preço numa moeda só e o que o jogador já tem.</summary>
public sealed record ShopItemDto(
    int Id,
    string Name,
    string Description,
    ItemType Type,
    ItemSlot Slot,
    ItemRarity Rarity,
    Currency Currency,
    int Price,
    string? AssetUrl,
    int LayerOrder,
    bool Owned,
    bool Equipped)
{
    public static ShopItemDto From(Item item, bool owned, bool equipped) => new(
        item.Id, item.Name, item.Description, item.Type, item.Slot, item.Rarity, item.Currency, item.Price,
        item.AssetUrl, item.LayerOrder, owned, equipped);
}

public sealed record WalletDto(int Gold, int Jewels);

public sealed record PurchaseResultDto(ShopItemDto Item, WalletDto Wallet);

public sealed record InventoryItemDto(ShopItemDto Item, DateTime AcquiredAt);

public sealed record EquippedSlotDto(ItemSlot Slot, int ItemId);

public sealed record InventoryDto(IReadOnlyList<InventoryItemDto> Items, IReadOnlyList<EquippedSlotDto> Equipped);

public sealed record EquipRequest
{
    [Required(ErrorMessage = "Escolha o item.")]
    public int? ItemId { get; init; }
}

/// <summary>Crédito de teste (só no Development): a compra de joias chega na fase 6.</summary>
public sealed record DevGrantRequest
{
    [Required(ErrorMessage = "Escolha a moeda.")]
    public Currency? Currency { get; init; }

    [Range(1, 1_000_000, ErrorMessage = "O valor vai de 1 a 1.000.000.")]
    public int Amount { get; init; }
}
