using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Dtos;

public sealed record InboxMessageDto(Guid Id, InboxKind Kind, string Title, string Body, Guid? RefId, DateTime CreatedAt, bool Read)
{
    public static InboxMessageDto From(InboxMessage m) => new(m.Id, m.Kind, m.Title, m.Body, m.RefId, m.CreatedAt, m.ReadAt is not null);
}

public sealed record InboxDto(IReadOnlyList<InboxMessageDto> Messages, int Unread);

public sealed record FriendDto(Guid FriendshipId, Guid UserId, string DisplayName, string? AvatarUrl, FriendshipStatus Status, bool Incoming,
    DateTime Since, string? Where = null);

public sealed record FriendsDto(IReadOnlyList<FriendDto> Friends, IReadOnlyList<FriendDto> Incoming, IReadOnlyList<FriendDto> Outgoing);

public sealed record FriendInviteRequest
{
    public string? UserName { get; init; }
}

public sealed record HouseInviteRequest
{
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Escolha o amigo.")]
    public Guid? FriendId { get; init; }
}
