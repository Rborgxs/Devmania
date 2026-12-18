using DevMania.Domain.Common;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Entities;

public class Quest
{
    public const byte WeeklySlot = 0;

    private Quest()
    {
    }

    public int Id { get; private set; }
    public QuestKind Kind { get; private set; }
    public DateOnly Date { get; private set; }
    public Difficulty? Difficulty { get; private set; }
    public int? DayLevel { get; private set; }
    public byte Slot { get; private set; }
    public int QuestProblemId { get; private set; }

    public QuestProblem? Problem { get; private set; }

    public static Quest CreateDaily(DateOnly date, QuestProblem problem)
    {
        if (problem.Kind != QuestKind.Daily || problem.Difficulty is null)
        {
            throw new DomainException("A quest diária precisa de um problema diário.", "invalid_problem");
        }

        return new Quest
        {
            Kind = QuestKind.Daily,
            Date = date,
            Difficulty = problem.Difficulty,
            Slot = (byte)problem.Difficulty.Value,
            QuestProblemId = problem.Id,
            Problem = problem
        };
    }

    public static Quest CreateWeekly(DateOnly date, QuestProblem problem)
    {
        var level = PracticeRewards.WeeklyLevel(date.DayOfWeek);
        if (problem.Kind != QuestKind.Weekly || problem.WeeklyLevel != level)
        {
            throw new DomainException($"O desafio semanal deste dia precisa de um problema de nível {level}.", "invalid_problem");
        }

        return new Quest
        {
            Kind = QuestKind.Weekly,
            Date = date,
            DayLevel = level,
            Slot = WeeklySlot,
            QuestProblemId = problem.Id,
            Problem = problem
        };
    }

    public int GoldReward() => Kind == QuestKind.Daily
        ? PracticeRewards.DailyGold(Difficulty!.Value)
        : PracticeRewards.WeeklyGold(DayLevel!.Value);

    public int HintPrice() => PracticeRewards.HintPrice(GoldReward());

    public bool IsPlayableOn(DateOnly today) => Date == today;
}
