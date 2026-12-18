using DevMania.Domain.Enums;

namespace DevMania.Domain.Duels;

public abstract record DuelEvent;

public sealed record ProblemNeeded(int Round, Difficulty Difficulty, ProblemChangeReason Reason) : DuelEvent;

public enum ProblemChangeReason
{
    NewRound,
    TimeUp,
    Skipped
}

public sealed record RoundStarted(int Round, int ProblemId, Difficulty Difficulty, DateTime StartedAt, DateTime Deadline, ProblemChangeReason Reason) : DuelEvent;

public sealed record ValidationQueued(Guid PlayerId, int Position) : DuelEvent;

public sealed record ValidationStarted(Guid PlayerId) : DuelEvent;

public sealed record ValidationFailed(Guid PlayerId) : DuelEvent;

public sealed record FixProgressChanged(Guid PlayerId, int Solved, int Total) : DuelEvent;

public sealed record StyleSubmission(Guid PlayerId, string Html, DateTime SubmittedAt);

public sealed record StyleSubmitted(Guid PlayerId, DateTime At) : DuelEvent;

public sealed record StyleEvaluationNeeded(int Round, int RoundToken, IReadOnlyList<StyleSubmission> Submissions) : DuelEvent;

public sealed record StyleScored(int Round, IReadOnlyDictionary<Guid, int> Scores) : DuelEvent;

public sealed record ValidationDiscarded(Guid PlayerId) : DuelEvent;

public sealed record RoundWon(int Round, Guid WinnerId, IReadOnlyDictionary<Guid, int> Score) : DuelEvent;

public sealed record RoundUnsolved(int Round) : DuelEvent;

public sealed record BotFinished(int Round) : DuelEvent;

public sealed record SkipRequested(Guid RequestedBy, DateTime ExpiresAt) : DuelEvent;

public sealed record SkipAnswered(Guid RequestedBy, bool Accepted) : DuelEvent;

public sealed record SkipExpired(Guid RequestedBy) : DuelEvent;

public sealed record PlayerDisconnected(Guid PlayerId, DateTime GraceUntil) : DuelEvent;

public sealed record PlayerReconnected(Guid PlayerId) : DuelEvent;

public sealed record MatchFinished(DuelOutcome Outcome) : DuelEvent;

public sealed record DuelOutcome(
    MatchEndReason Reason,
    Guid? WinnerId,
    Guid? LoserId,
    int EndedInRound,
    IReadOnlyDictionary<Guid, int> Score,
    IReadOnlyList<Difficulty> SolvedDifficulties);
