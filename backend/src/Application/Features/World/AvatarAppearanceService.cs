using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Features.Shop;
using DevMania.Domain.Enums;

namespace DevMania.Application.Features.World;

// Nome, skin e pet equipado de quem está na Taberna (ids do manifest do jogo).
public sealed class AvatarAppearanceService(IPlayerRepository players, IShopRepository shop, GameCalendar calendar)
{
    public async Task<(string DisplayName, AvatarAppearanceDto Appearance)> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await players.GetProfileAsync(userId, cancellationToken)
            ?? throw AppException.NotFound("player_not_found", "Jogador não encontrado.");

        var skin = await EquippedSkin.ResolveAsync(shop, userId, cancellationToken);
        var petSlot = (await shop.GetEquippedAsync(userId, cancellationToken)).FirstOrDefault(e => e.Slot == ItemSlot.Pet);
        string? pet = null;
        var sad = false;
        if (petSlot is not null)
        {
            pet = (await shop.GetItemAsync(petSlot.ItemId, cancellationToken))?.AssetUrl;
            if (await shop.GetPetAsync(userId, petSlot.ItemId, cancellationToken) is { } state)
            {
                sad = state.IsSad(calendar.UtcNow);
            }
        }

        return (profile.DisplayName, new AvatarAppearanceDto(skin, pet, sad));
    }
}
