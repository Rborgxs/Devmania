namespace DevMania.Domain.Entities;

/// <summary>
/// Momento em que o jogador abriu a quest (tabela QuestSessions, Apêndice A.3). O cronômetro
/// do "resolveu rápido" é medido a partir daqui, no servidor.
/// </summary>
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

/// <summary>Dica que o jogador comprou numa quest (tabela QuestHintUnlocks, Apêndice A.3).</summary>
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

/// <summary>Quest resolvida (tabela QuestCompletions). Existe no máximo uma por jogador e quest.</summary>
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

    /// <summary>Treino "pela conta do mestre" sorteado; o resgate chega com a Academia.</summary>
    public bool FreeTrainingGranted { get; private set; }
}
