using DevMania.Application.Abstractions;
using DevMania.Domain.Entities;

namespace DevMania.Application.Tests.Fakes;

public sealed class InMemorySocial(InMemoryShop? shop = null) : ISocialRepository
{
    public List<PlayerStreak> Streaks { get; } = [];
    public List<InboxMessage> Messages { get; } = [];
    public List<Friendship> Friendships { get; } = [];

    public Task<PlayerStreak?> GetStreakAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Streaks.SingleOrDefault(s => s.UserId == userId));

    public void Add(PlayerStreak streak) => Streaks.Add(streak);

    public List<PlayerSettings> Settings { get; } = [];

    public Task<PlayerSettings?> GetSettingsAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Settings.SingleOrDefault(s => s.UserId == userId));

    public void Add(PlayerSettings settings) => Settings.Add(settings);

    public Task<IReadOnlyList<InboxMessage>> GetInboxAsync(Guid userId, int take, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<InboxMessage>>(Messages.Where(m => m.UserId == userId).OrderByDescending(m => m.CreatedAt).Take(take).ToList());

    public Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Messages.Count(m => m.UserId == userId && m.ReadAt is null));

    public Task<InboxMessage?> GetMessageAsync(Guid userId, Guid messageId, CancellationToken cancellationToken) =>
        Task.FromResult(Messages.SingleOrDefault(m => m.Id == messageId && m.UserId == userId));

    public Task<IReadOnlyList<InboxMessage>> GetUnreadAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<InboxMessage>>(Messages.Where(m => m.UserId == userId && m.ReadAt is null).ToList());

    public void Add(InboxMessage message) => Messages.Add(message);

    public Task<Friendship?> GetFriendshipAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Friendships.SingleOrDefault(f => f.Id == id));

    public Task<Friendship?> FindFriendshipAsync(Guid a, Guid b, CancellationToken cancellationToken) =>
        Task.FromResult(Friendships.SingleOrDefault(f => f.Involves(a) && f.Involves(b)));

    public Task<IReadOnlyList<Friendship>> GetFriendshipsAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Friendship>>(Friendships.Where(f => f.Involves(userId)).ToList());

    public void Add(Friendship friendship) => Friendships.Add(friendship);

    public void Remove(Friendship friendship) => Friendships.Remove(friendship);

    public Task<IReadOnlyList<PetState>> GetAllPetsAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PetState>>(shop?.Pets.ToList() ?? []);
}
