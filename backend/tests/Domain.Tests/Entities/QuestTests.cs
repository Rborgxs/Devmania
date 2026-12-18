using DevMania.Domain.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Domain.Tests.Entities;

public class QuestTests
{
    private static readonly DateOnly Wednesday = new(2026, 12, 16);

    private static QuestProblem Daily(Difficulty difficulty) =>
        new(1, "Problema", "Descrição", QuestKind.Daily, difficulty, null, [], [], [], ReviewStatus.Approved);

    private static QuestProblem Weekly(int level) =>
        new(2, "Semanal", "Descrição", QuestKind.Weekly, null, level, [], [], [], ReviewStatus.Approved);

    [Theory]
    [InlineData(Difficulty.Easy, 1, 10, 3)]
    [InlineData(Difficulty.Medium, 2, 20, 5)]
    [InlineData(Difficulty.Hard, 3, 40, 10)]
    public void Daily_SlotGoldAndHintPrice(Difficulty difficulty, byte slot, int gold, int hint)
    {
        var quest = Quest.CreateDaily(Wednesday, Daily(difficulty));
        Assert.Equal(QuestKind.Daily, quest.Kind);
        Assert.Equal(slot, quest.Slot);
        Assert.Equal(gold, quest.GoldReward());
        Assert.Equal(hint, quest.HintPrice());
    }

    [Fact]
    public void Weekly_UsesLevelOfTheDay()
    {
        Assert.Equal(DayOfWeek.Wednesday, Wednesday.DayOfWeek);
        var quest = Quest.CreateWeekly(Wednesday, Weekly(4));

        Assert.Equal(4, quest.DayLevel);
        Assert.Equal(Quest.WeeklySlot, quest.Slot);
        Assert.Equal(40, quest.GoldReward());
        Assert.Equal(10, quest.HintPrice());
    }

    [Fact]
    public void Weekly_WithProblemOfAnotherLevel_Throws()
    {
        Assert.Throws<DomainException>(() => Quest.CreateWeekly(Wednesday, Weekly(5)));
    }

    [Fact]
    public void KindMismatch_Throws()
    {
        Assert.Throws<DomainException>(() => Quest.CreateDaily(Wednesday, Weekly(4)));
        Assert.Throws<DomainException>(() => Quest.CreateWeekly(Wednesday, Daily(Difficulty.Easy)));
    }

    [Fact]
    public void OnlyTodaysQuestIsPlayable()
    {
        var quest = Quest.CreateWeekly(Wednesday, Weekly(4));
        Assert.True(quest.IsPlayableOn(Wednesday));
        Assert.False(quest.IsPlayableOn(Wednesday.AddDays(1)));
        Assert.False(quest.IsPlayableOn(Wednesday.AddDays(-1)));
    }

    [Fact]
    public void ProblemValidation()
    {
        Assert.Throws<DomainException>(() =>
            new QuestProblem(1, "x", "y", QuestKind.Daily, null, null, [], [], [], ReviewStatus.Approved));
        Assert.Throws<DomainException>(() =>
            new QuestProblem(1, "x", "y", QuestKind.Weekly, Difficulty.Easy, 2, [], [], [], ReviewStatus.Approved));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new QuestProblem(1, "x", "y", QuestKind.Weekly, null, 8, [], [], [], ReviewStatus.Approved));
        Assert.Throws<ArgumentOutOfRangeException>(() => new QuestProblemHint(1, 4, "dica"));
    }

    [Fact]
    public void StarterFor_MissingLanguage_Throws()
    {
        var problem = Daily(Difficulty.Easy);
        problem.Starters.Add(new QuestProblemStarter(1, ProgrammingLanguage.JavaScript, "soma", "function soma(a, b) {}"));

        Assert.Equal("soma", problem.StarterFor(ProgrammingLanguage.JavaScript).FunctionName);
        Assert.Throws<DomainException>(() => problem.StarterFor(ProgrammingLanguage.Python));
    }
}
