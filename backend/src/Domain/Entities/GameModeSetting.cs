using DevMania.Domain.Enums;

namespace DevMania.Domain.Entities;

/// <summary>
/// Parâmetros de cada modo (tabela GameModes, seção 11.3). O tempo do Style varia com a liga,
/// por isso fica nulo aqui e vem de <see cref="Rules.GameModeRules"/>.
/// </summary>
public class GameModeSetting
{
    private GameModeSetting()
    {
    }

    public GameModeSetting(GameMode mode, decimal bitsMultiplier, int? roundTimeMinutes)
    {
        Mode = mode;
        BitsMultiplier = bitsMultiplier;
        RoundTimeMinutes = roundTimeMinutes;
    }

    public GameMode Mode { get; private set; }
    public decimal BitsMultiplier { get; private set; }
    public int? RoundTimeMinutes { get; private set; }
}
