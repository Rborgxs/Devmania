using DevMania.Application.Abstractions;
using DevMania.Domain.Entities;
using DevMania.Domain.Mentor;

namespace DevMania.Application.Tests.Fakes;

public sealed class InMemoryMentor : IMentorRepository
{
    public List<PlayerTopicStat> Stats { get; } = [];
    public List<MentorState> States { get; } = [];
    public List<MentorRecommendation> Recommendations { get; } = [];
    public List<FreeTrainingCredit> Credits { get; } = [];
    public List<AttemptSample> Attempts { get; } = [];
    public List<PlayerActivity> Activity { get; } = [];
    public List<Submission> Submissions { get; } = [];
    public HashSet<Guid> UsersWithNewAttempts { get; } = [];
    public HashSet<Guid> Players { get; } = [];

    public Task<IReadOnlyList<Guid>> GetUsersWithNewAttemptsAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Guid>>(UsersWithNewAttempts.ToList());

    public Task<IReadOnlyList<AttemptSample>> GetAttemptsAsync(Guid userId, DateTime sinceUtc, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<AttemptSample>>(Attempts.Where(a => a.At >= sinceUtc).ToList());

    public Task<IReadOnlyList<PlayerTopicStat>> GetStatsAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PlayerTopicStat>>(Stats.Where(s => s.UserId == userId).OrderBy(s => s.Topic).ToList());

    public void Add(PlayerTopicStat stat) => Stats.Add(stat);

    public Task<MentorState?> GetStateAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(States.SingleOrDefault(s => s.UserId == userId));

    public void Add(MentorState state) => States.Add(state);

    public Task<IReadOnlyList<MentorRecommendation>> GetRecommendationsAsync(Guid userId, DateOnly date, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<MentorRecommendation>>(Recommendations.Where(r => r.UserId == userId && r.Date == date).OrderBy(r => r.Order).ToList());

    public Task<IReadOnlyList<Guid>> GetUsersWithoutRecommendationsAsync(DateOnly date, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Guid>>(Players.Where(p => !Recommendations.Any(r => r.UserId == p && r.Date == date)).ToList());

    public void Add(MentorRecommendation recommendation) => Recommendations.Add(recommendation);

    public Task<IReadOnlyList<PlayerActivity>> GetActivityAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PlayerActivity>>(Activity.ToList());

    public Task<Submission?> GetLastAttemptAsync(Guid userId, int? questId, int? trainingProblemId, CancellationToken cancellationToken) =>
        Task.FromResult(Submissions
            .Where(s => s.UserId == userId && (questId == null || s.QuestId == questId) && (trainingProblemId == null || s.TrainingProblemId == trainingProblemId))
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefault());

    public Task<IReadOnlyList<FreeTrainingCredit>> GetUnusedCreditsAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<FreeTrainingCredit>>(Credits.Where(c => c.UserId == userId && !c.IsUsed).ToList());

    public void Add(FreeTrainingCredit credit) => Credits.Add(credit);
}
