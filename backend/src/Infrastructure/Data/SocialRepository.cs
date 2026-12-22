using DevMania.Application.Abstractions;
using DevMania.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DevMania.Infrastructure.Data;

public sealed class SocialRepository(DevManiaDbContext db) : ISocialRepository
{
    public Task<PlayerStreak?> GetStreakAsync(Guid userId, CancellationToken cancellationToken) =>
        db.PlayerStreaks.SingleOrDefaultAsync(s => s.UserId == userId, cancellationToken);

    public void Add(PlayerStreak streak) => db.PlayerStreaks.Add(streak);

    public Task<PlayerSettings?> GetSettingsAsync(Guid userId, CancellationToken cancellationToken) =>
        db.PlayerSettings.SingleOrDefaultAsync(s => s.UserId == userId, cancellationToken);

    public void Add(PlayerSettings settings) => db.PlayerSettings.Add(settings);

    public async Task<IReadOnlyList<InboxMessage>> GetInboxAsync(Guid userId, int take, CancellationToken cancellationToken) =>
        await db.InboxMessages.AsNoTracking()
            .Where(m => m.UserId == userId)
            .OrderByDescending(m => m.CreatedAt)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken) =>
        db.InboxMessages.CountAsync(m => m.UserId == userId && m.ReadAt == null, cancellationToken);

    public Task<InboxMessage?> GetMessageAsync(Guid userId, Guid messageId, CancellationToken cancellationToken) =>
        db.InboxMessages.SingleOrDefaultAsync(m => m.Id == messageId && m.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<InboxMessage>> GetUnreadAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.InboxMessages.Where(m => m.UserId == userId && m.ReadAt == null).ToListAsync(cancellationToken);

    public void Add(InboxMessage message) => db.InboxMessages.Add(message);

    public Task<Friendship?> GetFriendshipAsync(Guid id, CancellationToken cancellationToken) =>
        db.Friendships.SingleOrDefaultAsync(f => f.Id == id, cancellationToken);

    public Task<Friendship?> FindFriendshipAsync(Guid a, Guid b, CancellationToken cancellationToken)
    {
        var (low, high) = a.CompareTo(b) < 0 ? (a, b) : (b, a);
        return db.Friendships.SingleOrDefaultAsync(f => f.UserLow == low && f.UserHigh == high, cancellationToken);
    }

    public async Task<IReadOnlyList<Friendship>> GetFriendshipsAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.Friendships.AsNoTracking()
            .Where(f => f.RequesterId == userId || f.AddresseeId == userId)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync(cancellationToken);

    public void Add(Friendship friendship) => db.Friendships.Add(friendship);

    public void Remove(Friendship friendship) => db.Friendships.Remove(friendship);

    public async Task<IReadOnlyList<PetState>> GetAllPetsAsync(CancellationToken cancellationToken) =>
        await db.PetStates.ToListAsync(cancellationToken);
}
