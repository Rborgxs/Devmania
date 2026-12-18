using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Domain.Enums;

namespace DevMania.Application.Features.World;

// Nome e pet equipado de quem está na Taberna; o personagem é a skin do jogador.
public sealed class AvatarAppearanceService(IPlayerRepository players, IShopRepository shop, GameCalendar calendar)
{
    public async Task<(string DisplayName, AvatarAppearanceDto Appearance)> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await players.GetProfileAsync(userId, cancellationToken)
            ?? throw AppException.NotFound("player_not_found", "Jogador não encontrado.");

        var equipped = await shop.GetEquippedAsync(userId, cancellationToken);
        var petId = equipped.FirstOrDefault(e => e.Slot == ItemSlot.Pet)?.ItemId;
        var sad = false;
        if (petId is { } id && await shop.GetPetAsync(userId, id, cancellationToken) is { } pet)
        {
            sad = pet.IsSad(calendar.UtcNow);
        }

        return (profile.DisplayName, new AvatarAppearanceDto(petId, sad));
    }
}
