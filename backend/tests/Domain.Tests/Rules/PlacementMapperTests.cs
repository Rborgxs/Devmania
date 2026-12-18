using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Tests.Rules;

public class PlacementMapperTests
{
    [Theory]
    [InlineData(Difficulty.Easy, 25)]
    [InlineData(Difficulty.Medium, 50)]
    [InlineData(Difficulty.Hard, 100)]
    public void PointsFor_EachDifficulty(Difficulty difficulty, int points)
    {
        Assert.Equal(points, PlacementMapper.PointsFor(difficulty));
    }

    // Tabela completa da colocação.
    public static TheoryData<Difficulty[], int, League, int> DocumentTable => new()
    {
        { [], 0, League.Madeira, 4 },
        { [Difficulty.Easy], 25, League.Madeira, 3 },
        { [Difficulty.Medium], 50, League.Madeira, 2 },
        { [Difficulty.Easy, Difficulty.Medium], 75, League.Madeira, 1 },
        { [Difficulty.Hard], 100, League.Pedra, 4 },
        { [Difficulty.Easy, Difficulty.Hard], 125, League.Pedra, 4 },
        { [Difficulty.Medium, Difficulty.Hard], 150, League.Pedra, 3 },
        { [Difficulty.Easy, Difficulty.Medium, Difficulty.Hard], 175, League.Pedra, 3 },
    };

    [Theory]
    [MemberData(nameof(DocumentTable))]
    public void SolvedChallenges_MapToInitialDivision(Difficulty[] solved, int points, League league, int division)
    {
        Assert.Equal(points, PlacementMapper.TotalPoints(solved));
        Assert.Equal((league, division), PlacementMapper.InitialDivision(points));
    }

    [Theory]
    [InlineData(-25)]
    [InlineData(200)]
    public void InitialDivision_OutOfRange_Throws(int points)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PlacementMapper.InitialDivision(points));
    }

    [Fact]
    public void TotalPoints_SameChallengeTwice_Throws()
    {
        Assert.Throws<ArgumentException>(() => PlacementMapper.TotalPoints([Difficulty.Hard, Difficulty.Hard]));
    }
}
