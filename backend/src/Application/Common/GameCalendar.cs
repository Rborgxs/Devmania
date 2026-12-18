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

    public DateOnly GameDate(DateTime utc) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, GameTimeZone));

    /// <summary>Domingo da semana que contém <paramref name="date"/>.</summary>
    public static DateOnly WeekStart(DateOnly date) => date.AddDays(-(int)date.DayOfWeek);

    /// <summary>
    /// Semana da liga que contém <paramref name="utc"/>: de domingo 0h a domingo 0h no fuso de
    /// São Paulo, devolvida em UTC (seção 5.4).
    /// </summary>
    public static (DateTime StartsAt, DateTime EndsAt) WeekBoundsUtc(DateTime utc)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), GameTimeZone);
        var start = WeekStart(DateOnly.FromDateTime(local));
        return (LocalMidnightToUtc(start), LocalMidnightToUtc(start.AddDays(7)));
    }

    private static DateTime LocalMidnightToUtc(DateOnly date)
    {
        var midnight = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        // Com horário de verão, a meia-noite pode não existir (o relógio pulava de 0h para 1h).
        while (GameTimeZone.IsInvalidTime(midnight))
        {
            midnight = midnight.AddHours(1);
        }

        return TimeZoneInfo.ConvertTimeToUtc(midnight, GameTimeZone);
    }
}
