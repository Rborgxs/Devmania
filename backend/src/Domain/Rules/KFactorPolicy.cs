namespace DevMania.Domain.Rules;

/// <summary>K escolhido para uma partida e quantas partidas de retorno sobram depois dela.</summary>
public readonly record struct KFactorDecision(int K, int InactivityBoostLeftAfter);

/// <summary>
/// Escolha do K da seção 5.3, verificada nesta ordem:
/// 1. partidas jogadas ≤ 3 → 100 (colocação);
/// 2. partidas jogadas ≤ 15 → 40 (calibragem);
/// 3. 14 dias ou mais sem jogar → 32, pelas próximas 5 partidas (retorno de inatividade);
/// 4. caso contrário → 16.
/// "Partidas jogadas" conta as ranqueadas daquele modo, incluindo a que está sendo calculada:
/// assim as 3 primeiras partidas ranqueadas do modo usam K = 100, como diz o documento.
/// </summary>
public static class KFactorPolicy
{
    public const int PlacementK = 100;
    public const int CalibrationK = 40;
    public const int ReturningK = 32;
    public const int StableK = 16;

    public const int PlacementMatches = 3;
    public const int CalibrationMatches = 15;
    public const int InactivityDays = 14;
    public const int ReturningMatches = 5;

    /// <param name="rankedMatchesPlayedBefore">Partidas ranqueadas do modo já concluídas antes desta.</param>
    /// <param name="daysSinceLastPlayed">Dias desde a última partida do modo; nulo se nunca jogou.</param>
    /// <param name="inactivityBoostLeft">Partidas de retorno que ainda restam (campo InactivityBoostLeft).</param>
    public static KFactorDecision Decide(int rankedMatchesPlayedBefore, int? daysSinceLastPlayed, int inactivityBoostLeft)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(rankedMatchesPlayedBefore);
        ArgumentOutOfRangeException.ThrowIfNegative(inactivityBoostLeft);

        var matchNumber = rankedMatchesPlayedBefore + 1;

        if (matchNumber <= PlacementMatches)
        {
            return new KFactorDecision(PlacementK, inactivityBoostLeft);
        }

        if (matchNumber <= CalibrationMatches)
        {
            return new KFactorDecision(CalibrationK, inactivityBoostLeft);
        }

        var boostLeft = daysSinceLastPlayed >= InactivityDays ? ReturningMatches : inactivityBoostLeft;
        if (boostLeft > 0)
        {
            return new KFactorDecision(ReturningK, boostLeft - 1);
        }

        return new KFactorDecision(StableK, 0);
    }
}
