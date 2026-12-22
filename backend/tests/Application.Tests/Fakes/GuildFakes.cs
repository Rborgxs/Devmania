using DevMania.Application.Abstractions;
using DevMania.Domain.Entities;
using DevMania.Domain.Guilds;

namespace DevMania.Application.Tests.Fakes;

public sealed class InMemoryGuilds : IGuildRepository
{
    public List<Guild> Guilds { get; } = [];
    public List<GuildMember> Members { get; } = [];
    public List<GuildInvite> Invites { get; } = [];
    public List<GuildActivity> Activities { get; } = [];
    public List<GuildReward> Rewards { get; } = [];
    public List<WorldEvent> Events { get; } = [];

    public Task<Guild?> GetAsync(Guid guildId, CancellationToken cancellationToken) =>
        Task.FromResult(Guilds.SingleOrDefault(g => g.Id == guildId));

    public Task<bool> NameOrTagTakenAsync(string name, string tag, CancellationToken cancellationToken) =>
        Task.FromResult(Guilds.Any(g => g.Name == name || g.Tag == tag));

    public Task<bool> NameTakenAsync(string name, CancellationToken cancellationToken) => Task.FromResult(Guilds.Any(g => g.Name == name));

    public Task<bool> TagTakenAsync(string tag, CancellationToken cancellationToken) => Task.FromResult(Guilds.Any(g => g.Tag == tag));

    public Task<IReadOnlyList<GuildSummary>> SearchAsync(string? query, int take, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<GuildSummary>>(Guilds
            .Where(g => query == null || g.Name.Contains(query) || g.Tag.Contains(query))
            .Select(g => new GuildSummary(g.Id, g.Name, g.Tag, g.Description, Members.Count(m => m.GuildId == g.Id), g.EmblemIcon, g.EmblemColor))
            .Take(take).ToList());

    public void Add(Guild guild) => Guilds.Add(guild);

    public void Remove(Guild guild)
    {
        Guilds.Remove(guild);
        Members.RemoveAll(m => m.GuildId == guild.Id);
    }

    public Task<GuildMember?> GetMembershipAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Members.SingleOrDefault(m => m.UserId == userId));

    public Task<IReadOnlyList<GuildMember>> GetMembersAsync(Guid guildId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<GuildMember>>(Members.Where(m => m.GuildId == guildId).OrderBy(m => m.Role).ToList());

    public Task<int> CountMembersAsync(Guid guildId, CancellationToken cancellationToken) =>
        Task.FromResult(Members.Count(m => m.GuildId == guildId));

    public Task<IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>> GetMemberIdsAsync(IEnumerable<Guid> guildIds, CancellationToken cancellationToken)
    {
        var ids = guildIds.ToHashSet();
        return Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>>(Members.Where(m => ids.Contains(m.GuildId)).GroupBy(m => m.GuildId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<Guid>)g.Select(m => m.UserId).ToList()));
    }

    public void Add(GuildMember member) => Members.Add(member);
    public void Remove(GuildMember member) => Members.Remove(member);

    public Task<GuildInvite?> GetInviteAsync(Guid inviteId, CancellationToken cancellationToken) =>
        Task.FromResult(Invites.SingleOrDefault(i => i.Id == inviteId));

    public Task<bool> HasOpenInviteAsync(Guid guildId, Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Invites.Any(i => i.GuildId == guildId && i.UserId == userId && i.IsOpen));

    public Task<IReadOnlyList<GuildInvite>> GetOpenInvitesForAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<GuildInvite>>(Invites.Where(i => i.UserId == userId && i.IsOpen).OrderByDescending(i => i.CreatedAt).ToList());

    public void Add(GuildInvite invite) => Invites.Add(invite);

    public void Add(GuildActivity activity)
    {
        if (Activities.Any(a => a.UserId == activity.UserId && a.SourceKey == activity.SourceKey))
        {
            throw new DevMania.Application.Common.UniqueConstraintViolationException(new InvalidOperationException("GuildActivities"));
        }

        Activities.Add(activity);
    }

    public Task<IReadOnlyList<GuildActivity>> GetActivitiesAsync(Guid guildId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<GuildActivity>>(Activities.Where(a => a.GuildId == guildId && a.CreatedAt >= fromUtc && a.CreatedAt < toUtc).ToList());

    public Task<IReadOnlyList<Guid>> GetActiveGuildIdsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Guid>>(Activities.Where(a => a.CreatedAt >= fromUtc && a.CreatedAt < toUtc).Select(a => a.GuildId).Distinct().ToList());

    public Task<bool> RewardPaidAsync(Guid userId, GuildRewardKind kind, string periodKey, CancellationToken cancellationToken) =>
        Task.FromResult(Rewards.Any(r => r.UserId == userId && r.Kind == kind && r.PeriodKey == periodKey));

    public void Add(GuildReward reward) => Rewards.Add(reward);

    public Task<WorldEvent?> GetEventStartingAsync(DateTime startsAt, CancellationToken cancellationToken) =>
        Task.FromResult(Events.SingleOrDefault(e => e.StartsAt == startsAt));

    public Task<WorldEvent?> GetActiveEventAsync(DateTime nowUtc, CancellationToken cancellationToken) =>
        Task.FromResult(Events.SingleOrDefault(e => e.IsActive(nowUtc)));

    public Task<IReadOnlyList<WorldEvent>> GetEndedOpenEventsAsync(DateTime nowUtc, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<WorldEvent>>(Events.Where(e => e.EndsAt <= nowUtc && e.ClosedAt == null).ToList());

    public void Add(WorldEvent worldEvent) => Events.Add(worldEvent);
}
