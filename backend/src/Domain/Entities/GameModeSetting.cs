using DevMania.Domain.Enums;

namespace DevMania.Domain.Entities;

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
