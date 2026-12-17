using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Abstractions;

/// <summary>
/// Unidade de trabalho. A Infrastructure implementa com o DbContext; a Application não
/// conhece o EF Core.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Grava as mudanças. Uma violação de índice único vira
    /// <see cref="Common.UniqueConstraintViolationException"/>.
    /// </summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>Descarta o que foi carregado ou alterado e ainda não foi gravado.</summary>
    void ClearTracking();

    /// <summary>
    /// Executa a operação numa transação do banco. Em conflito de concorrência (campo Version),
    /// desfaz, descarta o que foi carregado e tenta de novo; por isso a operação deve ler os
    /// dados de dentro do delegate. Esgotadas as tentativas, lança ConcurrencyConflictException.
    /// </summary>
    Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken);
}

public interface IPlayerRepository
{
    Task<PlayerProfile?> GetProfileAsync(Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<PlayerModeRating>> GetRatingsAsync(Guid userId, CancellationToken cancellationToken);
    Task<PlayerLeague?> GetLeagueAsync(Guid userId, CancellationToken cancellationToken);

    void Add(PlayerProfile profile);
    void AddRatings(IEnumerable<PlayerModeRating> ratings);
    void Add(PlayerLeague league);
}

public interface ILedgerRepository
{
    void Add(LedgerEntry entry);
}

public interface IMasterRepository
{
    Task<IReadOnlyList<Master>> ListAsync(CancellationToken cancellationToken);
    Task<Master?> GetAsync(int id, CancellationToken cancellationToken);
}

public interface IEmailVerificationRepository
{
    /// <summary>Código mais recente pedido para o e-mail (já normalizado).</summary>
    Task<EmailVerificationCode?> GetLatestAsync(string normalizedEmail, CancellationToken cancellationToken);

    void Add(EmailVerificationCode code);
}

public interface IQuestRepository
{
    /// <summary>Quests de uma data, com o problema (sem testes).</summary>
    Task<IReadOnlyList<Quest>> GetForDateAsync(DateOnly date, CancellationToken cancellationToken);

    /// <summary>Desafios semanais entre duas datas (inclusive), com o problema.</summary>
    Task<IReadOnlyList<Quest>> GetWeeklyBetweenAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken);

    /// <summary>Quest com o problema completo: testes, código inicial e dicas.</summary>
    Task<Quest?> GetWithProblemAsync(int questId, CancellationToken cancellationToken);

    /// <summary>Problemas aprovados de um tipo, filtrados pela dificuldade (diária) ou pelo nível (semanal).</summary>
    Task<IReadOnlyList<QuestProblem>> GetApprovedProblemsAsync(QuestKind kind, Difficulty? difficulty, int? weeklyLevel, CancellationToken cancellationToken);

    /// <summary>Última data em que cada problema virou quest, para a rotação.</summary>
    Task<IReadOnlyDictionary<int, DateOnly>> GetLastUseByProblemAsync(IEnumerable<int> problemIds, CancellationToken cancellationToken);

    void Add(Quest quest);
}

public interface IQuestProgressRepository
{
    Task<QuestSession?> GetSessionAsync(Guid userId, int questId, CancellationToken cancellationToken);
    void Add(QuestSession session);

    Task<IReadOnlyList<QuestHintUnlock>> GetHintUnlocksAsync(Guid userId, int questId, CancellationToken cancellationToken);
    void Add(QuestHintUnlock unlock);

    Task<QuestCompletion?> GetCompletionAsync(Guid userId, int questId, CancellationToken cancellationToken);
    Task<IReadOnlyList<QuestCompletion>> GetCompletionsAsync(Guid userId, IEnumerable<int> questIds, CancellationToken cancellationToken);
    void Add(QuestCompletion completion);
}

public interface ISubmissionRepository
{
    void Add(Submission submission);
}

public interface ITerminalCommandRepository
{
    Task<IReadOnlyList<TerminalCommand>> ListAsync(CancellationToken cancellationToken);
}
