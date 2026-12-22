using DevMania.Application.Abstractions;
using DevMania.Domain.Enums;
using DevMania.Domain.Solutions;

namespace DevMania.Application.Tests.Fakes;

public sealed class InMemorySolutions : ISolutionRepository
{
    public List<QuestSolution> Solutions { get; } = [];
    public List<SolutionLike> Likes { get; } = [];
    public List<SolutionComment> Comments { get; } = [];
    public HashSet<(Guid UserId, int ProblemId)> Solved { get; } = [];
    public Dictionary<(Guid UserId, int QuestId), int> Submits { get; } = [];

    public Task<QuestSolution?> GetAsync(Guid userId, int questProblemId, ProgrammingLanguage language, CancellationToken cancellationToken) =>
        Task.FromResult(Solutions.SingleOrDefault(s => s.UserId == userId && s.QuestProblemId == questProblemId && s.Language == language));

    public Task<QuestSolution?> GetByIdAsync(Guid solutionId, CancellationToken cancellationToken) =>
        Task.FromResult(Solutions.SingleOrDefault(s => s.Id == solutionId));

    public Task<IReadOnlyList<QuestSolution>> GetMineAsync(Guid userId, int questProblemId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<QuestSolution>>(Solutions.Where(s => s.UserId == userId && s.QuestProblemId == questProblemId).ToList());

    public void Add(QuestSolution solution) => Solutions.Add(solution);

    public Task<(IReadOnlyList<SolutionRow> Items, int Total)> PageAsync(int questProblemId, ProgrammingLanguage? language, SolutionFilter filter,
        Guid userId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = Solutions.Where(s => s.QuestProblemId == questProblemId && (language == null || s.Language == language));
        if (filter == SolutionFilter.Mine) query = query.Where(s => s.UserId == userId);
        var rows = query.Select(s => new SolutionRow(s, Likes.Count(l => l.SolutionId == s.Id), Likes.Any(l => l.SolutionId == s.Id && l.UserId == userId),
            Comments.Count(c => c.SolutionId == s.Id),
            Solutions.Count(o => o.QuestProblemId == s.QuestProblemId && o.Language == s.Language && o.NormalizedHash == s.NormalizedHash))).ToList();
        var ordered = filter == SolutionFilter.Used
            ? rows.OrderByDescending(r => r.Similar).ThenByDescending(r => r.Likes)
            : rows.OrderByDescending(r => r.Likes).ThenByDescending(r => r.Similar);
        return Task.FromResult<(IReadOnlyList<SolutionRow>, int)>((ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList(), rows.Count));
    }

    public Task<int> CountSimilarAsync(int questProblemId, ProgrammingLanguage language, string hash, CancellationToken cancellationToken) =>
        Task.FromResult(Solutions.Count(s => s.QuestProblemId == questProblemId && s.Language == language && s.NormalizedHash == hash));

    public Task<SolutionStats> GetStatsAsync(int questProblemId, ProgrammingLanguage language, CancellationToken cancellationToken)
    {
        var list = Solutions.Where(s => s.QuestProblemId == questProblemId && s.Language == language).ToList();
        return Task.FromResult(list.Count == 0
            ? new SolutionStats(0, 0, 0)
            : new SolutionStats(list.Count, list.Average(s => s.Code.Split('\n').Count(l => l.Trim().Length > 0)),
                list.GroupBy(s => s.NormalizedHash).Max(g => g.Count())));
    }

    public Task<bool> HasSolvedAsync(Guid userId, int questProblemId, CancellationToken cancellationToken) =>
        Task.FromResult(Solved.Contains((userId, questProblemId)));

    public Task<SolutionLike?> GetLikeAsync(Guid solutionId, Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Likes.SingleOrDefault(l => l.SolutionId == solutionId && l.UserId == userId));

    public Task<int> CountLikesAsync(Guid solutionId, CancellationToken cancellationToken) =>
        Task.FromResult(Likes.Count(l => l.SolutionId == solutionId));

    public void Add(SolutionLike like) => Likes.Add(like);
    public void Remove(SolutionLike like) => Likes.Remove(like);

    public Task<IReadOnlyList<SolutionComment>> GetCommentsAsync(Guid solutionId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SolutionComment>>(Comments.Where(c => c.SolutionId == solutionId).ToList());

    public void Add(SolutionComment comment) => Comments.Add(comment);

    public Task<int> CountSubmitsAsync(Guid userId, int questId, CancellationToken cancellationToken) =>
        Task.FromResult(Submits.GetValueOrDefault((userId, questId), 1));
}
