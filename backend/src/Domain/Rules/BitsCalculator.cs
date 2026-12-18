using DevMania.Domain.Enums;

namespace DevMania.Domain.Rules;

/// <summary>
/// Bits de uma partida ranqueada (seção 5.4): vitória 100, +25 na vitória por 2 a 0,
/// derrota 0, +10 na derrota com uma rodada vencida, multiplicado pelo fator do modo.
/// Só as 20 primeiras partidas da semana contam, e as ligas do topo não usam bits.
/// </summary>
/// <remarks>
/// O resultado é decimal porque o Style (×1.1) gera meio bit em uma vitória por 2 a 0
/// (125 × 1,1 = 137,5) e o documento não define arredondamento.
/// </remarks>
public static class BitsCalculator
{
    public const int WinBits = 100;
    public const int CleanSweepBonus = 25;
    public const int LossWithRoundBonus = 10;
    public const int MatchesCountedPerWeek = 20;

    /// <param name="roundsWon">Rodadas vencidas pelo jogador nesta partida.</param>
    /// <param name="roundsLost">Rodadas vencidas pelo adversário.</param>
    /// <param name="matchesAlreadyCountedThisWeek">Partidas que já somaram bits nesta semana.</param>
    public static decimal ForMatch(GameMode mode, League league, bool won, int roundsWon, int roundsLost, int matchesAlreadyCountedThisWeek)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(roundsWon);
        ArgumentOutOfRangeException.ThrowIfNegative(roundsLost);
        ArgumentOutOfRangeException.ThrowIfNegative(matchesAlreadyCountedThisWeek);

        if (LeagueRules.Tier(league) == LeagueTier.Top || matchesAlreadyCountedThisWeek >= MatchesCountedPerWeek)
        {
            return 0m;
        }

        int baseBits;
        if (won)
        {
            baseBits = WinBits + (roundsWon == 2 && roundsLost == 0 ? CleanSweepBonus : 0);
        }
        else
        {
            baseBits = roundsWon >= 1 ? LossWithRoundBonus : 0;
        }

        return baseBits * GameModeRules.BitsMultiplier(mode);
    }

    /// <summary>Indica se a partida ainda soma no placar semanal (as 20 primeiras).</summary>
    public static bool Counts(int matchesAlreadyCountedThisWeek) => matchesAlreadyCountedThisWeek < MatchesCountedPerWeek;
}
