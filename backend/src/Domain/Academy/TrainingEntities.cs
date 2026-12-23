using DevMania.Domain.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Domain.Academy;

// Banco de problemas da Academia, separado das quests e dos duelos. Só JavaScript.
public class TrainingProblem
{
    private TrainingProblem()
    {
    }

    public TrainingProblem(int id, Topic topic, Difficulty difficulty, string title, string description, string functionName,
        string starterCode, IEnumerable<QuestExample> examples, IEnumerable<string>? hints = null)
    {
        Id = id;
        Topic = topic;
        Difficulty = difficulty;
        Title = title;
        Description = description;
        FunctionName = functionName;
        StarterCode = starterCode;
        Examples = examples.ToList();
        Hints = hints?.ToList() ?? [];
    }

    public int Id { get; private set; }
    public Topic Topic { get; private set; }
    public Difficulty Difficulty { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string FunctionName { get; private set; } = string.Empty;
    public string StarterCode { get; private set; } = string.Empty;
    public List<QuestExample> Examples { get; private set; } = [];
    // As 3 orientações da ajuda do treino: 1) a função ou método, 2) a estrutura, 3) o esqueleto.
    public List<string> Hints { get; private set; } = [];

    public List<TrainingProblemTest> Tests { get; private set; } = [];
}

public class TrainingProblemTest
{
    private TrainingProblemTest()
    {
    }

    public TrainingProblemTest(int id, int trainingProblemId, int order, string inputJson, string expectedJson, bool hidden)
    {
        Id = id;
        TrainingProblemId = trainingProblemId;
        Order = order;
        InputJson = inputJson;
        ExpectedJson = expectedJson;
        Hidden = hidden;
    }

    public int Id { get; private set; }
    public int TrainingProblemId { get; private set; }
    public int Order { get; private set; }
    public string InputJson { get; private set; } = "[]";
    public string ExpectedJson { get; private set; } = "null";
    public bool Hidden { get; private set; }
}

public class TrainingSession
{
    private TrainingSession()
    {
    }

    public static TrainingSession Start(Guid userId, Topic topic, Difficulty difficulty, IReadOnlyList<int> problemIds, int paidGold,
        bool fromMentor, DateTime nowUtc)
    {
        TrainingRules.EnsureCount(problemIds.Count);
        if (problemIds.Distinct().Count() != problemIds.Count)
        {
            throw new DomainException("A sessão não repete problema.", "duplicate_problem");
        }

        var session = new TrainingSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Topic = topic,
            Difficulty = difficulty,
            QuestionCount = problemIds.Count,
            PaidGold = paidGold,
            FromMentor = fromMentor,
            StartedAt = nowUtc
        };
        session.Items = problemIds.Select((id, i) => new TrainingSessionItem(session.Id, i + 1, id)).ToList();
        return session;
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Topic Topic { get; private set; }
    public Difficulty Difficulty { get; private set; }
    public int QuestionCount { get; private set; }
    public int PaidGold { get; private set; }
    public bool FromMentor { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime? FinishedAt { get; private set; }
    // Saiu no meio: a sessão não conta (some do histórico e do desempenho); o ouro pago não volta.
    public DateTime? AbandonedAt { get; private set; }

    public List<TrainingSessionItem> Items { get; private set; } = [];

    public bool IsFinished => FinishedAt is not null;
    public bool IsAbandoned => AbandonedAt is not null;

    public void Abandon(DateTime nowUtc)
    {
        if (IsFinished)
        {
            throw new DomainException("Este treino já terminou.", "training_finished");
        }

        AbandonedAt ??= nowUtc;
    }

    public void EnsureOpen()
    {
        if (IsAbandoned)
        {
            throw new DomainException("Você saiu deste treino. Comece outro na Academia.", "training_abandoned");
        }
    }

    public TrainingSessionItem Item(int order) =>
        Items.SingleOrDefault(i => i.Order == order)
        ?? throw new DomainException("Questão não encontrada nesta sessão.", "item_not_found");

    // Marca a questão como resolvida; a última fecha a sessão.
    public bool Solve(int order, DateTime nowUtc)
    {
        EnsureOpen();
        var item = Item(order);
        if (item.SolvedAt is not null)
        {
            return false;
        }

        item.MarkSolved(nowUtc);
        if (Items.All(i => i.SolvedAt is not null))
        {
            FinishedAt = nowUtc;
        }

        return true;
    }
}

public class TrainingSessionItem
{
    private TrainingSessionItem()
    {
    }

    public TrainingSessionItem(Guid sessionId, int order, int trainingProblemId)
    {
        SessionId = sessionId;
        Order = order;
        TrainingProblemId = trainingProblemId;
    }

    public Guid SessionId { get; private set; }
    public int Order { get; private set; }
    public int TrainingProblemId { get; private set; }
    public DateTime? StartedAt { get; private set; }
    public DateTime? SolvedAt { get; private set; }
    public int Attempts { get; private set; }

    // O tempo de cada questão conta a partir do primeiro Rodar ou Verificar nela.
    public DateTime Begin(DateTime nowUtc) => StartedAt ??= nowUtc;

    public void CountAttempt() => Attempts++;

    internal void MarkSolved(DateTime nowUtc) => SolvedAt = nowUtc;
}
