using DevMania.Domain.Common;
using DevMania.Domain.Enums;

namespace DevMania.Domain.Academy;

public static class TrainingRules
{
    public static readonly IReadOnlyList<int> AllowedCounts = [1, 3, 5];
    public const int FreeSessionCount = 1;
    public const int RecentDays = 7;

    public static int PricePerQuestion(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => 12,
        Difficulty.Medium => 20,
        Difficulty.Hard => 35,
        _ => throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, "Dificuldade desconhecida.")
    };

    public static int Price(Difficulty difficulty, int count)
    {
        EnsureCount(count);
        return PricePerQuestion(difficulty) * count;
    }

    public static void EnsureCount(int count)
    {
        if (!AllowedCounts.Contains(count))
        {
            throw new DomainException("A sessão tem 1, 3 ou 5 questões.", "invalid_count");
        }
    }

    // Sorteia sem repetir. Os problemas resolvidos nos últimos 7 dias só entram se faltar problema novo.
    public static IReadOnlyList<int> Pick(IReadOnlyList<int> available, IReadOnlySet<int> recentlySolved, int count, Func<double> random)
    {
        EnsureCount(count);
        if (available.Count < count)
        {
            throw new DomainException("Ainda não há problemas suficientes deste assunto e dificuldade para essa sessão.", "not_enough_problems");
        }

        var fresh = Shuffle(available.Where(id => !recentlySolved.Contains(id)), random);
        var repeated = Shuffle(available.Where(recentlySolved.Contains), random);
        return fresh.Concat(repeated).Take(count).ToList();
    }

    private static List<int> Shuffle(IEnumerable<int> ids, Func<double> random)
    {
        var list = ids.OrderBy(id => id).ToList();
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = (int)(random() * (i + 1));
            (list[i], list[j]) = (list[j], list[i]);
        }

        return list;
    }
}
