using DevMania.Application.Abstractions;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DevMania.Infrastructure.Data;

public sealed class PlayerOverviewQueries(DevManiaDbContext db) : IPlayerOverviewQueries
{
    public async Task<IReadOnlyList<LedgerEntry>> GetLedgerAsync(Guid userId, Currency? currency, int skip, int take,
        CancellationToken cancellationToken) =>
        await Ledger(userId, currency)
            .OrderByDescending(e => e.CreatedAt).ThenByDescending(e => e.Id)
            .Skip(skip).Take(take)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    public Task<int> CountLedgerAsync(Guid userId, Currency? currency, CancellationToken cancellationToken) =>
        Ledger(userId, currency).CountAsync(cancellationToken);

    public async Task<IReadOnlyList<DateTime>> GetStreakRewardTimesAsync(Guid userId, DateTime fromUtc, DateTime toUtc,
        CancellationToken cancellationToken) =>
        await db.LedgerEntries
            .Where(e => e.UserId == userId && e.Reason == LedgerReason.StreakReward && e.CreatedAt >= fromUtc && e.CreatedAt < toUtc)
            .Select(e => e.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<QuestRef>> GetQuestsAsync(IEnumerable<int> questIds, CancellationToken cancellationToken)
    {
        var ids = questIds.ToList();
        return await db.Quests
            .Where(q => ids.Contains(q.Id))
            .Join(db.QuestProblems, q => q.QuestProblemId, p => p.Id, (q, p) => new QuestRef(q.Id, p.Title, q.Kind, q.Difficulty))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MatchRef>> GetMatchesAsync(IEnumerable<Guid> matchIds, CancellationToken cancellationToken)
    {
        var ids = matchIds.ToList();
        return await db.Matches
            .Where(m => ids.Contains(m.Id))
            .Select(m => new MatchRef(m.Id, m.Mode, m.Kind, m.WinnerId))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<int, string>> GetItemNamesAsync(IEnumerable<int> itemIds, CancellationToken cancellationToken)
    {
        var ids = itemIds.ToList();
        return await db.Items.Where(i => ids.Contains(i.Id)).ToDictionaryAsync(i => i.Id, i => i.Name, cancellationToken);
    }

    public async Task<(int Wins, int Losses)> CountRankedResultsAsync(Guid userId, CancellationToken cancellationToken)
    {
        // Só ranqueadas encerradas com vencedor (anuladas ficam de fora).
        var results = await db.MatchPlayers
            .Where(p => p.UserId == userId)
            .Join(db.Matches, p => p.MatchId, m => m.Id, (p, m) => m)
            .Where(m => m.Kind == MatchKind.Ranked && m.Status == MatchStatus.Finished && m.WinnerId != null)
            .GroupBy(m => m.WinnerId == userId)
            .Select(g => new { Won = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return (results.Where(r => r.Won).Sum(r => r.Count), results.Where(r => !r.Won).Sum(r => r.Count));
    }

    public Task<int> CountQuestsSolvedAsync(Guid userId, CancellationToken cancellationToken) =>
        db.QuestCompletions
            .Where(c => c.UserId == userId)
            .Join(db.Quests, c => c.QuestId, q => q.Id, (c, q) => q.QuestProblemId)
            .Distinct()
            .CountAsync(cancellationToken);

    public Task<string?> GetGuildTagAsync(Guid userId, CancellationToken cancellationToken) =>
        db.GuildMembers
            .Where(m => m.UserId == userId)
            .Join(db.Guilds, m => m.GuildId, g => g.Id, (m, g) => g.Tag)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<GuildRef?> GetGuildAsync(Guid userId, CancellationToken cancellationToken) =>
        db.GuildMembers
            .Where(m => m.UserId == userId)
            .Join(db.Guilds, m => m.GuildId, g => g.Id, (m, g) => new GuildRef(g.Name, g.Tag))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<(int AWins, int BWins)> CountFriendlyResultsAsync(Guid a, Guid b, CancellationToken cancellationToken)
    {
        var winners = await db.Matches
            .Where(m => m.Kind == MatchKind.Friendly && m.Status == MatchStatus.Finished && m.WinnerId != null
                && m.Players.Any(p => p.UserId == a) && m.Players.Any(p => p.UserId == b))
            .Select(m => m.WinnerId)
            .ToListAsync(cancellationToken);
        return (winners.Count(w => w == a), winners.Count(w => w == b));
    }

    private IQueryable<LedgerEntry> Ledger(Guid userId, Currency? currency) =>
        db.LedgerEntries.Where(e => e.UserId == userId && (currency == null || e.Currency == currency));
}
