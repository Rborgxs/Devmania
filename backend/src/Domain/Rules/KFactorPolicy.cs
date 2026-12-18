namespace DevMania.Domain.Rules;

public readonly record struct KFactorDecision(int K, int InactivityBoostLeftAfter);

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
