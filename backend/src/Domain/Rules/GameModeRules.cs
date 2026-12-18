using DevMania.Domain.Enums;

namespace DevMania.Domain.Rules;

/// <summary>Parâmetros fixos de cada modo de duelo (seções 1.2, 4 e 11.3).</summary>
public static class GameModeRules
{
    /// <summary>Multiplicador de bits: Fit 1.0, Fix 1.2, Style 1.1.</summary>
    public static decimal BitsMultiplier(GameMode mode) => mode switch
    {
        GameMode.Fit => 1.0m,
        GameMode.Fix => 1.2m,
        GameMode.Style => 1.1m,
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Modo desconhecido.")
    };

    /// <summary>Tempo da rodada em minutos. Fit e Fix: 10. Style depende da liga (seção 4.3).</summary>
    public static int RoundTimeMinutes(GameMode mode, League league) => mode switch
    {
        GameMode.Fit or GameMode.Fix => 10,
        GameMode.Style => league switch
        {
            League.Rubi => 12,
            League.Ametista => 15,
            League.Diamante => 20,
            League.Cristal => 25,
            _ => throw new ArgumentOutOfRangeException(nameof(league), league, "O Style só é liberado a partir de Rubi.")
        },
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Modo desconhecido.")
    };
}
