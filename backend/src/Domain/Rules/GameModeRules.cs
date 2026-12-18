using DevMania.Domain.Enums;

namespace DevMania.Domain.Rules;

public static class GameModeRules
{
    public static decimal BitsMultiplier(GameMode mode) => mode switch
    {
        GameMode.Fit => 1.0m,
        GameMode.Fix => 1.2m,
        GameMode.Style => 1.1m,
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Modo desconhecido.")
    };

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
