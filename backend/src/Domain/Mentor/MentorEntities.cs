using DevMania.Domain.Enums;

namespace DevMania.Domain.Mentor;

// Estatística de um jogador num assunto, recalculada pelo MentorStatsJob.
public class PlayerTopicStat
{
    private PlayerTopicStat()
    {
    }

    public PlayerTopicStat(Guid userId, Topic topic)
    {
        UserId = userId;
        Topic = topic;
    }

    public Guid UserId { get; private set; }
    public Topic Topic { get; private set; }
    public int Attempts { get; private set; }
    public int Successes { get; private set; }
    public long AvgDurationMs { get; private set; }
    public DateTime? LastPracticedAt { get; private set; }
    public int SyntaxErrors { get; private set; }
    public int RuntimeErrors { get; private set; }
    public int TimeoutErrors { get; private set; }
    public int WrongAnswers { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public double SuccessRate => Attempts == 0 ? 0 : (double)Successes / Attempts;

    public ErrorType TopError
    {
        get
        {
            var counts = new[]
            {
                (ErrorType.WrongAnswer, WrongAnswers),
                (ErrorType.Timeout, TimeoutErrors),
                (ErrorType.Runtime, RuntimeErrors),
                (ErrorType.Syntax, SyntaxErrors)
            };
            var top = counts.MaxBy(c => c.Item2);
            return top.Item2 == 0 ? ErrorType.None : top.Item1;
        }
    }

    public void Apply(TopicAggregate aggregate, DateTime nowUtc)
    {
        Attempts = aggregate.Attempts;
        Successes = aggregate.Successes;
        AvgDurationMs = aggregate.AvgDurationMs;
        LastPracticedAt = aggregate.LastPracticedAt;
        SyntaxErrors = aggregate.SyntaxErrors;
        RuntimeErrors = aggregate.RuntimeErrors;
        TimeoutErrors = aggregate.TimeoutErrors;
        WrongAnswers = aggregate.WrongAnswers;
        UpdatedAt = nowUtc;
    }
}

// Recomendação do dia, gravada pelo MentorAdviceJob (ou na primeira leitura do dia).
public class MentorRecommendation
{
    public const int TextMaxLength = 500;

    private MentorRecommendation()
    {
    }

    public MentorRecommendation(Guid userId, DateOnly date, int order, AdviceKind kind, Topic? topic, string text, string? link, DateTime createdAt)
    {
        UserId = userId;
        Date = date;
        Order = order;
        Kind = kind;
        Topic = topic;
        Text = text.Length > TextMaxLength ? text[..TextMaxLength] : text;
        Link = link;
        CreatedAt = createdAt;
    }

    public Guid UserId { get; private set; }
    public DateOnly Date { get; private set; }
    public int Order { get; private set; }
    public AdviceKind Kind { get; private set; }
    public Topic? Topic { get; private set; }
    public string Text { get; private set; } = string.Empty;
    public string? Link { get; private set; }
    public DateTime CreatedAt { get; private set; }
}

// Marcos do mestre por jogador: último cálculo das estatísticas e último lembrete de inatividade.
public class MentorState
{
    private MentorState()
    {
    }

    public MentorState(Guid userId) => UserId = userId;

    public Guid UserId { get; private set; }
    public DateTime? StatsComputedAt { get; private set; }
    public DateTime? LastReminderAt { get; private set; }

    public void StatsComputed(DateTime nowUtc) => StatsComputedAt = nowUtc;

    public void Reminded(DateTime nowUtc) => LastReminderAt = nowUtc;
}

// Treino grátis "pela conta do mestre": nasce numa quest diária resolvida rápido e paga uma sessão de 1 questão.
public class FreeTrainingCredit
{
    private FreeTrainingCredit()
    {
    }

    public FreeTrainingCredit(Guid userId, int questId, Difficulty difficulty, DateTime createdAt)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        QuestId = questId;
        Difficulty = difficulty;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public int QuestId { get; private set; }
    public Difficulty Difficulty { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UsedAt { get; private set; }
    public Guid? SessionId { get; private set; }

    public bool IsUsed => UsedAt is not null;

    public void Use(Guid sessionId, DateTime nowUtc)
    {
        if (IsUsed)
        {
            throw new Common.DomainException("Este treino grátis já foi usado.", "free_training_used");
        }

        UsedAt = nowUtc;
        SessionId = sessionId;
    }
}
