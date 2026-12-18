using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Features.Shop;

/// <summary>
/// Loja da Oficina (seção 6): catálogo, compra com ouro ou joias pelo livro-razão, inventário e
/// equipamento por slot. A compra roda numa transação com o <c>Version</c> do perfil como token
/// de concorrência: duas compras ao mesmo tempo não gastam o mesmo saldo duas vezes.
/// </summary>
public sealed class ShopService(
    IShopRepository shop,
    IPlayerRepository players,
    ILedgerRepository ledger,
    IUnitOfWork unitOfWork,
    GameCalendar calendar)
{
    public async Task<IReadOnlyList<ShopItemDto>> ListAsync(Guid userId, ItemType? type, ItemSlot? slot, CancellationToken cancellationToken)
    {
        var items = await shop.ListItemsAsync(type, slot, cancellationToken);
        var owned = (await shop.GetInventoryAsync(userId, cancellationToken)).Select(i => i.ItemId).ToHashSet();
        var equipped = (await shop.GetEquippedAsync(userId, cancellationToken)).Select(e => e.ItemId).ToHashSet();

        return items.Select(i => ShopItemDto.From(i, owned.Contains(i.Id), equipped.Contains(i.Id))).ToList();
    }

    public async Task<PurchaseResultDto> PurchaseAsync(Guid userId, int itemId, CancellationToken cancellationToken)
    {
        try
        {
            return await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                var item = await shop.GetItemAsync(itemId, ct)
                    ?? throw AppException.NotFound("item_not_found", "Item não encontrado.");

                if (await shop.OwnsAsync(userId, itemId, ct))
                {
                    throw ItemOwned();
                }

                var profile = await players.GetProfileAsync(userId, ct)
                    ?? throw AppException.NotFound("player_not_found", "Jogador não encontrado.");

                var (entry, owned) = item.SellTo(profile, calendar.UtcNow);
                ledger.Add(entry);
                shop.Add(owned);

                // Pet novo chega com fome e felicidade cheias, na mesma transação da compra (seção 13.4).
                if (item.Type == ItemType.Pet)
                {
                    shop.Add(PetState.Adopt(userId, item.Id, calendar.UtcNow));
                }
                await unitOfWork.SaveChangesAsync(ct);

                return new PurchaseResultDto(ShopItemDto.From(item, owned: true, equipped: false),
                    new WalletDto(profile.GoldBalance, profile.JewelBalance));
            }, cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            // A outra compra do mesmo item gravou primeiro (chave do inventário).
            throw ItemOwned();
        }
    }

    public async Task<InventoryDto> InventoryAsync(Guid userId, CancellationToken cancellationToken)
    {
        var inventory = await shop.GetInventoryAsync(userId, cancellationToken);
        var equipped = await shop.GetEquippedAsync(userId, cancellationToken);
        var items = (await shop.GetItemsAsync(inventory.Select(i => i.ItemId), cancellationToken)).ToDictionary(i => i.Id);
        var equippedIds = equipped.Select(e => e.ItemId).ToHashSet();

        var list = inventory
            .Where(i => items.ContainsKey(i.ItemId))
            .OrderBy(i => items[i.ItemId].Slot)
            .ThenBy(i => items[i.ItemId].Rarity)
            .ThenBy(i => i.ItemId)
            .Select(i => new InventoryItemDto(ShopItemDto.From(items[i.ItemId], owned: true, equippedIds.Contains(i.ItemId)), i.AcquiredAt))
            .ToList();

        return new InventoryDto(list, Equipment(equipped));
    }

    /// <summary>Equipa um item que o jogador tem no slot dele, trocando o que estava lá.</summary>
    public async Task<InventoryDto> EquipAsync(Guid userId, ItemSlot slot, int itemId, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(slot))
        {
            throw AppException.Validation("invalid_slot", "Slot desconhecido.");
        }

        var item = await shop.GetItemAsync(itemId, cancellationToken)
            ?? throw AppException.NotFound("item_not_found", "Item não encontrado.");

        if (!await shop.OwnsAsync(userId, itemId, cancellationToken))
        {
            throw AppException.Conflict("item_not_owned", "Você ainda não tem este item. Compre na loja primeiro.");
        }

        if (item.Slot != slot)
        {
            throw AppException.Validation("wrong_slot", "Esse item não vai nesse slot.");
        }

        var current = (await shop.GetEquippedAsync(userId, cancellationToken)).FirstOrDefault(e => e.Slot == slot);
        if (current is null)
        {
            shop.Add(EquippedItem.Equip(userId, item));
        }
        else
        {
            current.Replace(item);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await InventoryAsync(userId, cancellationToken);
    }

    public async Task<InventoryDto> UnequipAsync(Guid userId, ItemSlot slot, CancellationToken cancellationToken)
    {
        var current = (await shop.GetEquippedAsync(userId, cancellationToken)).FirstOrDefault(e => e.Slot == slot);
        if (current is not null)
        {
            shop.Remove(current);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return await InventoryAsync(userId, cancellationToken);
    }

    private static IReadOnlyList<EquippedSlotDto> Equipment(IEnumerable<EquippedItem> equipped) =>
        equipped.OrderBy(e => e.Slot).Select(e => new EquippedSlotDto(e.Slot, e.ItemId)).ToList();

    private static AppException ItemOwned() =>
        AppException.Conflict("item_owned", "Você já tem este item.");
}
