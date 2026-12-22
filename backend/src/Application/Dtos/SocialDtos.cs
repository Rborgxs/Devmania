using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Dtos;

public sealed record InboxMessageDto(Guid Id, InboxKind Kind, string Title, string Body, Guid? RefId, DateTime CreatedAt, bool Read,
    int? Amount, Currency? Currency, WeeklyOutcome? WeekOutcome, string? PetAsset)
{
    public static InboxMessageDto From(InboxMessage m, string? petAsset = null) => new(m.Id, m.Kind, m.Title, m.Body, m.RefId, m.CreatedAt,
        m.ReadAt is not null, m.Amount, m.Currency, m.WeekOutcome, petAsset);
}

public sealed record InboxDto(IReadOnlyList<InboxMessageDto> Messages, int Unread);

// Presence: Online, InDuel ou Offline (com LastSeenAt). Where: "Na Taberna · sala", preenchido pela API.
public sealed record FriendDto(Guid FriendshipId, Guid UserId, string DisplayName, string? AvatarUrl, FriendshipStatus Status, bool Incoming,
    DateTime Since, string? Where = null, League? League = null, int? Division = null,
    DevMania.Application.Features.Social.FriendPresence Presence = DevMania.Application.Features.Social.FriendPresence.Offline,
    DateTime? LastSeenAt = null, string? Skin = null);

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

// ---------- Duelo amistoso entre amigos ----------

public sealed record FriendDuelRequest
{
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Escolha o modo.")]
    public GameMode? Mode { get; init; }
}

// Kind = "Friend": o cliente separa do desafio de guilda, que usa o mesmo evento DuelChallenged.
public sealed record FriendDuelChallengeDto(Guid Id, Guid FromUserId, string FromName, Guid ToUserId, string ToName, GameMode Mode,
    DateTime ExpiresAt, string Kind = "Friend");

public sealed record FriendDuelStartedDto(Guid ChallengeId, Guid MatchId);

public sealed record FriendDuelDeclinedDto(Guid ChallengeId, Guid ByUserId);
