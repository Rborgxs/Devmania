using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Features.Players;

// Busca de jogador pelo @nome (Amigos → Buscar): o perfil público e a relação com quem buscou,
// para o jogador ver quem é antes de mandar o convite.
public sealed class PlayerLookupService(
    IIdentityService identity,
    ISocialRepository social,
    IPlayerOverviewQueries queries,
    PlayerOverviewService overview)
{
    public async Task<PlayerLookupDto> LookupAsync(Guid viewerId, string? userName, CancellationToken cancellationToken)
    {
        var name = userName?.Trim().TrimStart('@');
        if (string.IsNullOrWhiteSpace(name))
        {
            throw AppException.Validation("invalid_username", "Informe o nome de usuário.");
        }

        var target = await identity.FindByUserNameAsync(name, cancellationToken)
            ?? throw AppException.NotFound("player_not_found", "Nenhum jogador com esse nome de usuário.");

        // O rating segue a regra da liga (oculto abaixo de Safira) mesmo vendo a si mesmo aqui: é o perfil como os outros veem.
        var profile = await overview.GetProfileAsync(target.Id, cancellationToken, ownView: false);
        var guild = await queries.GetGuildAsync(target.Id, cancellationToken);
        var friendship = target.Id == viewerId ? null : await social.FindFriendshipAsync(viewerId, target.Id, cancellationToken);

        var relation = target.Id == viewerId ? PlayerRelation.Self
            : friendship is null ? PlayerRelation.None
            : friendship.Status == FriendshipStatus.Accepted ? PlayerRelation.Friend
            : friendship.RequesterId == viewerId ? PlayerRelation.Outgoing
            : PlayerRelation.Incoming;

        return new PlayerLookupDto(profile, target.UserName, guild?.Name, relation, friendship?.Status == FriendshipStatus.Pending ? friendship.Id : null);
    }
}
