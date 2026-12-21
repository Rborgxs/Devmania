using DevMania.Application.Abstractions;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Mentor;
using Microsoft.EntityFrameworkCore;

namespace DevMania.Infrastructure.Data;

public sealed class MentorRepository(DevManiaDbContext db) : IMentorRepository
{
    public async Task<IReadOnlyList<Guid>> GetUsersWithNewAttemptsAsync(CancellationToken cancellationToken) =>
        await (from s in db.Submissions.AsNoTracking()
               where s.Kind == SubmissionKind.Submit && s.Topic != null
               join m in db.MentorStates.AsNoTracking() on s.UserId equals m.UserId into states
               from m in states.DefaultIfEmpty()
               where m == null || m.StatsComputedAt == null || s.CreatedAt > m.StatsComputedAt
               select s.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AttemptSample>> GetAttemptsAsync(Guid userId, DateTime sinceUtc, CancellationToken cancellationToken)
    {
        var rows = await db.Submissions.AsNoTracking()
            .Where(s => s.UserId == userId && s.Kind == SubmissionKind.Submit && s.Topic != null && s.CreatedAt >= sinceUtc)
            .Select(s => new { Topic = s.Topic!.Value, s.PassedTests, s.TotalTests, s.ErrorType, s.DurationMs, s.CreatedAt })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new AttemptSample(r.Topic, r.TotalTests > 0 && r.PassedTests == r.TotalTests, r.ErrorType, r.DurationMs, r.CreatedAt))
            .ToList();
    }

    public async Task<IReadOnlyList<PlayerTopicStat>> GetStatsAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.PlayerTopicStats.Where(s => s.UserId == userId).OrderBy(s => s.Topic).ToListAsync(cancellationToken);

    public void Add(PlayerTopicStat stat) => db.PlayerTopicStats.Add(stat);

    public Task<MentorState?> GetStateAsync(Guid userId, CancellationToken cancellationToken) =>
        db.MentorStates.SingleOrDefaultAsync(s => s.UserId == userId, cancellationToken);

    public void Add(MentorState state) => db.MentorStates.Add(state);

    public async Task<IReadOnlyList<MentorRecommendation>> GetRecommendationsAsync(Guid userId, DateOnly date, CancellationToken cancellationToken) =>
        await db.MentorRecommendations.AsNoTracking()
            .Where(r => r.UserId == userId && r.Date == date)
            .OrderBy(r => r.Order)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetUsersWithoutRecommendationsAsync(DateOnly date, CancellationToken cancellationToken) =>
        await db.PlayerProfiles.AsNoTracking()
            .Where(p => !db.MentorRecommendations.Any(r => r.UserId == p.UserId && r.Date == date))
            .Select(p => p.UserId)
            .ToListAsync(cancellationToken);

    public void Add(MentorRecommendation recommendation) => db.MentorRecommendations.Add(recommendation);

    public async Task<IReadOnlyList<PlayerActivity>> GetActivityAsync(CancellationToken cancellationToken)
    {
        var lastAttempts = await db.Submissions.AsNoTracking()
            .Where(s => s.Kind == SubmissionKind.Submit && s.Topic != null)
            .GroupBy(s => s.UserId)
            .Select(g => new { UserId = g.Key, Last = g.Max(s => s.CreatedAt) })
            .ToDictionaryAsync(x => x.UserId, x => x.Last, cancellationToken);

        var reminders = await db.MentorStates.AsNoTracking()
            .ToDictionaryAsync(s => s.UserId, s => s.LastReminderAt, cancellationToken);

        var profiles = await db.PlayerProfiles.AsNoTracking()
            .Select(p => new { p.UserId, p.MasterId, p.CreatedAt })
            .ToListAsync(cancellationToken);

        return profiles
            .Select(p => new PlayerActivity(p.UserId, p.MasterId,
                lastAttempts.TryGetValue(p.UserId, out var last) ? last : p.CreatedAt,
                reminders.GetValueOrDefault(p.UserId)))
            .ToList();
    }

    public Task<Submission?> GetLastAttemptAsync(Guid userId, int? questId, int? trainingProblemId, CancellationToken cancellationToken) =>
        db.Submissions.AsNoTracking()
            .Where(s => s.UserId == userId && s.Kind == SubmissionKind.Submit && s.Topic != null)
            .Where(s => questId == null || s.QuestId == questId)
            .Where(s => trainingProblemId == null || s.TrainingProblemId == trainingProblemId)
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<FreeTrainingCredit>> GetUnusedCreditsAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.FreeTrainingCredits
            .Where(c => c.UserId == userId && c.UsedAt == null)
            .OrderBy(c => c.CreatedAt)
            .ToListAsync(cancellationToken);

    public void Add(FreeTrainingCredit credit) => db.FreeTrainingCredits.Add(credit);
}
