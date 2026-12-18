using DevMania.Domain.Enums;

namespace DevMania.Domain.Rules;

/// <summary>
/// Ouro e regras da Prática: seções 3, 3.4 e 6.1, mais as decisões do Apêndice A.1
/// (preço da dica, ouro inicial e treino grátis só nas diárias).
/// </summary>
public static class PracticeRewards
{
    public const int StartingGold = 50;
    public const int MaxHintsPerQuest = 3;
    public const decimal HintPriceRatio = 0.25m;
    public const double FreeTrainingChance = 0.5;
    public const int MinWeeklyLevel = 1;
    public const int MaxWeeklyLevel = 7;

    /// <summary>Ouro da quest diária: fácil 10, média 20, difícil 40.</summary>
    public static int DailyGold(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => 10,
        Difficulty.Medium => 20,
        Difficulty.Hard => 40,
        _ => throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, "Dificuldade desconhecida.")
    };

    /// <summary>Ouro do desafio semanal: nível do dia × 10 (10 no domingo, 70 no sábado).</summary>
    public static int WeeklyGold(int dayLevel)
    {
        EnsureWeeklyLevel(dayLevel);
        return dayLevel * 10;
    }

    /// <summary>Nível do desafio semanal pelo dia: domingo 1 até sábado 7.</summary>
    public static int WeeklyLevel(DayOfWeek day) => (int)day + 1;

    /// <summary>Preço de cada dica: 25% da recompensa da quest, arredondando 0,5 para cima.</summary>
    public static int HintPrice(int questGoldReward)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(questGoldReward);
        return (int)Math.Round(questGoldReward * HintPriceRatio, MidpointRounding.AwayFromZero);
    }

    /// <summary>Limite de "rápido" da quest diária: fácil 5 min, médio 10, difícil 15 (inclusive).</summary>
    public static TimeSpan FastThreshold(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => TimeSpan.FromMinutes(5),
        Difficulty.Medium => TimeSpan.FromMinutes(10),
        Difficulty.Hard => TimeSpan.FromMinutes(15),
        _ => throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, "Dificuldade desconhecida.")
    };

    /// <summary>
    /// Sorteio do treino gratuito "pela conta do mestre": só em quest diária resolvida rápido,
    /// com 50% de chance. <paramref name="randomValue"/> é um número em [0, 1).
    /// </summary>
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
