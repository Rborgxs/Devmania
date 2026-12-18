using DevMania.Domain.Enums;

namespace DevMania.Application.Dtos;

public enum LeagueZone
{
    Promotion,
    Stay,
    Relegation
}

public sealed record LeagueStandingDto(
    int Position,
    Guid UserId,
    string DisplayName,
    string? AvatarUrl,
    decimal Bits,
    int MatchesCounted,
    double? OverallRating,
    LeagueZone Zone,
    bool IsYou);

public sealed record MyLeagueDto(
    League? League,
    int? Division,
    RankingMetric Metric,
    DateTime WeekStartsAt,
    DateTime WeekEndsAt,
    decimal Bits,
    int MatchesPlayed,
    int MatchesCounted,
    int MatchesCountedLimit,
    int MinimumMatches,
    bool InGroup,
    bool WaitingForWeekClose,
    int? Position,
    LeagueZone? Zone,
    int GroupSize,
    int PromotionCount,
    int RelegationCount,
    IReadOnlyList<LeagueStandingDto> Standings);

public sealed record GlobalStandingDto(
    int? Position,
    Guid UserId,
    string DisplayName,
    string? AvatarUrl,
    double OverallRating,
    int MatchesThisWeek,
    bool Ranked,
    bool IsYou);

public sealed record GlobalRankingDto(int Capacity, int MinimumMatches, DateTime WeekEndsAt, IReadOnlyList<GlobalStandingDto> Players);

public sealed record WeeklyMatchResult(decimal Bits, bool Counted)
{
    public static readonly WeeklyMatchResult None = new(0m, false);
}

// ---------- Virada da semana ----------

public sealed record ClosedWeekDto(
    int WeekId,
    DateTime StartsAt,
    DateTime EndsAt,
    int Groups,
    int Promoted,
    int Stayed,
    int Relegated,
    int NotRanked);

public sealed record WeeklyCloseReportDto(
    IReadOnlyList<ClosedWeekDto> ClosedWeeks,
    int CurrentWeekId,
    DateTime CurrentWeekStartsAt,
    DateTime CurrentWeekEndsAt,
    int PlacedInGroups);
