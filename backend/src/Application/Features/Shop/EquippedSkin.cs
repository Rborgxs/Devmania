using DevMania.Application.Abstractions;
using DevMania.Domain.Enums;

namespace DevMania.Application.Features.Shop;

// Id da skin equipada no manifest do jogo (o AssetUrl do item).
public static class EquippedSkin
{
    public const string Default = "cavaleiro-1";

    public static async Task<string> ResolveAsync(IShopRepository shop, Guid userId, CancellationToken cancellationToken)
    {
        var slot = (await shop.GetEquippedAsync(userId, cancellationToken)).FirstOrDefault(e => e.Slot == ItemSlot.Skin);
        if (slot is null)
        {
            return Default;
        }

        var item = await shop.GetItemAsync(slot.ItemId, cancellationToken);
        return item?.AssetUrl ?? Default;
    }
}
