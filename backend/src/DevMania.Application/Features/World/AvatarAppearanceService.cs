using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Domain.Enums;

namespace DevMania.Application.Features.World;

/// <summary>Nome e aparência do avatar (itens equipados por camada e o pet) para quem está na Taberna.</summary>
public sealed class AvatarAppearanceService(IPlayerRepository players, IShopRepository shop, GameCalendar calendar)
{
    public async Task<(string DisplayName, AvatarAppearanceDto Appearance)> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await players.GetProfileAsync(userId, cancellationToken)
            ?? throw AppException.NotFound("player_not_found", "Jogador não encontrado.");

        var equipped = await shop.GetEquippedAsync(userId, cancellationToken);
        var items = (await shop.GetItemsAsync(equipped.Select(e => e.ItemId), cancellationToken)).ToDictionary(i => i.Id);

        var layers = equipped
            .Where(e => e.Slot != ItemSlot.Pet && items.ContainsKey(e.ItemId))
            .OrderBy(e => items[e.ItemId].LayerOrder)
            .Select(e => e.ItemId)
            .ToList();

        var petId = equipped.FirstOrDefault(e => e.Slot == ItemSlot.Pet)?.ItemId;
        var sad = false;
        if (petId is { } id && await shop.GetPetAsync(userId, id, cancellationToken) is { } pet)
        {
            sad = pet.IsSad(calendar.UtcNow);
        }

        return (profile.DisplayName, new AvatarAppearanceDto(layers, petId, sad));
    }
}
