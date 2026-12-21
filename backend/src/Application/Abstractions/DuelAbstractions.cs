using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Abstractions;

public sealed record DuelProblemCandidate(int Id, League League);

public interface IDuelProblemRepository
{
    Task<IReadOnlyList<DuelProblemCandidate>> GetRankedCandidatesAsync(Difficulty difficulty, CancellationToken cancellationToken);

    Task<DuelProblem?> GetWithTestsAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<DuelProblem>> ListAsync(ReviewStatus? status, League? league, Difficulty? difficulty, CancellationToken cancellationToken);

    Task<int> NextIdAsync(CancellationToken cancellationToken);

    void Add(DuelProblem problem);

    Task<IReadOnlyList<PlacementChallenge>> GetPlacementChallengesAsync(CancellationToken cancellationToken);
}

public interface IMatchRepository
{
    void Add(Match match);

    Task<Match?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Match>> GetInProgressAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<Match>> GetHistoryAsync(Guid userId, int take, CancellationToken cancellationToken);
}

public interface IRecentChallengeRepository
{
    Task<IReadOnlyList<int>> GetRecentProblemIdsAsync(IEnumerable<Guid> userIds, int perUser, CancellationToken cancellationToken,
        GameMode mode = GameMode.Fit);

    Task RecordAsync(Guid userId, IReadOnlyList<int> problemIds, DateTime seenAt, int keep, CancellationToken cancellationToken,
        GameMode mode = GameMode.Fit);
}

public interface IFixRepository
{
    Task<IReadOnlyList<DuelProblemCandidate>> GetCandidatesAsync(Difficulty difficulty, CancellationToken cancellationToken);

    Task<FixProject?> GetProjectAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<(int ProjectId, Difficulty Difficulty, int Variants)>> GetStockAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<int>> GetVariantIdsAsync(int projectId, CancellationToken cancellationToken);

    Task<FixVariant?> GetVariantAsync(int id, CancellationToken cancellationToken);

    void Add(FixVariant variant);
}

public interface IPlayerReportRepository
{
    void Add(PlayerReport report);
}

public interface IAdminPolicy
{
    bool IsAdmin(string? email);
}

public interface IDuelNotifier
{
    Task ToMatchAsync(Guid matchId, string eventName, object payload);
    Task ToPlayerAsync(Guid userId, string eventName, object payload);
}

public interface IMatchmakingNotifier
{
    Task ToPlayerAsync(Guid userId, string eventName, object payload);
}

public interface IValidationScheduler
{
    void Schedule(Guid matchId, Func<Task> drain);
}

// Quem precisa saber do fim de uma partida, na mesma transação do fechamento (a chave do torneio).
public interface IMatchFinishedListener
{
    Task MatchFinishedAsync(Match match, Guid? winnerId, DateTime nowUtc, CancellationToken cancellationToken);
}
