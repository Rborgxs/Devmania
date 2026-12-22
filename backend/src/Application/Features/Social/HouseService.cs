using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Features.Social;

// Visitas à casa: o anfitrião convida um amigo pelo inbox; só amigos aceitos entram.
public sealed class HouseService(ISocialRepository social, IPlayerRepository players, IUnitOfWork unitOfWork, GameCalendar calendar)
{
    public async Task InviteAsync(Guid hostId, Guid friendId, CancellationToken cancellationToken)
    {
        if (!await AreFriendsAsync(hostId, friendId, cancellationToken))
        {
            throw AppException.Conflict("not_friends", "Só dá para convidar amigos.");
        }

        var host = (await players.GetCardsAsync([hostId], cancellationToken)).GetValueOrDefault(hostId)?.DisplayName ?? "Um amigo";
        await social.AddNoticeAsync(InboxMessage.Create(friendId, InboxKind.HouseInvite, $"{host} convidou você para a casa",
            $"{host} está esperando você. Toque em Visitar para entrar na casa.", calendar.UtcNow, hostId), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> CanVisitAsync(Guid visitorId, Guid hostId, CancellationToken cancellationToken) =>
        visitorId == hostId || await AreFriendsAsync(visitorId, hostId, cancellationToken);

    private async Task<bool> AreFriendsAsync(Guid a, Guid b, CancellationToken cancellationToken) =>
        a != b && await social.FindFriendshipAsync(a, b, cancellationToken) is { Status: FriendshipStatus.Accepted };
}
