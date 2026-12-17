using DevMania.Domain.Enums;

namespace DevMania.Application.Dtos;

/// <summary>Faixa da tabela do grupo: sobe, fica ou desce no fim da semana (seção 5.4).</summary>
public enum LeagueZone
{
    Promotion,
    Stay,
    Relegation
}

/// <summary>Uma linha do ranking. <see cref="OverallRating"/> vem nulo nas ligas da base, onde o rating é oculto.</summary>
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

/// <summary>
/// Tela de ligas: a semana, o progresso do jogador e o ranking do grupo dele. Até a 5ª partida
/// da semana o jogador ainda não tem grupo (<see cref="InGroup"/> falso) e a lista vem vazia.
/// </summary>
/// <param name="WaitingForWeekClose">Já tem as 5 partidas, mas a semana anterior ainda está sendo fechada.</param>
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

/// <summary>Um jogador do Cristal no ranking global, ordenado pelo rating geral atual.</summary>
/// <param name="Position">Posição entre quem já cumpriu as 5 partidas; nula para os demais.</param>
/// <param name="Ranked">Já cumpriu as 5 partidas e entra no corte das 100 vagas.</param>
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

/// <summary>Bits de uma partida ranqueada, para o pop-up do duelo.</summary>
/// <param name="Counted">Falso depois das 20 partidas da semana que somam bits.</param>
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

/// <summary>O que o fechamento fez: as semanas fechadas e quantos entraram em grupos na semana atual.</summary>
public sealed record WeeklyCloseReportDto(
    IReadOnlyList<ClosedWeekDto> ClosedWeeks,
    int CurrentWeekId,
    DateTime CurrentWeekStartsAt,
    DateTime CurrentWeekEndsAt,
    int PlacedInGroups);
