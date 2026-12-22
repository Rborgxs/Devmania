using DevMania.Application.Abstractions;
using DevMania.Domain.Enums;
using DevMania.Domain.Solutions;
using Microsoft.EntityFrameworkCore;

namespace DevMania.Infrastructure.Data;

public sealed class SolutionRepository(DevManiaDbContext db) : ISolutionRepository
{
    public Task<QuestSolution?> GetAsync(Guid userId, int questProblemId, ProgrammingLanguage language, CancellationToken cancellationToken) =>
        db.QuestSolutions.SingleOrDefaultAsync(s => s.UserId == userId && s.QuestProblemId == questProblemId && s.Language == language,
            cancellationToken);

    public Task<QuestSolution?> GetByIdAsync(Guid solutionId, CancellationToken cancellationToken) =>
        db.QuestSolutions.AsNoTracking().SingleOrDefaultAsync(s => s.Id == solutionId, cancellationToken);

    public async Task<IReadOnlyList<QuestSolution>> GetMineAsync(Guid userId, int questProblemId, CancellationToken cancellationToken) =>
        await db.QuestSolutions.AsNoTracking()
            .Where(s => s.UserId == userId && s.QuestProblemId == questProblemId)
            .OrderByDescending(s => s.UpdatedAt)
            .ToListAsync(cancellationToken);

    public void Add(QuestSolution solution) => db.QuestSolutions.Add(solution);

    public async Task<(IReadOnlyList<SolutionRow> Items, int Total)> PageAsync(int questProblemId, ProgrammingLanguage? language,
        SolutionFilter filter, Guid userId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var solutions = db.QuestSolutions.AsNoTracking().Where(s => s.QuestProblemId == questProblemId);
        if (language is { } lang)
        {
            solutions = solutions.Where(s => s.Language == lang);
        }

        if (filter == SolutionFilter.Mine)
        {
            solutions = solutions.Where(s => s.UserId == userId);
        }

        var total = await solutions.CountAsync(cancellationToken);
        var rows = solutions.Select(s => new
        {
            Solution = s,
            Likes = db.SolutionLikes.Count(l => l.SolutionId == s.Id),
            LikedByMe = db.SolutionLikes.Any(l => l.SolutionId == s.Id && l.UserId == userId),
            Comments = db.SolutionComments.Count(c => c.SolutionId == s.Id),
            Similar = db.QuestSolutions.Count(o => o.QuestProblemId == s.QuestProblemId && o.Language == s.Language && o.NormalizedHash == s.NormalizedHash)
        });

        rows = filter == SolutionFilter.Used
            ? rows.OrderByDescending(r => r.Similar).ThenByDescending(r => r.Likes).ThenBy(r => r.Solution.CreatedAt)
            : rows.OrderByDescending(r => r.Likes).ThenByDescending(r => r.Similar).ThenBy(r => r.Solution.CreatedAt);

        var items = await rows.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items.Select(r => new SolutionRow(r.Solution, r.Likes, r.LikedByMe, r.Comments, r.Similar)).ToList(), total);
    }

    public Task<int> CountSimilarAsync(int questProblemId, ProgrammingLanguage language, string hash, CancellationToken cancellationToken) =>
        db.QuestSolutions.CountAsync(s => s.QuestProblemId == questProblemId && s.Language == language && s.NormalizedHash == hash, cancellationToken);

    public async Task<SolutionStats> GetStatsAsync(int questProblemId, ProgrammingLanguage language, CancellationToken cancellationToken)
    {
        var solutions = await db.QuestSolutions.AsNoTracking()
            .Where(s => s.QuestProblemId == questProblemId && s.Language == language)
            .Select(s => new { s.Code, s.NormalizedHash })
            .ToListAsync(cancellationToken);
        if (solutions.Count == 0)
        {
            return new SolutionStats(0, 0, 0);
        }

        var average = solutions.Average(s => s.Code.Split('\n').Count(l => l.Trim().Length > 0));
        var largest = solutions.GroupBy(s => s.NormalizedHash).Max(g => g.Count());
        return new SolutionStats(solutions.Count, average, largest);
    }

    public Task<bool> HasSolvedAsync(Guid userId, int questProblemId, CancellationToken cancellationToken) =>
        (from completion in db.QuestCompletions
         join quest in db.Quests on completion.QuestId equals quest.Id
         where completion.UserId == userId && quest.QuestProblemId == questProblemId
         select completion).AnyAsync(cancellationToken);

    public Task<SolutionLike?> GetLikeAsync(Guid solutionId, Guid userId, CancellationToken cancellationToken) =>
        db.SolutionLikes.SingleOrDefaultAsync(l => l.SolutionId == solutionId && l.UserId == userId, cancellationToken);

    public Task<int> CountLikesAsync(Guid solutionId, CancellationToken cancellationToken) =>
        db.SolutionLikes.CountAsync(l => l.SolutionId == solutionId, cancellationToken);

    public void Add(SolutionLike like) => db.SolutionLikes.Add(like);
    public void Remove(SolutionLike like) => db.SolutionLikes.Remove(like);

    public async Task<IReadOnlyList<SolutionComment>> GetCommentsAsync(Guid solutionId, CancellationToken cancellationToken) =>
        await db.SolutionComments.AsNoTracking().Where(c => c.SolutionId == solutionId).OrderBy(c => c.Id).ToListAsync(cancellationToken);

    public void Add(SolutionComment comment) => db.SolutionComments.Add(comment);

    public Task<int> CountSubmitsAsync(Guid userId, int questId, CancellationToken cancellationToken) =>
        db.Submissions.CountAsync(s => s.UserId == userId && s.QuestId == questId && s.Kind == SubmissionKind.Submit, cancellationToken);
}
