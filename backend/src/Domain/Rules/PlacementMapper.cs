using DevMania.Domain.Enums;

namespace DevMania.Domain.Rules;

/// <summary>
/// Colocação inicial (seção 5.2): três desafios valem 25, 50 e 100 pontos, e o total define a
/// divisão inicial, de Madeira 4 até Pedra 3 (o teto). O rating continua em 500.
/// </summary>
public static class PlacementMapper
{
    public const int MaxPoints = 175;

    public static int PointsFor(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => 25,
        Difficulty.Medium => 50,
        Difficulty.Hard => 100,
        _ => throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, "Dificuldade desconhecida.")
    };

    public static int TotalPoints(IEnumerable<Difficulty> solvedChallenges)
    {
        var solved = solvedChallenges.ToList();
        if (solved.Count != solved.Distinct().Count())
        {
            throw new ArgumentException("Cada desafio da colocação conta uma vez só.", nameof(solvedChallenges));
        }

        return solved.Sum(PointsFor);
    }

    public static (League League, int Division) InitialDivision(int points)
    {
        if (points is < 0 or > MaxPoints)
        {
            throw new ArgumentOutOfRangeException(nameof(points), points, $"A colocação vale de 0 a {MaxPoints} pontos.");
        }

        return points switch
        {
            >= 150 => (League.Pedra, 3),
            >= 100 => (League.Pedra, 4),
            >= 75 => (League.Madeira, 1),
            >= 50 => (League.Madeira, 2),
            >= 25 => (League.Madeira, 3),
            _ => (League.Madeira, 4)
        };
    }
}
