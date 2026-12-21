using DevMania.Application.Abstractions;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;
using Microsoft.EntityFrameworkCore;

namespace DevMania.Infrastructure.Data;

public sealed class LeagueRepository(DevManiaDbContext db) : ILeagueRepository
{
    public Task<LeagueWeek?> GetWeekContainingAsync(DateTime utc, CancellationToken cancellationToken) =>
        db.LeagueWeeks
            .Where(w => w.StartsAt <= utc && w.EndsAt > utc)
            .OrderByDescending(w => w.StartsAt)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<LeagueWeek?> GetWeekAsync(int weekId, CancellationToken cancellationToken) =>
        db.LeagueWeeks.SingleOrDefaultAsync(w => w.Id == weekId, cancellationToken);

    public Task<LeagueWeek?> GetLatestWeekAsync(CancellationToken cancellationToken) =>
        db.LeagueWeeks.OrderByDescending(w => w.StartsAt).FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<LeagueWeek>> GetOpenWeeksEndedByAsync(DateTime utc, CancellationToken cancellationToken) =>
        await db.LeagueWeeks
            .Where(w => w.Status == LeagueWeekStatus.Open && w.EndsAt <= utc)
            .OrderBy(w => w.StartsAt)
            .ToListAsync(cancellationToken);

    public Task<bool> HasOpenWeekBeforeAsync(DateTime startsAt, CancellationToken cancellationToken) =>
        db.LeagueWeeks.AnyAsync(w => w.Status == LeagueWeekStatus.Open && w.StartsAt < startsAt, cancellationToken);

    public async Task<LeagueWeek> GetOrCreateWeekAsync(DateTime startsAt, DateTime endsAt, CancellationToken cancellationToken)
    {
        // Sem passar pelo rastreamento do EF: se outra requisição criou a semana no mesmo instante,
        // o índice único de StartsAt faz o INSERT não fazer nada, em vez de falhar.
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO `LeagueWeeks` (`StartsAt`, `EndsAt`, `Status`) VALUES ({startsAt}, {endsAt}, {(int)LeagueWeekStatus.Open}) ON DUPLICATE KEY UPDATE `Id` = `Id`",
            cancellationToken);

        return await db.LeagueWeeks.SingleAsync(w => w.StartsAt == startsAt, cancellationToken);
    }

    public Task<LeagueGroupMember?> GetMemberAsync(int weekId, Guid userId, CancellationToken cancellationToken) =>
        db.LeagueGroupMembers
            .Include(m => m.Group)
            .SingleOrDefaultAsync(m => m.WeekId == weekId && m.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<LeagueGroupMember>> GetGroupMembersAsync(long groupId, CancellationToken cancellationToken) =>
        await db.LeagueGroupMembers.Where(m => m.GroupId == groupId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LeagueGroupMember>> GetMembersAsync(int weekId, IEnumerable<Guid> userIds, CancellationToken cancellationToken)
    {
        var ids = userIds.Distinct().ToList();
        return await db.LeagueGroupMembers.AsNoTracking()
            .Where(m => m.WeekId == weekId && ids.Contains(m.UserId))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LeagueGroupMember>> GetGroupedMembersInLeagueAsync(int weekId, League league, CancellationToken cancellationToken) =>
        await db.LeagueGroupMembers
            .Where(m => m.WeekId == weekId && m.League == league && m.GroupId != null)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LeagueGroupMember>> GetUngroupedMembersAsync(int weekId, int minimumMatches, CancellationToken cancellationToken) =>
        await db.LeagueGroupMembers
            .Where(m => m.WeekId == weekId && m.GroupId == null && m.Outcome == null && m.MatchesPlayed >= minimumMatches)
            .ToListAsync(cancellationToken);

    public Task<LeagueGroup?> FindOpenGroupAsync(int weekId, League league, int division, CancellationToken cancellationToken) =>
        db.LeagueGroups
            .Where(g => g.WeekId == weekId && g.League == league && g.Division == division && g.ClosedAt == null
                && (g.League == League.Cristal || g.MemberCount < LeagueRules.GroupSize))
            .OrderBy(g => g.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<LeagueGroup>> GetOpenGroupsAsync(int weekId, CancellationToken cancellationToken) =>
        await db.LeagueGroups.Where(g => g.WeekId == weekId && g.ClosedAt == null).OrderBy(g => g.Id).ToListAsync(cancellationToken);

    public Task<LeagueGroup?> GetGroupAsync(long groupId, CancellationToken cancellationToken) =>
        db.LeagueGroups.SingleOrDefaultAsync(g => g.Id == groupId, cancellationToken);

    public void Add(LeagueGroup group) => db.LeagueGroups.Add(group);
    public void Add(LeagueGroupMember member) => db.LeagueGroupMembers.Add(member);
}

public sealed class ShopRepository(DevManiaDbContext db) : IShopRepository
{
    public async Task<IReadOnlyList<Item>> ListItemsAsync(ItemType? type, ItemSlot? slot, CancellationToken cancellationToken)
    {
        var query = db.Items.AsNoTracking().Where(i => i.IsActive && !i.IsStarter);
        if (type is { } t) query = query.Where(i => i.Type == t);
        if (slot is { } s) query = query.Where(i => i.Slot == s);
        return await query.OrderBy(i => i.Slot).ThenBy(i => i.Rarity).ThenBy(i => i.Id).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Item>> GetStarterItemsAsync(CancellationToken cancellationToken) =>
        await db.Items.AsNoTracking().Where(i => i.IsStarter && i.IsActive).OrderBy(i => i.Id).ToListAsync(cancellationToken);

    public Task<Item?> GetItemAsync(int itemId, CancellationToken cancellationToken) =>
        db.Items.AsNoTracking().SingleOrDefaultAsync(i => i.Id == itemId, cancellationToken);

    public async Task<IReadOnlyList<Item>> GetItemsAsync(IEnumerable<int> itemIds, CancellationToken cancellationToken)
    {
        var ids = itemIds.Distinct().ToList();
        return await db.Items.AsNoTracking().Where(i => ids.Contains(i.Id)).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<InventoryItem>> GetInventoryAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.Inventory.AsNoTracking().Where(i => i.UserId == userId).OrderBy(i => i.AcquiredAt).ToListAsync(cancellationToken);

    public Task<bool> OwnsAsync(Guid userId, int itemId, CancellationToken cancellationToken) =>
        db.Inventory.AnyAsync(i => i.UserId == userId && i.ItemId == itemId, cancellationToken);

    public void Add(InventoryItem item) => db.Inventory.Add(item);

    public async Task<IReadOnlyList<EquippedItem>> GetEquippedAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.EquippedItems.Where(e => e.UserId == userId).ToListAsync(cancellationToken);

    public void Add(EquippedItem equipped) => db.EquippedItems.Add(equipped);
    public void Remove(EquippedItem equipped) => db.EquippedItems.Remove(equipped);

    public async Task<IReadOnlyList<PetState>> GetPetsAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.PetStates.Where(p => p.UserId == userId).OrderBy(p => p.ItemId).ToListAsync(cancellationToken);

    public Task<PetState?> GetPetAsync(Guid userId, int itemId, CancellationToken cancellationToken) =>
        db.PetStates.SingleOrDefaultAsync(p => p.UserId == userId && p.ItemId == itemId, cancellationToken);

    public void Add(PetState pet) => db.PetStates.Add(pet);
}
