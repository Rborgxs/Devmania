namespace DevMania.Application.Common;

/// <summary>
/// Relógio do jogo. O "dia" das quests segue o fuso de São Paulo (Apêndice A.1.9), mesmo com o
/// servidor em UTC. A semana começa no domingo (seção 3.4).
/// </summary>
public sealed class GameCalendar(TimeProvider timeProvider)
{
    public const string TimeZoneId = "America/Sao_Paulo";

    private static readonly TimeZoneInfo GameTimeZone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);

    public DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(UtcNow, GameTimeZone));

    /// <summary>Domingo da semana que contém <paramref name="date"/>.</summary>
    public static DateOnly WeekStart(DateOnly date) => date.AddDays(-(int)date.DayOfWeek);
}
