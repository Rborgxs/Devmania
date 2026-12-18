namespace DevMania.Domain.Entities;

public class QuestSession
{
    private QuestSession()
    {
    }

    public QuestSession(Guid userId, int questId, DateTime startedAt)
    {
        UserId = userId;
        QuestId = questId;
        StartedAt = startedAt;
    }

    public Guid UserId { get; private set; }
    public int QuestId { get; private set; }
    public DateTime StartedAt { get; private set; }

    public TimeSpan Elapsed(DateTime nowUtc) => nowUtc > StartedAt ? nowUtc - StartedAt : TimeSpan.Zero;
}

public class QuestHintUnlock
{
    private QuestHintUnlock()
    {
    }

    public QuestHintUnlock(Guid userId, int questId, int hintOrder, int pricePaid, DateTime unlockedAt)
    {
        UserId = userId;
        QuestId = questId;
        HintOrder = hintOrder;
        PricePaid = pricePaid;
        UnlockedAt = unlockedAt;
    }

    public Guid UserId { get; private set; }
    public int QuestId { get; private set; }
    public int HintOrder { get; private set; }
    public int PricePaid { get; private set; }
    public DateTime UnlockedAt { get; private set; }
}

public class QuestCompletion
{
    private QuestCompletion()
    {
    }

    public QuestCompletion(Guid userId, int questId, DateTime completedAt, long durationMs, int hintsUsed, int goldEarned, bool freeTrainingGranted)
    {
        UserId = userId;
        QuestId = questId;
        CompletedAt = completedAt;
        DurationMs = durationMs;
        HintsUsed = hintsUsed;
        GoldEarned = goldEarned;
        FreeTrainingGranted = freeTrainingGranted;
    }

    public Guid UserId { get; private set; }
    public int QuestId { get; private set; }
    public DateTime CompletedAt { get; private set; }
    public long DurationMs { get; private set; }
    public int HintsUsed { get; private set; }
    public int GoldEarned { get; private set; }

    public bool FreeTrainingGranted { get; private set; }
}
