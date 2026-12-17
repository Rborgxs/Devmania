using DevMania.Domain.Common;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Entities;

/// <summary>Exemplo mostrado na descrição do problema.</summary>
public sealed record QuestExample(string Input, string Output, string? Explanation = null);

/// <summary>
/// Problema do banco da Prática (tabela QuestProblems). Separado dos problemas de duelo e de
/// treino. Um problema diário tem dificuldade; um semanal tem o nível do dia (1 a 7).
/// </summary>
public class QuestProblem
{
    private QuestProblem()
    {
    }

    public QuestProblem(int id, string title, string description, QuestKind kind, Difficulty? difficulty, int? weeklyLevel,
        IEnumerable<string> rules, IEnumerable<string> restrictions, IEnumerable<QuestExample> examples, ReviewStatus reviewStatus)
    {
        if (kind == QuestKind.Daily && (difficulty is null || weeklyLevel is not null))
        {
            throw new DomainException("Problema diário precisa de dificuldade e não tem nível semanal.", "invalid_problem");
        }

        if (kind == QuestKind.Weekly)
        {
            if (weeklyLevel is null || difficulty is not null)
            {
                throw new DomainException("Problema semanal precisa do nível do dia e não tem dificuldade.", "invalid_problem");
            }

            PracticeRewards.EnsureWeeklyLevel(weeklyLevel.Value);
        }

        Id = id;
        Title = title;
        Description = description;
        Kind = kind;
        Difficulty = difficulty;
        WeeklyLevel = weeklyLevel;
        Rules = rules.ToList();
        Restrictions = restrictions.ToList();
        Examples = examples.ToList();
        ReviewStatus = reviewStatus;
    }

    public int Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public QuestKind Kind { get; private set; }
    public Difficulty? Difficulty { get; private set; }
    public int? WeeklyLevel { get; private set; }
    public ReviewStatus ReviewStatus { get; private set; }
    public List<string> Rules { get; private set; } = [];
    public List<string> Restrictions { get; private set; } = [];
    public List<QuestExample> Examples { get; private set; } = [];

    public List<QuestProblemTest> Tests { get; private set; } = [];
    public List<QuestProblemStarter> Starters { get; private set; } = [];
    public List<QuestProblemHint> Hints { get; private set; } = [];

    public QuestProblemStarter StarterFor(ProgrammingLanguage language) =>
        Starters.SingleOrDefault(s => s.Language == language)
        ?? throw new DomainException("Este problema não está disponível nessa linguagem.", "language_not_available");
}

/// <summary>Teste do problema (tabela QuestProblemTests). Os ocultos nunca saem do servidor.</summary>
public class QuestProblemTest
{
    private QuestProblemTest()
    {
    }

    public QuestProblemTest(int id, int questProblemId, int order, string inputJson, string expectedJson, bool hidden)
    {
        Id = id;
        QuestProblemId = questProblemId;
        Order = order;
        InputJson = inputJson;
        ExpectedJson = expectedJson;
        Hidden = hidden;
    }

    public int Id { get; private set; }
    public int QuestProblemId { get; private set; }

    /// <summary>Número do teste mostrado ao jogador ("falhou no teste 3").</summary>
    public int Order { get; private set; }

    /// <summary>Lista JSON com os argumentos da função, por exemplo <c>["arthur","pendragon"]</c>.</summary>
    public string InputJson { get; private set; } = "[]";

    public string ExpectedJson { get; private set; } = "null";
    public bool Hidden { get; private set; }
}

/// <summary>Código inicial e nome da função em uma linguagem (tabela QuestProblemStarters, Apêndice A.3).</summary>
public class QuestProblemStarter
{
    private QuestProblemStarter()
    {
    }

    public QuestProblemStarter(int questProblemId, ProgrammingLanguage language, string functionName, string starterCode)
    {
        QuestProblemId = questProblemId;
        Language = language;
        FunctionName = functionName;
        StarterCode = starterCode;
    }

    public int QuestProblemId { get; private set; }
    public ProgrammingLanguage Language { get; private set; }

    /// <summary>Função chamada pelo harness. Em C#, é um método estático da classe <c>Solution</c>.</summary>
    public string FunctionName { get; private set; } = string.Empty;

    public string StarterCode { get; private set; } = string.Empty;
}

/// <summary>Dica pré-definida do problema, de 1 a 3 (tabela QuestProblemHints, Apêndice A.3).</summary>
public class QuestProblemHint
{
    private QuestProblemHint()
    {
    }

    public QuestProblemHint(int questProblemId, int order, string text)
    {
        if (order is < 1 or > PracticeRewards.MaxHintsPerQuest)
        {
            throw new ArgumentOutOfRangeException(nameof(order), order, "A ordem da dica vai de 1 a 3.");
        }

        QuestProblemId = questProblemId;
        Order = order;
        Text = text;
    }

    public int QuestProblemId { get; private set; }
    public int Order { get; private set; }
    public string Text { get; private set; } = string.Empty;
}
