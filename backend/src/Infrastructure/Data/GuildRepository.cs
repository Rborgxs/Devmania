using DevMania.Application.Abstractions;
using DevMania.Domain.Entities;
using DevMania.Domain.Guilds;
using Microsoft.EntityFrameworkCore;

namespace DevMania.Infrastructure.Data;

public sealed class GuildRepository(DevManiaDbContext db) : IGuildRepository
{
    public Task<Guild?> GetAsync(Guid guildId, CancellationToken cancellationToken) =>
        db.Guilds.SingleOrDefaultAsync(g => g.Id == guildId, cancellationToken);

    public Task<bool> NameOrTagTakenAsync(string name, string tag, CancellationToken cancellationToken) =>
        db.Guilds.AnyAsync(g => g.Name == name || g.Tag == tag, cancellationToken);

    public async Task<IReadOnlyList<GuildSummary>> SearchAsync(string? query, int take, CancellationToken cancellationToken)
    {
        var guilds = db.Guilds.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query))
        {
            var q = query.Trim();
            guilds = guilds.Where(g => g.Name.Contains(q) || g.Tag.Contains(q));
        }

        return await guilds
            .Select(g => new GuildSummary(g.Id, g.Name, g.Tag, g.Description, db.GuildMembers.Count(m => m.GuildId == g.Id)))
            .OrderByDescending(g => g.Members)
            .ThenBy(g => g.Name)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public void Add(Guild guild) => db.Guilds.Add(guild);
    public void Remove(Guild guild) => db.Guilds.Remove(guild);

    public Task<GuildMember?> GetMembershipAsync(Guid userId, CancellationToken cancellationToken) =>
        db.GuildMembers.SingleOrDefaultAsync(m => m.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<GuildMember>> GetMembersAsync(Guid guildId, CancellationToken cancellationToken) =>
        await db.GuildMembers.Where(m => m.GuildId == guildId).OrderBy(m => m.Role).ThenBy(m => m.JoinedAt).ToListAsync(cancellationToken);

    public Task<int> CountMembersAsync(Guid guildId, CancellationToken cancellationToken) =>
        db.GuildMembers.CountAsync(m => m.GuildId == guildId, cancellationToken);

    public void Add(GuildMember member) => db.GuildMembers.Add(member);
    public void Remove(GuildMember member) => db.GuildMembers.Remove(member);

    public Task<GuildInvite?> GetInviteAsync(Guid inviteId, CancellationToken cancellationToken) =>
        db.GuildInvites.SingleOrDefaultAsync(i => i.Id == inviteId, cancellationToken);

    public Task<bool> HasOpenInviteAsync(Guid guildId, Guid userId, CancellationToken cancellationToken) =>
        db.GuildInvites.AnyAsync(i => i.GuildId == guildId && i.UserId == userId && i.AnsweredAt == null, cancellationToken);

    public void Add(GuildInvite invite) => db.GuildInvites.Add(invite);

    public void Add(GuildActivity activity) => db.GuildActivities.Add(activity);

    public async Task<IReadOnlyList<GuildActivity>> GetActivitiesAsync(Guid guildId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken) =>
        await db.GuildActivities.AsNoTracking()
            .Where(a => a.GuildId == guildId && a.CreatedAt >= fromUtc && a.CreatedAt < toUtc)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetActiveGuildIdsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken) =>
        await db.GuildActivities.AsNoTracking()
            .Where(a => a.CreatedAt >= fromUtc && a.CreatedAt < toUtc)
            .Select(a => a.GuildId)
            .Distinct()
            .ToListAsync(cancellationToken);

    public Task<bool> RewardPaidAsync(Guid userId, GuildRewardKind kind, string periodKey, CancellationToken cancellationToken) =>
        db.GuildRewards.AnyAsync(r => r.UserId == userId && r.Kind == kind && r.PeriodKey == periodKey, cancellationToken);

    public void Add(GuildReward reward) => db.GuildRewards.Add(reward);

    public Task<WorldEvent?> GetEventStartingAsync(DateTime startsAt, CancellationToken cancellationToken) =>
        db.WorldEvents.SingleOrDefaultAsync(e => e.StartsAt == startsAt, cancellationToken);

    public Task<WorldEvent?> GetActiveEventAsync(DateTime nowUtc, CancellationToken cancellationToken) =>
        db.WorldEvents.AsNoTracking().SingleOrDefaultAsync(e => e.StartsAt <= nowUtc && e.EndsAt > nowUtc, cancellationToken);

    public async Task<IReadOnlyList<WorldEvent>> GetEndedOpenEventsAsync(DateTime nowUtc, CancellationToken cancellationToken) =>
        await db.WorldEvents.Where(e => e.EndsAt <= nowUtc && e.ClosedAt == null).OrderBy(e => e.StartsAt).ToListAsync(cancellationToken);

    public void Add(WorldEvent worldEvent) => db.WorldEvents.Add(worldEvent);
}

public sealed class ChatRepository(DevManiaDbContext db) : IChatRepository
{
    public void Add(ChatMessage message) => db.ChatMessages.Add(message);

    public async Task<IReadOnlyList<ChatMessage>> GetRecentAsync(string channel, int take, CancellationToken cancellationToken)
    {
        var recent = await db.ChatMessages.AsNoTracking()
            .Where(m => m.Channel == channel)
            .OrderByDescending(m => m.Id)
            .Take(take)
            .ToListAsync(cancellationToken);
        recent.Reverse();
        return recent;
    }
}
