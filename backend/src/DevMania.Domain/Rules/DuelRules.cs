using DevMania.Domain.Enums;

namespace DevMania.Domain.Rules;

/// <summary>Resultado financeiro e de rating de um jogador ao fim da partida.</summary>
/// <param name="AffectsRating">Se o rating deste jogador muda (desistência na 1ª rodada não muda).</param>
/// <param name="Won">Resultado para o Elo: 1 se venceu, 0 se perdeu.</param>
public readonly record struct DuelPlayerOutcome(bool AffectsRating, bool Won, int Gold);

/// <summary>
/// Regras dos duelos (seções 4.1, 4.5 e 5.5) e as decisões do Apêndice A.6: liga da partida pela
/// média do rating, dificuldade das rodadas por liga, janelas do matchmaking e recompensas.
/// </summary>
public static class DuelRules
{
    public const int RoundsToWin = 2;
    public const int MaxRounds = 3;
    public const int MaxSkipsPerPlayer = 2;
    public const int RecentChallengesKept = 3;
    public const int WinGold = 30;
    public const int LossGold = 10;
    public const int ChatMaxLength = 200;

    public static readonly TimeSpan RoundTime = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan SkipAvailableAfter = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan SkipAnswerTimeout = TimeSpan.FromSeconds(15);
    public static readonly TimeSpan ReconnectGrace = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan MatchmakingStep = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Liga que define os problemas da partida, pela média do rating do modo dos dois jogadores:
    /// &lt; 550 Madeira, 550–649 Pedra, 650–749 Safira, 750–849 Rubi, 850–949 Ametista,
    /// 950–1049 Diamante, ≥ 1050 Cristal.
    /// </summary>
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

    /// <summary>
    /// Liga da partida de um modo (Apêndice A.9): a mesma regra pela média do rating, com piso na
    /// liga que libera o modo (Fix nunca abaixo de Safira, Style nunca abaixo de Rubi). Todo mundo
    /// começa com 500 em cada modo; sem o piso, o primeiro Fix e o primeiro Style seriam de Madeira.
    /// </summary>
    public static League MatchLeague(GameMode mode, int ratingA, int ratingB)
    {
        var byRating = MatchLeague(ratingA, ratingB);
        var floor = LeagueRules.UnlocksAt(mode);
        return byRating < floor ? floor : byRating;
    }

    /// <summary>Tempo de cada problema: 10 minutos no Fit e no Fix; no Style, pela liga da partida (seção 4.3).</summary>
    public static TimeSpan RoundTimeFor(GameMode mode, League league) =>
        TimeSpan.FromMinutes(GameModeRules.RoundTimeMinutes(mode, league));

    /// <summary>
    /// Dificuldade de cada rodada do MD3 pela liga da partida. As ligas altas jogam mais vezes no
    /// difícil, e a rodada 3 é sempre a mais difícil da partida.
    /// </summary>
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

    /// <summary>
    /// Janela de rating aceita no matchmaking depois de <paramref name="waited"/> na fila:
    /// ±50, ±100, ±200, ±250 e depois +50 a cada minuto, sem limite.
    /// </summary>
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

    /// <summary>Recompensa normal: vencedor 30 de ouro, perdedor 10, e os dois mudam de rating.</summary>
    public static (DuelPlayerOutcome Winner, DuelPlayerOutcome Loser) RegularOutcome() =>
        (new DuelPlayerOutcome(true, true, WinGold), new DuelPlayerOutcome(true, false, LossGold));

    /// <summary>
    /// Desistência ou queda sem volta (decisão do Apêndice A.6): na 1ª rodada o adversário vence
    /// normalmente e quem saiu não perde rating nem ganha ouro; da 2ª em diante é derrota normal.
    /// </summary>
    public static (DuelPlayerOutcome Winner, DuelPlayerOutcome Quitter) ForfeitOutcome(int roundNumber) =>
        roundNumber <= 1
            ? (new DuelPlayerOutcome(true, true, WinGold), new DuelPlayerOutcome(false, false, 0))
            : RegularOutcome();
}
