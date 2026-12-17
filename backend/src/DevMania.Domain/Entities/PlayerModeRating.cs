using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Entities;

/// <summary>Rating de um jogador em um modo (tabela PlayerModeRatings, única por usuário e modo).</summary>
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

    /// <summary>Todo jogador novo começa com 500 em cada modo (seção 5.2).</summary>
    public static IEnumerable<PlayerModeRating> CreateInitial(Guid userId) =>
        Enum.GetValues<GameMode>().Select(mode => new PlayerModeRating
        {
            UserId = userId,
            Mode = mode,
            Rating = EloCalculator.InitialRating
        });

    /// <summary>Aplica o resultado de uma partida ranqueada e devolve a variação de rating.</summary>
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
