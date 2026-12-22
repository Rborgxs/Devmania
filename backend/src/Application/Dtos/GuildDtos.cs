using System.ComponentModel.DataAnnotations;
using DevMania.Domain.Enums;
using DevMania.Domain.Guilds;
using DevMania.Application.Features.Social;

namespace DevMania.Application.Dtos;

public sealed record ChatLineDto(long Id, string Channel, Guid UserId, string DisplayName, string Text, DateTime CreatedAt);

public sealed record TavernThemeDto(string Id, string Name, int Players);

public sealed record GuildSummaryDto(Guid Id, string Name, string Tag, string? Description, int Members, int MaxMembers,
    string EmblemIcon, string EmblemColor, League? AverageLeague);

public sealed record GuildInviteDto(Guid Id, Guid GuildId, string Name, string Tag, string EmblemIcon, string EmblemColor, int Members,
    int MaxMembers, string FromName, DateTime CreatedAt);

public sealed record GuildAvailabilityDto(bool NameTaken, bool TagTaken);

public sealed record GuildDamageDto(Guid UserId, string DisplayName, int Damage);

public sealed record GuildMemberDto(Guid UserId, string DisplayName, string? AvatarUrl, GuildRole Role, DateTime JoinedAt, int WeekContributions,
    string? Skin = null, League? League = null, int? Division = null, FriendPresence Presence = FriendPresence.Offline, bool IsFriend = false);

public sealed record GuildChallengeDto(DateTime StartsAt, DateTime EndsAt, int Goal, int Done, int Mine, int Reward);

public sealed record GuildEventDto(int Id, string Name, string Enemy, string Description, int Hp, int Damage, int MyDamage,
    DateTime StartsAt, DateTime EndsAt, bool Defeated, int Reward, IReadOnlyList<GuildDamageDto> Top);

public sealed record GuildDuelChallengeDto(Guid Id, Guid FromUserId, string FromName, Guid ToUserId, string ToName, GameMode Mode,
    DateTime ExpiresAt, string Kind = "Guild");

public sealed record GuildDetailDto(Guid Id, string Name, string Tag, string? Description, string EmblemIcon, string EmblemColor,
    Guid OwnerId, DateTime CreatedAt,
    GuildRole MyRole, int MaxMembers, IReadOnlyList<GuildMemberDto> Members, GuildChallengeDto Challenge, GuildEventDto? Event,
    IReadOnlyList<GuildDuelChallengeDto> Duels, IReadOnlyList<GameMode> MyModes);

public sealed record MyGuildDto(GuildDetailDto? Guild, int CreationCost);

public sealed record CreateGuildRequest
{
    [Required(ErrorMessage = "Informe o nome da guilda.")]
    public string Name { get; init; } = string.Empty;

    [Required(ErrorMessage = "Informe a tag.")]
    public string Tag { get; init; } = string.Empty;

    public string? Description { get; init; }

    public string? EmblemIcon { get; init; }

    public string? EmblemColor { get; init; }
}

public sealed record GuildInviteRequest
{
    [Required(ErrorMessage = "Informe o nome de usuário.")]
    public string UserName { get; init; } = string.Empty;
}

public sealed record GuildRoleRequest
{
    [Required(ErrorMessage = "Escolha o cargo.")]
    public GuildRole? Role { get; init; }
}

public sealed record GuildDuelRequest
{
    [Required(ErrorMessage = "Escolha o adversário.")]
    public Guid? OpponentId { get; init; }

    public GameMode Mode { get; init; } = GameMode.Fit;
}

public sealed record GuildDuelStartedDto(Guid ChallengeId, Guid MatchId);
