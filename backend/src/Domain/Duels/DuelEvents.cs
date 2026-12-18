using DevMania.Domain.Enums;

namespace DevMania.Domain.Duels;

/// <summary>Algo que aconteceu na partida; o serviço repassa aos jogadores pelo hub.</summary>
public abstract record DuelEvent;

/// <summary>
/// A partida precisa de um problema: rodada nova, tempo esgotado ou pulo aceito. O serviço escolhe
/// um problema da dificuldade pedida e chama <see cref="DuelMatch.StartRound"/>.
/// </summary>
public sealed record ProblemNeeded(int Round, Difficulty Difficulty, ProblemChangeReason Reason) : DuelEvent;

public enum ProblemChangeReason
{
    NewRound,
    TimeUp,
    Skipped
}

/// <summary>Rodada (ou troca de problema) começou, com o cronômetro cheio.</summary>
public sealed record RoundStarted(int Round, int ProblemId, Difficulty Difficulty, DateTime StartedAt, DateTime Deadline, ProblemChangeReason Reason) : DuelEvent;

/// <summary>O envio entrou na fila de validação da partida.</summary>
public sealed record ValidationQueued(Guid PlayerId, int Position) : DuelEvent;

/// <summary>O envio do jogador começou a ser testado.</summary>
public sealed record ValidationStarted(Guid PlayerId) : DuelEvent;

/// <summary>O envio falhou; a vez passa para o próximo da fila.</summary>
public sealed record ValidationFailed(Guid PlayerId) : DuelEvent;

/// <summary>Fix: progresso do jogador depois de um envio (bugs com todos os testes passando).</summary>
public sealed record FixProgressChanged(Guid PlayerId, int Solved, int Total) : DuelEvent;

/// <summary>Style: envio de um jogador na rodada.</summary>
public sealed record StyleSubmission(Guid PlayerId, string Html, DateTime SubmittedAt);

/// <summary>Style: o jogador entregou a tela.</summary>
public sealed record StyleSubmitted(Guid PlayerId, DateTime At) : DuelEvent;

/// <summary>
/// Style: hora de avaliar (os dois entregaram, ou o tempo acabou com pelo menos uma entrega). O
/// serviço renderiza cada envio, compara com a referência e chama
/// <see cref="DuelMatch.CompleteStyleEvaluation"/> com o mesmo <see cref="RoundToken"/>.
/// </summary>
public sealed record StyleEvaluationNeeded(int Round, int RoundToken, IReadOnlyList<StyleSubmission> Submissions) : DuelEvent;

/// <summary>Style: as notas da rodada (0 a 100 por jogador que entregou).</summary>
public sealed record StyleScored(int Round, IReadOnlyDictionary<Guid, int> Scores) : DuelEvent;

/// <summary>Envio descartado: a rodada acabou ou o problema mudou enquanto ele esperava.</summary>
public sealed record ValidationDiscarded(Guid PlayerId) : DuelEvent;

public sealed record RoundWon(int Round, Guid WinnerId, IReadOnlyDictionary<Guid, int> Score) : DuelEvent;

/// <summary>Colocação: a rodada terminou sem o jogador resolver (tempo esgotado).</summary>
public sealed record RoundUnsolved(int Round) : DuelEvent;

/// <summary>Colocação: o PlacementBot "resolveu" no tempo roteirizado (só ritmo, não tira pontos).</summary>
public sealed record BotFinished(int Round) : DuelEvent;

public sealed record SkipRequested(Guid RequestedBy, DateTime ExpiresAt) : DuelEvent;

public sealed record SkipAnswered(Guid RequestedBy, bool Accepted) : DuelEvent;

public sealed record SkipExpired(Guid RequestedBy) : DuelEvent;

public sealed record PlayerDisconnected(Guid PlayerId, DateTime GraceUntil) : DuelEvent;

public sealed record PlayerReconnected(Guid PlayerId) : DuelEvent;

public sealed record MatchFinished(DuelOutcome Outcome) : DuelEvent;

/// <summary>Desfecho da partida. Na colocação, <see cref="SolvedDifficulties"/> dá os pontos.</summary>
public sealed record DuelOutcome(
    MatchEndReason Reason,
    Guid? WinnerId,
    Guid? LoserId,
    int EndedInRound,
    IReadOnlyDictionary<Guid, int> Score,
    IReadOnlyList<Difficulty> SolvedDifficulties);
