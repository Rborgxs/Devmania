namespace DevMania.Domain.Entities;

// Cronômetro da quest, autoridade do servidor: congela ao sair da quest e continua de onde parou ao voltar.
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
        ActiveSince = startedAt;
    }

    public Guid UserId { get; private set; }
    public int QuestId { get; private set; }
    public DateTime StartedAt { get; private set; }

    // Tempo já corrido até a última pausa.
    public long AccumulatedMs { get; private set; }

    // Desde quando o cronômetro está correndo; nulo quando congelado.
    public DateTime? ActiveSince { get; private set; }

    public bool Running => ActiveSince is not null;

    public TimeSpan Elapsed(DateTime nowUtc)
    {
        var running = ActiveSince is { } since && nowUtc > since ? nowUtc - since : TimeSpan.Zero;
        return TimeSpan.FromMilliseconds(AccumulatedMs) + running;
    }

    public void Pause(DateTime nowUtc)
    {
        if (ActiveSince is null)
        {
            return;
        }

        AccumulatedMs = (long)Elapsed(nowUtc).TotalMilliseconds;
        ActiveSince = null;
    }

    public void Resume(DateTime nowUtc) => ActiveSince ??= nowUtc;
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
