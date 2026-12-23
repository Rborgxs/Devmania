using System.ComponentModel.DataAnnotations;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Application.Dtos;

public sealed record MasterTraitDto(string Icon, string Label);

public sealed record MasterDto(int Id, string Name, string Title, string Description, string ImageUrl, IReadOnlyList<MasterTraitDto> Traits)
{
    public static MasterDto From(Master master) => new(
        master.Id, master.Name, master.Title, master.Description, master.ImageUrl,
        master.Traits.Select(t => new MasterTraitDto(t.Icon, t.Label)).ToList());
}

public sealed record PlayerLeagueDto(
    League? League,
    int? Division,
    bool PlacementDone,
    bool RatingVisible,
    IReadOnlyList<GameMode> UnlockedModes,
    bool CanJoinTournaments)
{
    public static PlayerLeagueDto From(PlayerLeague? league)
    {
        var current = league?.League;
        return new PlayerLeagueDto(
            current,
            league?.Division,
            league?.PlacementDone ?? false,
            current is { } visible && LeagueRules.IsRatingVisible(visible),
            current is { } unlocked ? LeagueRules.UnlockedModes(unlocked) : [],
            current is { } tournaments && LeagueRules.CanJoinTournaments(tournaments));
    }
}

public sealed record PlayerRatingsDto(int? Fit, int? Fix, int? Style, double? Overall);

public sealed record PlayerMeResponse(
    Guid UserId,
    string UserName,
    string Email,
    string DisplayName,
    string? Bio,
    ProgrammingLanguage PreferredLanguage,
    MasterDto? Master,
    int Gold,
    int Jewels,
    PlayerLeagueDto League,
    PlayerRatingsDto Ratings,
    PlayerStreakDto? Streak = null,
    int UnreadInbox = 0,
    string Skin = "cavaleiro-1");

public sealed record PlayerStreakDto(int Current, int Best);

public sealed record UpdatePlayerRequest
{
    [MaxLength(40, ErrorMessage = "O nome de exibição pode ter no máximo 40 caracteres.")]
    public string? DisplayName { get; init; }

    [MaxLength(280, ErrorMessage = "A bio pode ter no máximo 280 caracteres.")]
    public string? Bio { get; init; }

    public ProgrammingLanguage? PreferredLanguage { get; init; }

    public int? MasterId { get; init; }
}

// ---------- Home: ofensiva, Tesouro e perfil ----------

public sealed record StreakCalendarDto(int Year, int Month, DateOnly Today, int Current, int Best, IReadOnlyList<DateOnly> ActiveDays,
    IReadOnlyList<DateOnly> RewardDays, DateOnly NextRewardDate, int RewardGold);

public sealed record LedgerItemDto(long Id, DateTime CreatedAt, Currency Currency, int Amount, LedgerReason Reason, string Description);

public sealed record LedgerPageDto(IReadOnlyList<LedgerItemDto> Items, int Page, int PageSize, int Total);

public sealed record ProfilePetDto(int ItemId, string Name, string? AssetUrl, bool Sad, DateTime LastCaredAt);

public sealed record HeadToHeadDto(int MyWins, int TheirWins);

// Perfil de um amigo (só para amizade aceita): o mesmo do meu perfil, mais presença, amizade e o placar dos amistosos.
public sealed record FriendProfileDto(
    PlayerProfileDto Profile,
    string? GuildName,
    DevMania.Application.Features.Social.FriendPresence Presence,
    string? Where,
    DateTime? LastSeenAt,
    DateTime FriendsSince,
    double? WinRate,
    HeadToHeadDto HeadToHead);

public sealed record PlayerProfileDto(
    Guid UserId,
    string DisplayName,
    string? Bio,
    string Skin,
    PlayerLeagueDto League,
    string? GuildTag,
    PlayerRatingsDto Ratings,
    int Wins,
    int Losses,
    int QuestsSolved,
    PlayerStreakDto Streak,
    MasterDto? Master,
    DateTime MasterSince,
    ProfilePetDto? Pet,
    DateTime CreatedAt);

// ---------- Configurações ----------

public sealed record PlayerSettingsDto(bool MentorTips, bool Invites, bool Events, bool PetCare);

public sealed record UpdatePlayerSettingsRequest
{
    public bool? MentorTips { get; init; }
    public bool? Invites { get; init; }
    public bool? Events { get; init; }
    public bool? PetCare { get; init; }
}

public sealed record DeleteAccountRequest
{
    [Required(ErrorMessage = "Digite o seu nome de usuário para confirmar.")]
    public string UserName { get; init; } = string.Empty;
}

// Relação de quem buscou com o jogador encontrado.
public enum PlayerRelation
{
    None,
    Friend,
    Outgoing,
    Incoming,
    Self
}

// Resultado da busca por @nome: o perfil público, a relação e, com convite pendente, o id da amizade (para aceitar).
public sealed record PlayerLookupDto(
    PlayerProfileDto Profile,
    string UserName,
    string? GuildName,
    PlayerRelation Relation,
    Guid? FriendshipId);
