using DevMania.Domain.Rules;

namespace DevMania.Domain.Entities;

public class PlayerStreak
{
    private PlayerStreak()
    {
    }

    public Guid UserId { get; private set; }
    public int Current { get; private set; }
    public int Best { get; private set; }
    public DateOnly? LastActiveDate { get; private set; }

    public static PlayerStreak Start(Guid userId) => new() { UserId = userId };

    // Devolve true quando o dia de hoje completa um múltiplo de 7 (recompensa).
    public bool RecordActivity(DateOnly today)
    {
        var previous = Current;
        Current = StreakRules.Advance(Current, LastActiveDate, today);
        LastActiveDate = today;
        Best = Math.Max(Best, Current);
        return StreakRules.EarnsReward(previous, Current);
    }

    public int CurrentOn(DateOnly today) => StreakRules.Visible(Current, LastActiveDate, today);
}
