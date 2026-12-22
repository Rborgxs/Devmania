using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Entities;

public class PlayerModeRating
{
    private PlayerModeRating()
    {
    }

    public Guid UserId { get; private set; }
    public GameMode Mode { get; private set; }
    public int Rating { get; private set; }
    public int MatchesPlayed { get; private set; }
    public DateTime? LastPlayedAt { get; private set; }
    public int InactivityBoostLeft { get; private set; }

    public static IEnumerable<PlayerModeRating> CreateInitial(Guid userId) =>
        Enum.GetValues<GameMode>().Select(mode => new PlayerModeRating
        {
            UserId = userId,
            Mode = mode,
            Rating = EloCalculator.InitialRating
        });

    public const int MaxForcedRating = 3000;

    // Só para contas de teste (Development): põe o rating direto, sem jogar. Não mexe nas partidas jogadas (K continua).
    public void ForceRating(int rating)
    {
        if (rating is < 0 or > MaxForcedRating)
        {
            throw new ArgumentOutOfRangeException(nameof(rating), $"O rating vai de 0 a {MaxForcedRating}.");
        }

        Rating = rating;
    }

    public int ApplyRankedResult(int opponentRating, bool won, DateTime nowUtc)
    {
        var days = LastPlayedAt is null ? (int?)null : (int)(nowUtc - LastPlayedAt.Value).TotalDays;
        var decision = KFactorPolicy.Decide(MatchesPlayed, days, InactivityBoostLeft);
        var delta = EloCalculator.Delta(Rating, opponentRating, decision.K, won);

        var before = Rating;
        Rating = EloCalculator.Apply(Rating, delta);
        MatchesPlayed++;
        LastPlayedAt = nowUtc;
        InactivityBoostLeft = decision.InactivityBoostLeftAfter;
        return Rating - before;
    }
}
