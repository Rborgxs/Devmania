using DevMania.Domain.Common;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Entities;

/// <summary>
/// Quest de um dia (tabela Quests): as 3 diárias e o desafio semanal daquele dia, iguais para
/// todos os jogadores. <see cref="Slot"/> torna única a combinação (data, vaga):
/// 0 para o semanal e 1, 2, 3 para as diárias fácil, média e difícil.
/// </summary>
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

    /// <summary>
    /// Só a quest do dia atual pode ser jogada (Apêndice A.1.1). Vale para as diárias e para o
    /// desafio semanal.
    /// </summary>
    public bool IsPlayableOn(DateOnly today) => Date == today;
}
