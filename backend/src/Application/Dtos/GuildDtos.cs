using System.ComponentModel.DataAnnotations;
using DevMania.Domain.Enums;
using DevMania.Domain.Guilds;

namespace DevMania.Application.Dtos;

public sealed record ChatLineDto(long Id, string Channel, Guid UserId, string DisplayName, string Text, DateTime CreatedAt);

public sealed record TavernThemeDto(string Id, string Name, int Players);

public sealed record GuildSummaryDto(Guid Id, string Name, string Tag, string? Description, int Members, int MaxMembers);

public sealed record GuildMemberDto(Guid UserId, string DisplayName, string? AvatarUrl, GuildRole Role, DateTime JoinedAt, int WeekContributions);

public sealed record GuildChallengeDto(DateTime StartsAt, DateTime EndsAt, int Goal, int Done, int Mine, int Reward);

public sealed record GuildEventDto(int Id, string Name, string Enemy, string Description, int Hp, int Damage, int MyDamage,
    DateTime StartsAt, DateTime EndsAt, bool Defeated, int Reward);

public sealed record GuildDuelChallengeDto(Guid Id, Guid FromUserId, string FromName, Guid ToUserId, string ToName, GameMode Mode,
    DateTime ExpiresAt);

public sealed record GuildDetailDto(Guid Id, string Name, string Tag, string? Description, Guid OwnerId, DateTime CreatedAt,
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
