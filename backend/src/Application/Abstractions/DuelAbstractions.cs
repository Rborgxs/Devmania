using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Abstractions;

/// <summary>Problema candidato ao sorteio, só com o que a escolha precisa.</summary>
public sealed record DuelProblemCandidate(int Id, League League);

public interface IDuelProblemRepository
{
    /// <summary>Problemas aprovados de uma dificuldade, fora os reservados à colocação.</summary>
    Task<IReadOnlyList<DuelProblemCandidate>> GetRankedCandidatesAsync(Difficulty difficulty, CancellationToken cancellationToken);

    /// <summary>Problema com os testes.</summary>
    Task<DuelProblem?> GetWithTestsAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<DuelProblem>> ListAsync(ReviewStatus? status, League? league, Difficulty? difficulty, CancellationToken cancellationToken);

    /// <summary>Próximo id livre (os ids do seed vão até 9999; os cadastrados começam em 10000).</summary>
    Task<int> NextIdAsync(CancellationToken cancellationToken);

    void Add(DuelProblem problem);

    /// <summary>Os 3 desafios da colocação, na ordem.</summary>
    Task<IReadOnlyList<PlacementChallenge>> GetPlacementChallengesAsync(CancellationToken cancellationToken);
}

public interface IMatchRepository
{
    void Add(Match match);

    /// <summary>Partida com jogadores e rodadas, rastreada para alteração.</summary>
    Task<Match?> GetAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Partidas que estavam em andamento (para restaurar depois de um reinício da API).</summary>
    Task<IReadOnlyList<Match>> GetInProgressAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<Match>> GetHistoryAsync(Guid userId, int take, CancellationToken cancellationToken);
}

/// <summary>Desafios vistos por último, separados por modo: problemas no Fit, projetos no Fix.</summary>
public interface IRecentChallengeRepository
{
    /// <summary>Ids dos últimos desafios do modo de cada jogador (os 3 mais recentes de cada um).</summary>
    Task<IReadOnlyList<int>> GetRecentProblemIdsAsync(IEnumerable<Guid> userIds, int perUser, CancellationToken cancellationToken,
        GameMode mode = GameMode.Fit);

    /// <summary>Registra os desafios vistos e mantém só os <paramref name="keep"/> mais recentes do jogador no modo.</summary>
    Task RecordAsync(Guid userId, IReadOnlyList<int> problemIds, DateTime seenAt, int keep, CancellationToken cancellationToken,
        GameMode mode = GameMode.Fit);
}

/// <summary>Projetos e variantes do Fix (seções 4.2 e 10.4).</summary>
public interface IFixRepository
{
    /// <summary>Projetos de uma dificuldade, com a liga, para o sorteio.</summary>
    Task<IReadOnlyList<DuelProblemCandidate>> GetCandidatesAsync(Difficulty difficulty, CancellationToken cancellationToken);

    /// <summary>Projeto com arquivos e testes.</summary>
    Task<FixProject?> GetProjectAsync(int id, CancellationToken cancellationToken);

    /// <summary>Todos os projetos (só id e dificuldade) e quantas variantes cada um já tem.</summary>
    Task<IReadOnlyList<(int ProjectId, Difficulty Difficulty, int Variants)>> GetStockAsync(CancellationToken cancellationToken);

    /// <summary>Ids das variantes prontas de um projeto.</summary>
    Task<IReadOnlyList<int>> GetVariantIdsAsync(int projectId, CancellationToken cancellationToken);

    Task<FixVariant?> GetVariantAsync(int id, CancellationToken cancellationToken);

    void Add(FixVariant variant);
}

public interface IPlayerReportRepository
{
    void Add(PlayerReport report);
}

/// <summary>Quem pode cadastrar e aprovar problemas (Admin:Emails na configuração).</summary>
public interface IAdminPolicy
{
    bool IsAdmin(string? email);
}

/// <summary>
/// Envia eventos do duelo aos jogadores (implementado na Api com o hub do SignalR). O nome do evento é
/// o nome do método que o cliente escuta.
/// </summary>
public interface IDuelNotifier
{
    Task ToMatchAsync(Guid matchId, string eventName, object payload);
    Task ToPlayerAsync(Guid userId, string eventName, object payload);
}

/// <summary>Envia eventos da fila de matchmaking (hub de matchmaking).</summary>
public interface IMatchmakingNotifier
{
    Task ToPlayerAsync(Guid userId, string eventName, object payload);
}

/// <summary>
/// Dispara a validação dos envios de uma partida. Em produção roda em segundo plano; nos testes,
/// em linha, para o resultado ser determinístico.
/// </summary>
public interface IValidationScheduler
{
    void Schedule(Guid matchId, Func<Task> drain);
}
