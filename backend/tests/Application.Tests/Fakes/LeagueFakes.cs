using System.Reflection;
using DevMania.Application.Abstractions;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Tests.Fakes;

public sealed class InMemoryLeagues : ILeagueRepository
{
    private static readonly PropertyInfo WeekId = typeof(LeagueWeek).GetProperty(nameof(LeagueWeek.Id))!;
    private static readonly PropertyInfo GroupId = typeof(LeagueGroup).GetProperty(nameof(LeagueGroup.Id))!;
    private static readonly PropertyInfo MemberId = typeof(LeagueGroupMember).GetProperty(nameof(LeagueGroupMember.Id))!;

    public List<LeagueWeek> Weeks { get; } = [];
    public List<LeagueGroup> Groups { get; } = [];
    public List<LeagueGroupMember> Members { get; } = [];

    public static long? GroupOf(LeagueGroupMember member) => member.GroupId ?? member.Group?.Id;

    public Task<LeagueWeek?> GetWeekContainingAsync(DateTime utc, CancellationToken cancellationToken) =>
        Task.FromResult(Weeks.FirstOrDefault(w => w.Contains(utc)));

    public Task<LeagueWeek?> GetWeekAsync(int weekId, CancellationToken cancellationToken) =>
        Task.FromResult(Weeks.FirstOrDefault(w => w.Id == weekId));

    public Task<LeagueWeek?> GetLatestWeekAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Weeks.OrderByDescending(w => w.StartsAt).FirstOrDefault());

    public Task<IReadOnlyList<LeagueWeek>> GetOpenWeeksEndedByAsync(DateTime utc, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LeagueWeek>>(Weeks
            .Where(w => w.Status == LeagueWeekStatus.Open && w.EndsAt <= utc)
            .OrderBy(w => w.StartsAt)
            .ToList());

    public Task<bool> HasOpenWeekBeforeAsync(DateTime startsAt, CancellationToken cancellationToken) =>
        Task.FromResult(Weeks.Any(w => w.Status == LeagueWeekStatus.Open && w.StartsAt < startsAt));

    public Task<LeagueWeek> GetOrCreateWeekAsync(DateTime startsAt, DateTime endsAt, CancellationToken cancellationToken)
    {
        var week = Weeks.FirstOrDefault(w => w.StartsAt == startsAt);
        if (week is null)
        {
            week = LeagueWeek.Create(startsAt, endsAt);
            WeekId.SetValue(week, Weeks.Count + 1);
            Weeks.Add(week);
        }

        return Task.FromResult(week);
    }

    public Task<LeagueGroupMember?> GetMemberAsync(int weekId, Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Members.FirstOrDefault(m => m.WeekId == weekId && m.UserId == userId));

    public Task<IReadOnlyList<LeagueGroupMember>> GetGroupMembersAsync(long groupId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LeagueGroupMember>>(Members.Where(m => GroupOf(m) == groupId).ToList());

    public Task<IReadOnlyList<LeagueGroupMember>> GetMembersAsync(int weekId, IEnumerable<Guid> userIds, CancellationToken cancellationToken)
    {
        var ids = userIds.ToHashSet();
        return Task.FromResult<IReadOnlyList<LeagueGroupMember>>(Members.Where(m => m.WeekId == weekId && ids.Contains(m.UserId)).ToList());
    }

    public Task<IReadOnlyList<LeagueGroupMember>> GetGroupedMembersInLeagueAsync(int weekId, League league, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LeagueGroupMember>>(Members
            .Where(m => m.WeekId == weekId && m.League == league && GroupOf(m) is not null)
            .ToList());

    public Task<IReadOnlyList<LeagueGroupMember>> GetUngroupedMembersAsync(int weekId, int minimumMatches, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LeagueGroupMember>>(Members
            .Where(m => m.WeekId == weekId && GroupOf(m) is null && m.Outcome is null && m.MatchesPlayed >= minimumMatches)
            .ToList());

    public Task<LeagueGroup?> FindOpenGroupAsync(int weekId, League league, int division, CancellationToken cancellationToken) =>
        Task.FromResult(Groups
            .Where(g => g.WeekId == weekId && g.League == league && g.Division == division && g.HasRoom)
            .OrderBy(g => g.Id)
            .FirstOrDefault());

    public Task<IReadOnlyList<LeagueGroup>> GetOpenGroupsAsync(int weekId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LeagueGroup>>(Groups.Where(g => g.WeekId == weekId && g.ClosedAt is null).OrderBy(g => g.Id).ToList());

    public Task<LeagueGroup?> GetGroupAsync(long groupId, CancellationToken cancellationToken) =>
        Task.FromResult(Groups.FirstOrDefault(g => g.Id == groupId));

    public void Add(LeagueGroup group)
    {
        GroupId.SetValue(group, (long)Groups.Count + 1);
        Groups.Add(group);
    }

    public void Add(LeagueGroupMember member)
    {
        MemberId.SetValue(member, (long)Members.Count + 1);
        Members.Add(member);
    }
}

public sealed class InMemoryShop : IShopRepository
{
    public List<Item> Items { get; } = [];
    public List<InventoryItem> Inventory { get; } = [];
    public List<EquippedItem> Equipped { get; } = [];

    public Task<IReadOnlyList<Item>> ListItemsAsync(ItemType? type, ItemSlot? slot, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Item>>(Items
            .Where(i => i.IsActive && !i.IsStarter && (type is null || i.Type == type) && (slot is null || i.Slot == slot))
            .OrderBy(i => i.Id)
            .ToList());

    public Task<Item?> GetItemAsync(int itemId, CancellationToken cancellationToken) =>
        Task.FromResult(Items.FirstOrDefault(i => i.Id == itemId));

    public Task<IReadOnlyList<Item>> GetStarterItemsAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Item>>(Items.Where(i => i.IsStarter && i.IsActive).OrderBy(i => i.Id).ToList());

    public Task<IReadOnlyList<Item>> GetItemsAsync(IEnumerable<int> itemIds, CancellationToken cancellationToken)
    {
        var ids = itemIds.ToHashSet();
        return Task.FromResult<IReadOnlyList<Item>>(Items.Where(i => ids.Contains(i.Id)).ToList());
    }

    public Task<IReadOnlyList<InventoryItem>> GetInventoryAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<InventoryItem>>(Inventory.Where(i => i.UserId == userId).ToList());

    public Task<bool> OwnsAsync(Guid userId, int itemId, CancellationToken cancellationToken) =>
        Task.FromResult(Inventory.Any(i => i.UserId == userId && i.ItemId == itemId));

    public void Add(InventoryItem item) => Inventory.Add(item);

    public Task<IReadOnlyList<EquippedItem>> GetEquippedAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<EquippedItem>>(Equipped.Where(e => e.UserId == userId).ToList());

    public void Add(EquippedItem equipped) => Equipped.Add(equipped);
    public void Remove(EquippedItem equipped) => Equipped.Remove(equipped);

    public List<PetState> Pets { get; } = [];

    public Task<IReadOnlyList<PetState>> GetPetsAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PetState>>(Pets.Where(p => p.UserId == userId).OrderBy(p => p.ItemId).ToList());

    public Task<PetState?> GetPetAsync(Guid userId, int itemId, CancellationToken cancellationToken) =>
        Task.FromResult(Pets.SingleOrDefault(p => p.UserId == userId && p.ItemId == itemId));

    public void Add(PetState pet) => Pets.Add(pet);
}
