using DevMania.Domain.Enums;
using DevMania.Domain.Solutions;

namespace DevMania.Application.Abstractions;

public enum SolutionFilter
{
    Likes = 1,
    Used = 2,
    Mine = 3
}

public sealed record SolutionRow(QuestSolution Solution, int Likes, bool LikedByMe, int Comments, int Similar);

public sealed record SolutionStats(int Total, double AverageLines, int LargestGroup);

public interface ISolutionRepository
{
    Task<QuestSolution?> GetAsync(Guid userId, int questProblemId, ProgrammingLanguage language, CancellationToken cancellationToken);
    Task<QuestSolution?> GetByIdAsync(Guid solutionId, CancellationToken cancellationToken);
    Task<IReadOnlyList<QuestSolution>> GetMineAsync(Guid userId, int questProblemId, CancellationToken cancellationToken);
    void Add(QuestSolution solution);

    Task<(IReadOnlyList<SolutionRow> Items, int Total)> PageAsync(int questProblemId, ProgrammingLanguage? language, SolutionFilter filter,
        Guid userId, int page, int pageSize, CancellationToken cancellationToken);

    Task<int> CountSimilarAsync(int questProblemId, ProgrammingLanguage language, string hash, CancellationToken cancellationToken);
    Task<SolutionStats> GetStatsAsync(int questProblemId, ProgrammingLanguage language, CancellationToken cancellationToken);

    // Quem resolveu alguma quest deste problema (o mesmo problema volta em outros dias).
    Task<bool> HasSolvedAsync(Guid userId, int questProblemId, CancellationToken cancellationToken);

    Task<SolutionLike?> GetLikeAsync(Guid solutionId, Guid userId, CancellationToken cancellationToken);
    Task<int> CountLikesAsync(Guid solutionId, CancellationToken cancellationToken);
    void Add(SolutionLike like);
    void Remove(SolutionLike like);

    Task<IReadOnlyList<SolutionComment>> GetCommentsAsync(Guid solutionId, CancellationToken cancellationToken);
    void Add(SolutionComment comment);

    Task<int> CountSubmitsAsync(Guid userId, int questId, CancellationToken cancellationToken);
}
