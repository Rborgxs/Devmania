using DevMania.Domain.Common;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Entities;

public sealed record QuestExample(string Input, string Output, string? Explanation = null);

public class QuestProblem
{
    private QuestProblem()
    {
    }

    public QuestProblem(int id, string title, string description, QuestKind kind, Difficulty? difficulty, int? weeklyLevel,
        IEnumerable<string> rules, IEnumerable<string> restrictions, IEnumerable<QuestExample> examples, ReviewStatus reviewStatus,
        Topic topic = Topic.Arrays)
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
        Topic = topic;
    }

    public int Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public QuestKind Kind { get; private set; }
    public Difficulty? Difficulty { get; private set; }
    public int? WeeklyLevel { get; private set; }
    public ReviewStatus ReviewStatus { get; private set; }

    // Assunto das estatísticas do mestre.
    public Topic Topic { get; private set; }
    public List<string> Rules { get; private set; } = [];
    public List<string> Restrictions { get; private set; } = [];
    public List<QuestExample> Examples { get; private set; } = [];

    public List<QuestProblemTest> Tests { get; private set; } = [];
    public List<QuestProblemStarter> Starters { get; private set; } = [];
    public List<QuestProblemHint> Hints { get; private set; } = [];

    // Desafio semanal em projeto: vários arquivos, só JavaScript. As diárias não têm arquivos.
    public List<QuestProblemFile> Files { get; private set; } = [];

    public bool IsProject => Files.Count > 0;

    public QuestProblemStarter StarterFor(ProgrammingLanguage language) =>
        Starters.SingleOrDefault(s => s.Language == language)
        ?? throw new DomainException("Este problema não está disponível nessa linguagem.", "language_not_available");
}

public class QuestProblemTest
{
    private QuestProblemTest()
    {
    }

    public QuestProblemTest(int id, int questProblemId, int order, string inputJson, string expectedJson, bool hidden, string? module = null)
    {
        Module = module;
        Id = id;
        QuestProblemId = questProblemId;
        Order = order;
        InputJson = inputJson;
        ExpectedJson = expectedJson;
        Hidden = hidden;
    }

    public int Id { get; private set; }
    public int QuestProblemId { get; private set; }

    public int Order { get; private set; }

    public string InputJson { get; private set; } = "[]";

    public string ExpectedJson { get; private set; } = "null";
    public bool Hidden { get; private set; }

    // No projeto, o arquivo que exporta a função testada.
    public string? Module { get; private set; }
}

public class QuestProblemFile
{
    public const int PathMax = 120;

    private QuestProblemFile()
    {
    }

    public QuestProblemFile(int questProblemId, string path, string content, bool editable)
    {
        QuestProblemId = questProblemId;
        Path = path;
        Content = content;
        Editable = editable;
    }

    public int QuestProblemId { get; private set; }
    public string Path { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;

    // Só os arquivos editáveis vêm do jogador; os outros são sempre os do servidor.
    public bool Editable { get; private set; }
}

// Curtida da quest, por problema (o mesmo problema volta em outros dias).
public class QuestProblemLike
{
    private QuestProblemLike()
    {
    }

    public QuestProblemLike(Guid userId, int questProblemId, DateTime createdAt)
    {
        UserId = userId;
        QuestProblemId = questProblemId;
        CreatedAt = createdAt;
    }

    public Guid UserId { get; private set; }
    public int QuestProblemId { get; private set; }
    public DateTime CreatedAt { get; private set; }
}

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

    public string FunctionName { get; private set; } = string.Empty;

    public string StarterCode { get; private set; } = string.Empty;
}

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
