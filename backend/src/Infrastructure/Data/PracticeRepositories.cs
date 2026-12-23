using DevMania.Application.Abstractions;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DevMania.Infrastructure.Data;

public sealed class QuestRepository(DevManiaDbContext db) : IQuestRepository
{
    public async Task<IReadOnlyList<Quest>> GetForDateAsync(DateOnly date, CancellationToken cancellationToken) =>
        await db.Quests.Include(q => q.Problem).Where(q => q.Date == date).OrderBy(q => q.Slot).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Quest>> GetWeeklyBetweenAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
        await db.Quests.AsNoTracking().Include(q => q.Problem)
            .Where(q => q.Kind == QuestKind.Weekly && q.Date >= from && q.Date <= to)
            .OrderBy(q => q.Date)
            .ToListAsync(cancellationToken);

    public Task<Quest?> GetWithProblemAsync(int questId, CancellationToken cancellationToken) =>
        db.Quests.AsNoTracking()
            .Include(q => q.Problem!).ThenInclude(p => p.Tests)
            .Include(q => q.Problem!).ThenInclude(p => p.Starters)
            .Include(q => q.Problem!).ThenInclude(p => p.Hints)
            .Include(q => q.Problem!).ThenInclude(p => p.Files)
            .AsSplitQuery()
            .SingleOrDefaultAsync(q => q.Id == questId, cancellationToken);

    // Com rastreamento: o problema escolhido vira a navegação da quest nova, sem ser reinserido.
    public async Task<IReadOnlyList<QuestProblem>> GetApprovedProblemsAsync(QuestKind kind, Difficulty? difficulty, int? weeklyLevel, CancellationToken cancellationToken) =>
        await db.QuestProblems
            .Where(p => p.Kind == kind && p.ReviewStatus == ReviewStatus.Approved)
            .Where(p => difficulty == null || p.Difficulty == difficulty)
            .Where(p => weeklyLevel == null || p.WeeklyLevel == weeklyLevel)
            .OrderBy(p => p.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<int, DateOnly>> GetLastUseByProblemAsync(IEnumerable<int> problemIds, CancellationToken cancellationToken)
    {
        var ids = problemIds.ToList();
        var uses = await db.Quests.AsNoTracking()
            .Where(q => ids.Contains(q.QuestProblemId))
            .Select(q => new { q.QuestProblemId, q.Date })
            .ToListAsync(cancellationToken);

        return uses.GroupBy(u => u.QuestProblemId).ToDictionary(g => g.Key, g => g.Max(u => u.Date));
    }

    public void Add(Quest quest) => db.Quests.Add(quest);
}

public sealed class QuestProgressRepository(DevManiaDbContext db) : IQuestProgressRepository
{
    public Task<QuestSession?> GetSessionAsync(Guid userId, int questId, CancellationToken cancellationToken) =>
        db.QuestSessions.SingleOrDefaultAsync(s => s.UserId == userId && s.QuestId == questId, cancellationToken);

    public void Add(QuestSession session) => db.QuestSessions.Add(session);

    public async Task<IReadOnlyList<QuestSession>> GetRunningSessionsAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.QuestSessions.Where(s => s.UserId == userId && s.ActiveSince != null).ToListAsync(cancellationToken);

    public async Task<(int Likes, bool LikedByMe)> GetLikesAsync(Guid userId, int questProblemId, CancellationToken cancellationToken) =>
        (await db.QuestProblemLikes.CountAsync(l => l.QuestProblemId == questProblemId, cancellationToken),
         await db.QuestProblemLikes.AnyAsync(l => l.QuestProblemId == questProblemId && l.UserId == userId, cancellationToken));

    public Task<QuestProblemLike?> GetLikeAsync(Guid userId, int questProblemId, CancellationToken cancellationToken) =>
        db.QuestProblemLikes.SingleOrDefaultAsync(l => l.UserId == userId && l.QuestProblemId == questProblemId, cancellationToken);

    public void Add(QuestProblemLike like) => db.QuestProblemLikes.Add(like);

    public void Remove(QuestProblemLike like) => db.QuestProblemLikes.Remove(like);

    public async Task<IReadOnlyList<QuestHintUnlock>> GetHintUnlocksAsync(Guid userId, int questId, CancellationToken cancellationToken) =>
        await db.QuestHintUnlocks.Where(u => u.UserId == userId && u.QuestId == questId).OrderBy(u => u.HintOrder).ToListAsync(cancellationToken);

    public void Add(QuestHintUnlock unlock) => db.QuestHintUnlocks.Add(unlock);

    public Task<QuestCompletion?> GetCompletionAsync(Guid userId, int questId, CancellationToken cancellationToken) =>
        db.QuestCompletions.SingleOrDefaultAsync(c => c.UserId == userId && c.QuestId == questId, cancellationToken);

    public async Task<IReadOnlyList<QuestCompletion>> GetCompletionsAsync(Guid userId, IEnumerable<int> questIds, CancellationToken cancellationToken)
    {
        var ids = questIds.ToList();
        return await db.QuestCompletions.AsNoTracking()
            .Where(c => c.UserId == userId && ids.Contains(c.QuestId))
            .ToListAsync(cancellationToken);
    }

    public void Add(QuestCompletion completion) => db.QuestCompletions.Add(completion);
}

public sealed class SubmissionRepository(DevManiaDbContext db) : ISubmissionRepository
{
    public void Add(Submission submission) => db.Submissions.Add(submission);

    public Task<int> RemoveTrainingAsync(Guid userId, IReadOnlyCollection<int> trainingProblemIds, DateTime sinceUtc,
        CancellationToken cancellationToken) =>
        db.Submissions
            .Where(s => s.UserId == userId && s.TrainingProblemId != null && trainingProblemIds.Contains(s.TrainingProblemId.Value) && s.CreatedAt >= sinceUtc)
            .ExecuteDeleteAsync(cancellationToken);
}

public sealed class TerminalCommandRepository(DevManiaDbContext db) : ITerminalCommandRepository
{
    public async Task<IReadOnlyList<TerminalCommand>> ListAsync(CancellationToken cancellationToken) =>
        await db.TerminalCommands.AsNoTracking().OrderBy(c => c.Id).ToListAsync(cancellationToken);
}
