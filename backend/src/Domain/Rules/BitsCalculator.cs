using DevMania.Domain.Enums;

namespace DevMania.Domain.Rules;

public static class BitsCalculator
{
    public const int WinBits = 100;
    public const int CleanSweepBonus = 25;
    public const int LossWithRoundBonus = 10;
    public const int MatchesCountedPerWeek = 20;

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

    public static bool Counts(int matchesAlreadyCountedThisWeek) => matchesAlreadyCountedThisWeek < MatchesCountedPerWeek;
}
