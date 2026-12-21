using DevMania.Domain.Entities;
using DevMania.Domain.Mentor;

namespace DevMania.Application.Abstractions;

public sealed record PlayerActivity(Guid UserId, int? MasterId, DateTime LastActivityAt, DateTime? LastReminderAt);

public interface IMentorRepository
{
    // Quem tem envio novo (com assunto) depois do último cálculo das estatísticas.
    Task<IReadOnlyList<Guid>> GetUsersWithNewAttemptsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<AttemptSample>> GetAttemptsAsync(Guid userId, DateTime sinceUtc, CancellationToken cancellationToken);

    Task<IReadOnlyList<PlayerTopicStat>> GetStatsAsync(Guid userId, CancellationToken cancellationToken);
    void Add(PlayerTopicStat stat);

    Task<MentorState?> GetStateAsync(Guid userId, CancellationToken cancellationToken);
    void Add(MentorState state);

    Task<IReadOnlyList<MentorRecommendation>> GetRecommendationsAsync(Guid userId, DateOnly date, CancellationToken cancellationToken);
    Task<IReadOnlyList<Guid>> GetUsersWithoutRecommendationsAsync(DateOnly date, CancellationToken cancellationToken);
    void Add(MentorRecommendation recommendation);

    // Última atividade de cada jogador: o último envio da Prática ou da Academia, ou o cadastro.
    Task<IReadOnlyList<PlayerActivity>> GetActivityAsync(CancellationToken cancellationToken);

    Task<Submission?> GetLastAttemptAsync(Guid userId, int? questId, int? trainingProblemId, CancellationToken cancellationToken);

    Task<IReadOnlyList<FreeTrainingCredit>> GetUnusedCreditsAsync(Guid userId, CancellationToken cancellationToken);
    void Add(FreeTrainingCredit credit);
}
