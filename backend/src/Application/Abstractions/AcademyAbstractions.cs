using DevMania.Domain.Academy;
using DevMania.Domain.Enums;

namespace DevMania.Application.Abstractions;

public sealed record ProblemCount(Topic Topic, Difficulty Difficulty, int Count);

public interface IAcademyRepository
{
    Task<IReadOnlyList<ProblemCount>> GetProblemCountsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<int>> GetProblemIdsAsync(Topic topic, Difficulty difficulty, CancellationToken cancellationToken);

    // Com os testes.
    Task<IReadOnlyList<TrainingProblem>> GetProblemsAsync(IEnumerable<int> ids, CancellationToken cancellationToken);

    Task<IReadOnlySet<int>> GetSolvedSinceAsync(Guid userId, DateTime sinceUtc, CancellationToken cancellationToken);

    // Rastreada, com as questões.
    Task<TrainingSession?> GetSessionAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken);

    Task<IReadOnlyList<TrainingSession>> GetRecentSessionsAsync(Guid userId, int take, CancellationToken cancellationToken);

    void Add(TrainingSession session);
}
