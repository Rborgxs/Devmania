using DevMania.Application.Abstractions;
using DevMania.Domain.Academy;
using DevMania.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DevMania.Infrastructure.Data;

public sealed class AcademyRepository(DevManiaDbContext db) : IAcademyRepository
{
    public async Task<IReadOnlyList<ProblemCount>> GetProblemCountsAsync(CancellationToken cancellationToken) =>
        await db.TrainingProblems.AsNoTracking()
            .GroupBy(p => new { p.Topic, p.Difficulty })
            .Select(g => new ProblemCount(g.Key.Topic, g.Key.Difficulty, g.Count()))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<int>> GetProblemIdsAsync(Topic topic, Difficulty difficulty, CancellationToken cancellationToken) =>
        await db.TrainingProblems.AsNoTracking()
            .Where(p => p.Topic == topic && p.Difficulty == difficulty)
            .OrderBy(p => p.Id)
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TrainingProblem>> GetProblemsAsync(IEnumerable<int> ids, CancellationToken cancellationToken)
    {
        var list = ids.ToList();
        return await db.TrainingProblems.AsNoTracking()
            .Include(p => p.Tests)
            .Where(p => list.Contains(p.Id))
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlySet<int>> GetSolvedSinceAsync(Guid userId, DateTime sinceUtc, CancellationToken cancellationToken)
    {
        var ids = await (from item in db.TrainingSessionItems.AsNoTracking()
                         join session in db.TrainingSessions.AsNoTracking() on item.SessionId equals session.Id
                         where session.UserId == userId && session.AbandonedAt == null && item.SolvedAt != null && item.SolvedAt >= sinceUtc
                         select item.TrainingProblemId)
            .Distinct()
            .ToListAsync(cancellationToken);
        return ids.ToHashSet();
    }

    public Task<TrainingSession?> GetSessionAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken) =>
        db.TrainingSessions.Include(s => s.Items).SingleOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<TrainingSession>> GetRecentSessionsAsync(Guid userId, int take, CancellationToken cancellationToken) =>
        await db.TrainingSessions.AsNoTracking()
            .Include(s => s.Items)
            .Where(s => s.UserId == userId && s.AbandonedAt == null)
            .OrderByDescending(s => s.StartedAt)
            .Take(take)
            .ToListAsync(cancellationToken);

    public void Add(TrainingSession session) => db.TrainingSessions.Add(session);
}
