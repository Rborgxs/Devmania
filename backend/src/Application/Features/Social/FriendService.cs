using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Features.Social;

public sealed class FriendService(
    ISocialRepository social,
    IPlayerRepository players,
    IIdentityService identity,
    IUnitOfWork unitOfWork,
    GameCalendar calendar)
{
    public async Task<FriendsDto> ListAsync(Guid userId, CancellationToken cancellationToken)
    {
        var friendships = await social.GetFriendshipsAsync(userId, cancellationToken);
        var cards = await players.GetCardsAsync(friendships.Select(f => f.OtherThan(userId)), cancellationToken);

        FriendDto ToDto(Friendship f)
        {
            var other = f.OtherThan(userId);
            var card = cards.GetValueOrDefault(other);
            return new FriendDto(f.Id, other, card?.DisplayName ?? "Jogador", card?.AvatarUrl, f.Status, f.AddresseeId == userId,
                f.RespondedAt ?? f.CreatedAt);
        }

        return new FriendsDto(
            friendships.Where(f => f.Status == FriendshipStatus.Accepted).Select(ToDto).OrderBy(f => f.DisplayName).ToList(),
            friendships.Where(f => f.Status == FriendshipStatus.Pending && f.AddresseeId == userId).Select(ToDto).ToList(),
            friendships.Where(f => f.Status == FriendshipStatus.Pending && f.RequesterId == userId).Select(ToDto).ToList());
    }

    public async Task<FriendsDto> InviteAsync(Guid userId, string? userName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            throw AppException.Validation("invalid_username", "Informe o nome de usuário.");
        }

        var target = await identity.FindByUserNameAsync(userName.Trim(), cancellationToken)
            ?? throw AppException.NotFound("player_not_found", "Nenhum jogador com esse nome de usuário.");

        if (await social.FindFriendshipAsync(userId, target.Id, cancellationToken) is { } existing)
        {
            throw AppException.Conflict(existing.Status == FriendshipStatus.Accepted ? "already_friends" : "invite_pending",
                existing.Status == FriendshipStatus.Accepted ? "Vocês já são amigos." : "Já existe um convite entre vocês.");
        }

        var now = calendar.UtcNow;
        var friendship = Friendship.Invite(userId, target.Id, now);
        var sender = (await players.GetCardsAsync([userId], cancellationToken)).GetValueOrDefault(userId)?.DisplayName ?? "Um jogador";
        social.Add(friendship);
        social.Add(InboxMessage.Create(target.Id, InboxKind.FriendInvite, $"{sender} quer ser seu amigo",
            $"{sender} enviou um convite de amizade.", now, friendship.Id));

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            throw AppException.Conflict("invite_pending", "Já existe um convite entre vocês.");
        }

        return await ListAsync(userId, cancellationToken);
    }

    public async Task<FriendsDto> AcceptAsync(Guid userId, Guid friendshipId, CancellationToken cancellationToken)
    {
        var friendship = await GetOwnAsync(userId, friendshipId, cancellationToken);
        friendship.Accept(userId, calendar.UtcNow);
        await MarkInviteReadAsync(userId, friendshipId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await ListAsync(userId, cancellationToken);
    }

    // Recusar um convite, cancelar o enviado ou desfazer a amizade.
    public async Task<FriendsDto> RemoveAsync(Guid userId, Guid friendshipId, CancellationToken cancellationToken)
    {
        var friendship = await GetOwnAsync(userId, friendshipId, cancellationToken);
        social.Remove(friendship);
        await MarkInviteReadAsync(userId, friendshipId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await ListAsync(userId, cancellationToken);
    }

    private async Task<Friendship> GetOwnAsync(Guid userId, Guid friendshipId, CancellationToken cancellationToken)
    {
        var friendship = await social.GetFriendshipAsync(friendshipId, cancellationToken);
        return friendship is not null && friendship.Involves(userId)
            ? friendship
            : throw AppException.NotFound("friendship_not_found", "Convite ou amizade não encontrados.");
    }

    private async Task MarkInviteReadAsync(Guid userId, Guid friendshipId, CancellationToken cancellationToken)
    {
        foreach (var message in (await social.GetUnreadAsync(userId, cancellationToken)).Where(m => m.RefId == friendshipId))
        {
            message.MarkRead(calendar.UtcNow);
        }
    }
}
