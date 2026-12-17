using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Tests.Rules;

public class PracticeRewardsTests
{
    [Theory]
    [InlineData(Difficulty.Easy, 10, 3)]
    [InlineData(Difficulty.Medium, 20, 5)]
    [InlineData(Difficulty.Hard, 40, 10)]
    public void DailyGoldAndHintPrice(Difficulty difficulty, int gold, int hintPrice)
    {
        Assert.Equal(gold, PracticeRewards.DailyGold(difficulty));
        Assert.Equal(hintPrice, PracticeRewards.HintPrice(gold));
    }

    // Domingo nível 1 (10 de ouro) até sábado nível 7 (70); dica = arredondar(nível × 2,5).
    [Theory]
    [InlineData(DayOfWeek.Sunday, 1, 10, 3)]
    [InlineData(DayOfWeek.Monday, 2, 20, 5)]
    [InlineData(DayOfWeek.Tuesday, 3, 30, 8)]
    [InlineData(DayOfWeek.Wednesday, 4, 40, 10)]
    [InlineData(DayOfWeek.Thursday, 5, 50, 13)]
    [InlineData(DayOfWeek.Friday, 6, 60, 15)]
    [InlineData(DayOfWeek.Saturday, 7, 70, 18)]
    public void WeeklyLevelGoldAndHintPrice(DayOfWeek day, int level, int gold, int hintPrice)
    {
        Assert.Equal(level, PracticeRewards.WeeklyLevel(day));
        Assert.Equal(gold, PracticeRewards.WeeklyGold(level));
        Assert.Equal(hintPrice, PracticeRewards.HintPrice(gold));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    public void WeeklyGold_InvalidLevel_Throws(int level)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PracticeRewards.WeeklyGold(level));
    }

    [Theory]
    [InlineData(Difficulty.Easy, 5)]
    [InlineData(Difficulty.Medium, 10)]
    [InlineData(Difficulty.Hard, 15)]
    public void FastThreshold_IsInclusive(Difficulty difficulty, int minutes)
    {
        var limit = TimeSpan.FromMinutes(minutes);
        Assert.Equal(limit, PracticeRewards.FastThreshold(difficulty));
        Assert.True(PracticeRewards.GrantsFreeTraining(QuestKind.Daily, difficulty, limit, randomValue: 0.0));
        Assert.False(PracticeRewards.GrantsFreeTraining(QuestKind.Daily, difficulty, limit + TimeSpan.FromSeconds(1), randomValue: 0.0));
    }

    [Theory]
    [InlineData(0.0, true)]
    [InlineData(0.4999, true)]
    [InlineData(0.5, false)]
    [InlineData(0.99, false)]
    public void FreeTraining_HasFiftyPercentChance(double randomValue, bool granted)
    {
        Assert.Equal(granted, PracticeRewards.GrantsFreeTraining(QuestKind.Daily, Difficulty.Easy, TimeSpan.FromMinutes(2), randomValue));
    }

    [Fact]
    public void WeeklyChallenge_NeverGrantsFreeTraining()
    {
        Assert.False(PracticeRewards.GrantsFreeTraining(QuestKind.Weekly, null, TimeSpan.FromSeconds(10), randomValue: 0.0));
        Assert.False(PracticeRewards.GrantsFreeTraining(QuestKind.Weekly, Difficulty.Easy, TimeSpan.FromSeconds(10), randomValue: 0.0));
    }

    [Fact]
    public void FixedValues_FromDecisions()
    {
        Assert.Equal(50, PracticeRewards.StartingGold);
        Assert.Equal(3, PracticeRewards.MaxHintsPerQuest);
    }
}
