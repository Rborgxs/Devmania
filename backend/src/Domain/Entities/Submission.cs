using DevMania.Domain.Enums;

namespace DevMania.Domain.Entities;

public class Submission
{
    public const int MaxCodeLength = 50_000;

    private Submission()
    {
    }

    public Submission(Guid id, Guid userId, int? questId, SubmissionKind kind, string code, ProgrammingLanguage language,
        int passedTests, int totalTests, ErrorType errorType, long durationMs, DateTime createdAt, Guid? matchId = null, Topic? topic = null, int? trainingProblemId = null)
    {
        Id = id;
        UserId = userId;
        QuestId = questId;
        MatchId = matchId;
        Kind = kind;
        Code = code;
        Language = language;
        PassedTests = passedTests;
        TotalTests = totalTests;
        ErrorType = errorType;
        DurationMs = durationMs;
        CreatedAt = createdAt;
        Topic = topic;
        TrainingProblemId = trainingProblemId;
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public int? QuestId { get; private set; }

    public Guid? MatchId { get; private set; }

    // Treino da Academia.
    public int? TrainingProblemId { get; private set; }

    // Assunto do problema (Prática e Academia), para as estatísticas do mestre.
    public Topic? Topic { get; private set; }
    public SubmissionKind Kind { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public ProgrammingLanguage Language { get; private set; }
    public int PassedTests { get; private set; }
    public int TotalTests { get; private set; }
    public ErrorType ErrorType { get; private set; }

    public long DurationMs { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public bool AllPassed => TotalTests > 0 && PassedTests == TotalTests;
}
