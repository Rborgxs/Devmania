using DevMania.Domain.Enums;

namespace DevMania.Domain.Rules;

public static class PracticeRewards
{
    public const int StartingGold = 50;
    public const int MaxHintsPerQuest = 3;
    public const decimal HintPriceRatio = 0.25m;
    public const double FreeTrainingChance = 0.5;
    public const int MinWeeklyLevel = 1;
    public const int MaxWeeklyLevel = 7;

    public static int DailyGold(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => 10,
        Difficulty.Medium => 20,
        Difficulty.Hard => 40,
        _ => throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, "Dificuldade desconhecida.")
    };

    public static int WeeklyGold(int dayLevel)
    {
        EnsureWeeklyLevel(dayLevel);
        return dayLevel * 10;
    }

    public static int WeeklyLevel(DayOfWeek day) => (int)day + 1;

    public static int HintPrice(int questGoldReward)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(questGoldReward);
        return (int)Math.Round(questGoldReward * HintPriceRatio, MidpointRounding.AwayFromZero);
    }

    public static TimeSpan FastThreshold(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => TimeSpan.FromMinutes(5),
        Difficulty.Medium => TimeSpan.FromMinutes(10),
        Difficulty.Hard => TimeSpan.FromMinutes(15),
        _ => throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, "Dificuldade desconhecida.")
    };

    public static bool GrantsFreeTraining(QuestKind kind, Difficulty? difficulty, TimeSpan duration, double randomValue)
    {
        if (kind != QuestKind.Daily || difficulty is null)
        {
            return false;
        }

        return duration <= FastThreshold(difficulty.Value) && randomValue < FreeTrainingChance;
    }

    public static void EnsureWeeklyLevel(int dayLevel)
    {
        if (dayLevel is < MinWeeklyLevel or > MaxWeeklyLevel)
        {
            throw new ArgumentOutOfRangeException(nameof(dayLevel), dayLevel, "O nível do desafio semanal vai de 1 a 7.");
        }
    }
}
