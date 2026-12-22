using DevMania.Application.Abstractions;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DevMania.Infrastructure.Data;

public sealed class PlayerRepository(DevManiaDbContext db) : IPlayerRepository
{
    public Task<PlayerProfile?> GetProfileAsync(Guid userId, CancellationToken cancellationToken) =>
        db.PlayerProfiles.SingleOrDefaultAsync(p => p.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<PlayerModeRating>> GetRatingsAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.PlayerModeRatings.Where(r => r.UserId == userId).OrderBy(r => r.Mode).ToListAsync(cancellationToken);

    public Task<PlayerLeague?> GetLeagueAsync(Guid userId, CancellationToken cancellationToken) =>
        db.PlayerLeagues.SingleOrDefaultAsync(l => l.UserId == userId, cancellationToken);

    public void Add(PlayerProfile profile) => db.PlayerProfiles.Add(profile);
    public void AddRatings(IEnumerable<PlayerModeRating> ratings) => db.PlayerModeRatings.AddRange(ratings);
    public void Add(PlayerLeague league) => db.PlayerLeagues.Add(league);

    public async Task<IReadOnlyDictionary<Guid, PlayerCard>> GetCardsAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken)
    {
        var ids = userIds.Distinct().ToList();
        return await db.PlayerProfiles.AsNoTracking()
            .Where(p => ids.Contains(p.UserId))
            .Select(p => new PlayerCard(p.UserId, p.DisplayName, p.Master != null ? p.Master.ImageUrl : null, p.LastSeenAt))
            .ToDictionaryAsync(c => c.UserId, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyDictionary<GameMode, int>>> GetRatingsAsync(IEnumerable<Guid> userIds,
        CancellationToken cancellationToken)
    {
        var ids = userIds.Distinct().ToList();
        var rows = await db.PlayerModeRatings.AsNoTracking()
            .Where(r => ids.Contains(r.UserId))
            .Select(r => new { r.UserId, r.Mode, r.Rating })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => r.UserId)
            .ToDictionary(g => g.Key, g => (IReadOnlyDictionary<GameMode, int>)g.ToDictionary(r => r.Mode, r => r.Rating));
    }

    public async Task<IReadOnlyDictionary<Guid, PlayerLeague>> GetLeaguesAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken)
    {
        var ids = userIds.Distinct().ToList();
        return await db.PlayerLeagues.Where(l => ids.Contains(l.UserId)).ToDictionaryAsync(l => l.UserId, cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetUserIdsInLeagueAsync(League league, CancellationToken cancellationToken) =>
        await db.PlayerLeagues.AsNoTracking().Where(l => l.League == league).Select(l => l.UserId).ToListAsync(cancellationToken);
}

public sealed class LedgerRepository(DevManiaDbContext db) : ILedgerRepository
{
    public void Add(LedgerEntry entry) => db.LedgerEntries.Add(entry);
}

public sealed class MasterRepository(DevManiaDbContext db) : IMasterRepository
{
    public async Task<IReadOnlyList<Master>> ListAsync(CancellationToken cancellationToken) =>
        await db.Masters.AsNoTracking().OrderBy(m => m.Id).ToListAsync(cancellationToken);

    public Task<Master?> GetAsync(int id, CancellationToken cancellationToken) =>
        db.Masters.AsNoTracking().SingleOrDefaultAsync(m => m.Id == id, cancellationToken);
}

public sealed class EmailVerificationRepository(DevManiaDbContext db) : IEmailVerificationRepository
{
    public Task<EmailVerificationCode?> GetLatestAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        db.EmailVerificationCodes
            .Where(c => c.Email == normalizedEmail)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public void Add(EmailVerificationCode code) => db.EmailVerificationCodes.Add(code);
}
