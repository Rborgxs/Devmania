using DevMania.Domain.Academy;
using DevMania.Domain.Common;
using DevMania.Domain.Enums;

namespace DevMania.Domain.Tests.Rules;

public class TrainingRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(Difficulty.Easy, 1, 12)]
    [InlineData(Difficulty.Medium, 3, 60)]
    [InlineData(Difficulty.Hard, 5, 175)]
    public void Price_IsPerQuestion(Difficulty difficulty, int count, int expected) =>
        Assert.Equal(expected, TrainingRules.Price(difficulty, count));

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(6)]
    public void SessionsHave1_3Or5Questions(int count) =>
        Assert.Equal("invalid_count", Assert.Throws<DomainException>(() => TrainingRules.Price(Difficulty.Easy, count)).Code);

    [Fact]
    public void Pick_PrefersProblemsNotSolvedThisWeek()
    {
        var picked = TrainingRules.Pick([1, 2, 3, 4, 5], new HashSet<int> { 1, 2 }, 3, () => 0.5);
        Assert.Equal(3, picked.Count);
        Assert.All(picked, id => Assert.Contains(id, new[] { 3, 4, 5 }));
    }

    [Fact]
    public void Pick_RepeatsOnlyWhenNewProblemsRunOut_NeverTheSameTwice()
    {
        var picked = TrainingRules.Pick([1, 2, 3], new HashSet<int> { 1, 2 }, 3, () => 0.1);
        Assert.Equal(3, picked[0]);
        Assert.Equal(3, picked.Distinct().Count());
    }

    [Fact]
    public void Pick_FailsWithoutEnoughProblems() =>
        Assert.Equal("not_enough_problems",
            Assert.Throws<DomainException>(() => TrainingRules.Pick([1, 2], new HashSet<int>(), 3, () => 0)).Code);

    [Fact]
    public void Session_NeverRepeatsAProblem() =>
        Assert.Equal("duplicate_problem", Assert.Throws<DomainException>(() =>
            TrainingSession.Start(Guid.NewGuid(), Topic.Arrays, Difficulty.Easy, [7, 7, 8], 36, false, Now)).Code);

    [Fact]
    public void Session_FinishesWhenTheLastQuestionIsSolved_AndCountsEachOnce()
    {
        var session = TrainingSession.Start(Guid.NewGuid(), Topic.Arrays, Difficulty.Easy, [7, 8, 9], 36, false, Now);

        Assert.True(session.Solve(1, Now));
        Assert.False(session.Solve(1, Now));
        Assert.True(session.Solve(2, Now));
        Assert.False(session.IsFinished);
        Assert.True(session.Solve(3, Now.AddMinutes(5)));

        Assert.True(session.IsFinished);
        Assert.Equal(Now.AddMinutes(5), session.FinishedAt);
        Assert.Equal("item_not_found", Assert.Throws<DomainException>(() => session.Item(4)).Code);
    }
}
