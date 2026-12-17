using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Tests.Rules;

public class OverallRatingTests
{
    [Fact]
    public void NewPlayer_Is500()
    {
        Assert.Equal(500, OverallRating.Calculate(new Dictionary<GameMode, int>()));
    }

    [Fact]
    public void LockedModesCountAs500()
    {
        // Jogador de Pedra: só o Fit liberado, com 620. Fix e Style ainda valem 500.
        var ratings = new Dictionary<GameMode, int> { [GameMode.Fit] = 620 };
        Assert.Equal(540, OverallRating.Calculate(ratings));
    }

    [Fact]
    public void AverageOfThreeModes()
    {
        Assert.Equal((700 + 560 + 480) / 3.0, OverallRating.Calculate(700, 560, 480), precision: 10);
    }
}
