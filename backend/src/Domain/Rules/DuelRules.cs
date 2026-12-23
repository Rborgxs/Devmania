using DevMania.Domain.Enums;

namespace DevMania.Domain.Rules;

public readonly record struct DuelPlayerOutcome(bool AffectsRating, bool Won, int Gold);

public static class DuelRules
{
    public const int RoundsToWin = 2;
    public const int MaxRounds = 3;
    // Style: uma rodada decide. Empate de nota leva a uma segunda rodada (e, se empatar de novo, a uma terceira).
    public const int StyleRoundsToWin = 1;

    public static int RoundsToWinFor(GameMode mode) => mode == GameMode.Style ? StyleRoundsToWin : RoundsToWin;
    public const int MaxSkipsPerPlayer = 2;
    public const int RecentChallengesKept = 3;
    public const int WinGold = 30;
    public const int LossGold = 10;
    public const int ChatMaxLength = 200;

    public static readonly TimeSpan RoundTime = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan SkipAvailableAfter = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan SkipAnswerTimeout = TimeSpan.FromSeconds(15);
    public static readonly TimeSpan ReconnectGrace = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan MatchmakingStep = TimeSpan.FromSeconds(30);

    public static League MatchLeague(int ratingA, int ratingB)
    {
        var average = (ratingA + ratingB) / 2.0;
        return average switch
        {
            < 550 => League.Madeira,
            < 650 => League.Pedra,
            < 750 => League.Safira,
            < 850 => League.Rubi,
            < 950 => League.Ametista,
            < 1050 => League.Diamante,
            _ => League.Cristal
        };
    }

    public static League MatchLeague(GameMode mode, int ratingA, int ratingB)
    {
        var byRating = MatchLeague(ratingA, ratingB);
        var floor = LeagueRules.UnlocksAt(mode);
        return byRating < floor ? floor : byRating;
    }

    public static TimeSpan RoundTimeFor(GameMode mode, League league) =>
        TimeSpan.FromMinutes(GameModeRules.RoundTimeMinutes(mode, league));

    public static Difficulty RoundDifficulty(League league, int round)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(round, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(round, MaxRounds);

        const Difficulty F = Difficulty.Easy, M = Difficulty.Medium, D = Difficulty.Hard;
        Difficulty[] plan = league switch
        {
            League.Madeira => [F, F, M],
            League.Pedra => [F, M, M],
            League.Safira => [F, M, D],
            League.Rubi => [M, M, D],
            League.Ametista => [M, D, D],
            League.Diamante => [D, D, D],
            League.Cristal => [D, D, D],
            _ => throw new ArgumentOutOfRangeException(nameof(league), league, "Liga desconhecida.")
        };
        return plan[round - 1];
    }

    public static int MatchmakingWindow(TimeSpan waited)
    {
        var step = Math.Max(0, (int)(waited.Ticks / MatchmakingStep.Ticks));
        return step switch
        {
            0 => 50,
            1 => 100,
            2 => 200,
            _ => 250 + (step - 3) * 50
        };
    }

    public static (DuelPlayerOutcome Winner, DuelPlayerOutcome Loser) RegularOutcome() =>
        (new DuelPlayerOutcome(true, true, WinGold), new DuelPlayerOutcome(true, false, LossGold));

    public static (DuelPlayerOutcome Winner, DuelPlayerOutcome Quitter) ForfeitOutcome(int roundNumber) =>
        roundNumber <= 1
            ? (new DuelPlayerOutcome(true, true, WinGold), new DuelPlayerOutcome(false, false, 0))
            : RegularOutcome();
}
