using DevMania.Domain.Tournaments;

namespace DevMania.Application.Abstractions;

public interface ITournamentRepository
{
    Task<Tournament?> GetAsync(Guid tournamentId, CancellationToken cancellationToken);
    Task<Tournament?> GetByFridayAsync(DateOnly fridayDate, CancellationToken cancellationToken);

    // Abertos e em andamento, os que o job ainda precisa mexer.
    Task<IReadOnlyList<Tournament>> GetUnfinishedAsync(CancellationToken cancellationToken);

    // O último torneio que já fechou as inscrições (em andamento, terminado ou cancelado).
    Task<Tournament?> GetLatestStartedAsync(DateOnly notBefore, CancellationToken cancellationToken);
    void Add(Tournament tournament);

    Task<IReadOnlyList<TournamentEntry>> GetEntriesAsync(Guid tournamentId, CancellationToken cancellationToken);
    Task<TournamentEntry?> GetEntryAsync(Guid tournamentId, Guid userId, CancellationToken cancellationToken);
    void Add(TournamentEntry entry);
    void Remove(TournamentEntry entry);

    Task<IReadOnlyList<TournamentMatch>> GetMatchesAsync(Guid tournamentId, CancellationToken cancellationToken);
    Task<TournamentMatch?> GetMatchAsync(Guid tournamentMatchId, CancellationToken cancellationToken);
    Task<TournamentMatch?> GetByDuelAsync(Guid duelMatchId, CancellationToken cancellationToken);
    void Add(TournamentMatch match);

    Task<IReadOnlyList<TournamentPrize>> GetPrizesAsync(Guid tournamentId, CancellationToken cancellationToken);
    Task<bool> PrizePaidAsync(Guid tournamentId, Guid userId, CancellationToken cancellationToken);
    void Add(TournamentPrize prize);
}
