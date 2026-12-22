using DevMania.Domain.Entities;
using DevMania.Domain.Guilds;

namespace DevMania.Application.Abstractions;

public sealed record GuildSummary(Guid Id, string Name, string Tag, string? Description, int Members, string EmblemIcon, string EmblemColor);

public interface IGuildRepository
{
    Task<Guild?> GetAsync(Guid guildId, CancellationToken cancellationToken);
    Task<bool> NameOrTagTakenAsync(string name, string tag, CancellationToken cancellationToken);
    Task<bool> NameTakenAsync(string name, CancellationToken cancellationToken);
    Task<bool> TagTakenAsync(string tag, CancellationToken cancellationToken);
    Task<IReadOnlyList<GuildSummary>> SearchAsync(string? query, int take, CancellationToken cancellationToken);
    void Add(Guild guild);
    void Remove(Guild guild);

    Task<GuildMember?> GetMembershipAsync(Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<GuildMember>> GetMembersAsync(Guid guildId, CancellationToken cancellationToken);
    Task<int> CountMembersAsync(Guid guildId, CancellationToken cancellationToken);
    Task<IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>> GetMemberIdsAsync(IEnumerable<Guid> guildIds, CancellationToken cancellationToken);
    void Add(GuildMember member);
    void Remove(GuildMember member);

    Task<GuildInvite?> GetInviteAsync(Guid inviteId, CancellationToken cancellationToken);
    Task<bool> HasOpenInviteAsync(Guid guildId, Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<GuildInvite>> GetOpenInvitesForAsync(Guid userId, CancellationToken cancellationToken);
    void Add(GuildInvite invite);

    void Add(GuildActivity activity);
    Task<IReadOnlyList<GuildActivity>> GetActivitiesAsync(Guid guildId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);
    Task<IReadOnlyList<Guid>> GetActiveGuildIdsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);

    Task<bool> RewardPaidAsync(Guid userId, GuildRewardKind kind, string periodKey, CancellationToken cancellationToken);
    void Add(GuildReward reward);

    Task<WorldEvent?> GetEventStartingAsync(DateTime startsAt, CancellationToken cancellationToken);
    Task<WorldEvent?> GetActiveEventAsync(DateTime nowUtc, CancellationToken cancellationToken);
    Task<IReadOnlyList<WorldEvent>> GetEndedOpenEventsAsync(DateTime nowUtc, CancellationToken cancellationToken);
    void Add(WorldEvent worldEvent);
}

public interface IChatRepository
{
    void Add(ChatMessage message);
    Task<IReadOnlyList<ChatMessage>> GetRecentAsync(string channel, int take, CancellationToken cancellationToken);
}

// Avisos ao vivo para os membros da guilda (o hub da guilda, só na Api).
public interface IGuildNotifier
{
    Task ToGuildAsync(Guid guildId, string eventName, object payload);
    Task ToPlayerAsync(Guid userId, string eventName, object payload);
}
