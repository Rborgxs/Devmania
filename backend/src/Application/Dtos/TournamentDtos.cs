using DevMania.Domain.Enums;
using DevMania.Domain.Tournaments;

namespace DevMania.Application.Dtos;

public sealed record SeasonDto(string Key, string Theme, string Description, GameMode Mode);

public sealed record TournamentRoundDto(int Round, string Name, DateTime StartsAt, DateTime ReadyDeadline, DateTime EndsAt);

public sealed record TournamentPlayerDto(Guid UserId, string DisplayName, int? Seed, int? Rating);

public sealed record TournamentMatchDto(Guid Id, int Round, int Slot, TournamentPlayerDto? PlayerA, TournamentPlayerDto? PlayerB,
    bool ReadyA, bool ReadyB, Guid? MatchId, Guid? WinnerId, TournamentMatchResult Result, bool Rematch, DateTime ReadyDeadline);

public sealed record TournamentPrizeDto(Guid UserId, string DisplayName, int Place, int Amount);

public sealed record TournamentDto(
    Guid Id,
    DateOnly FridayDate,
    GameMode Mode,
    string SeasonKey,
    TournamentStatus Status,
    DateTime RegistrationClosesAt,
    int Entries,
    int Capacity,
    IReadOnlyList<TournamentRoundDto> Rounds,
    IReadOnlyList<TournamentPlayerDto> Players,
    IReadOnlyList<TournamentMatchDto> Matches,
    IReadOnlyList<TournamentPrizeDto> Prizes,
    bool IsRegistered,
    bool CanRegister,
    string? BlockedReason,
    Guid? MyMatchId);

public sealed record TournamentBoardDto(SeasonDto Season, TournamentDto? Live, TournamentDto? Upcoming, int FirstPrize, int SecondPrize,
    int SemifinalPrize);

public sealed record TournamentReadyDto(Guid TournamentMatchId, bool BothReady, Guid? MatchId);

public sealed record TournamentTickReportDto(int Created, int Started, int Cancelled, int Resolved, int Paid);
