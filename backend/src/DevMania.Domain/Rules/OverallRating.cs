using DevMania.Domain.Enums;

namespace DevMania.Domain.Rules;

/// <summary>
/// Rating geral (seção 5.3): média dos ratings de Fit, Fix e Style, incluindo os modos ainda
/// bloqueados, que ficam em 500 até serem liberados.
/// </summary>
public static class OverallRating
{
    public static double Calculate(IReadOnlyDictionary<GameMode, int> ratingsByMode)
    {
        var modes = Enum.GetValues<GameMode>();
        return modes.Average(mode => ratingsByMode.TryGetValue(mode, out var rating) ? rating : EloCalculator.InitialRating);
    }

    public static double Calculate(int fit, int fix, int style) => (fit + fix + style) / 3.0;
}
