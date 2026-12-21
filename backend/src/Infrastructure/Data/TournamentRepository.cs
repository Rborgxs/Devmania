using DevMania.Application.Abstractions;
using DevMania.Domain.Tournaments;
using Microsoft.EntityFrameworkCore;

namespace DevMania.Infrastructure.Data;

public sealed class TournamentRepository(DevManiaDbContext db) : ITournamentRepository
{
    public Task<Tournament?> GetAsync(Guid tournamentId, CancellationToken cancellationToken) =>
        db.Tournaments.SingleOrDefaultAsync(t => t.Id == tournamentId, cancellationToken);

    public Task<Tournament?> GetByFridayAsync(DateOnly fridayDate, CancellationToken cancellationToken) =>
        db.Tournaments.SingleOrDefaultAsync(t => t.FridayDate == fridayDate, cancellationToken);

    public async Task<IReadOnlyList<Tournament>> GetUnfinishedAsync(CancellationToken cancellationToken) =>
        await db.Tournaments
            .Where(t => t.Status == TournamentStatus.Open || t.Status == TournamentStatus.Running)
            .OrderBy(t => t.FridayDate)
            .ToListAsync(cancellationToken);

    public Task<Tournament?> GetLatestStartedAsync(DateOnly notBefore, CancellationToken cancellationToken) =>
        db.Tournaments
            .Where(t => t.Status != TournamentStatus.Open && t.FridayDate >= notBefore)
            .OrderByDescending(t => t.FridayDate)
            .FirstOrDefaultAsync(cancellationToken);

    public void Add(Tournament tournament) => db.Tournaments.Add(tournament);

    public async Task<IReadOnlyList<TournamentEntry>> GetEntriesAsync(Guid tournamentId, CancellationToken cancellationToken) =>
        await db.TournamentEntries.Where(e => e.TournamentId == tournamentId).OrderBy(e => e.RegisteredAt).ToListAsync(cancellationToken);

    public Task<TournamentEntry?> GetEntryAsync(Guid tournamentId, Guid userId, CancellationToken cancellationToken) =>
        db.TournamentEntries.SingleOrDefaultAsync(e => e.TournamentId == tournamentId && e.UserId == userId, cancellationToken);

    public void Add(TournamentEntry entry) => db.TournamentEntries.Add(entry);
    public void Remove(TournamentEntry entry) => db.TournamentEntries.Remove(entry);

    public async Task<IReadOnlyList<TournamentMatch>> GetMatchesAsync(Guid tournamentId, CancellationToken cancellationToken) =>
        await db.TournamentMatches.Where(m => m.TournamentId == tournamentId).OrderBy(m => m.Round).ThenBy(m => m.Slot)
            .ToListAsync(cancellationToken);

    public Task<TournamentMatch?> GetMatchAsync(Guid tournamentMatchId, CancellationToken cancellationToken) =>
        db.TournamentMatches.SingleOrDefaultAsync(m => m.Id == tournamentMatchId, cancellationToken);

    public Task<TournamentMatch?> GetByDuelAsync(Guid duelMatchId, CancellationToken cancellationToken) =>
        db.TournamentMatches.SingleOrDefaultAsync(m => m.MatchId == duelMatchId, cancellationToken);

    public void Add(TournamentMatch match) => db.TournamentMatches.Add(match);

    public async Task<IReadOnlyList<TournamentPrize>> GetPrizesAsync(Guid tournamentId, CancellationToken cancellationToken) =>
        await db.TournamentPrizes.Where(p => p.TournamentId == tournamentId).ToListAsync(cancellationToken);

    public Task<bool> PrizePaidAsync(Guid tournamentId, Guid userId, CancellationToken cancellationToken) =>
        db.TournamentPrizes.AnyAsync(p => p.TournamentId == tournamentId && p.UserId == userId, cancellationToken);

    public void Add(TournamentPrize prize) => db.TournamentPrizes.Add(prize);
}
