namespace DevMania.Application.Common;

public sealed class GameCalendar(TimeProvider timeProvider)
{
    public const string TimeZoneId = "America/Sao_Paulo";

    private static readonly TimeZoneInfo GameTimeZone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);

    public DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(UtcNow, GameTimeZone));

    public DateOnly GameDate(DateTime utc) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, GameTimeZone));

    public static DateOnly WeekStart(DateOnly date) => date.AddDays(-(int)date.DayOfWeek);

    public static (DateTime StartsAt, DateTime EndsAt) WeekBoundsUtc(DateTime utc)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), GameTimeZone);
        var start = WeekStart(DateOnly.FromDateTime(local));
        return (LocalMidnightToUtc(start), LocalMidnightToUtc(start.AddDays(7)));
    }

    // Uma hora do relógio de São Paulo, em UTC.
    public static DateTime LocalToUtc(DateOnly date, TimeOnly time)
    {
        var local = date.ToDateTime(time, DateTimeKind.Unspecified);
        while (GameTimeZone.IsInvalidTime(local))
        {
            local = local.AddHours(1);
        }

        return TimeZoneInfo.ConvertTimeToUtc(local, GameTimeZone);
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
