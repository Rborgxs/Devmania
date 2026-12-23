using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Abstractions;

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);

    void ClearTracking();

    Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken);
}

public interface IPlayerRepository
{
    Task<PlayerProfile?> GetProfileAsync(Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<PlayerModeRating>> GetRatingsAsync(Guid userId, CancellationToken cancellationToken);
    Task<PlayerLeague?> GetLeagueAsync(Guid userId, CancellationToken cancellationToken);

    void Add(PlayerProfile profile);
    void AddRatings(IEnumerable<PlayerModeRating> ratings);
    void Add(PlayerLeague league);

    Task<IReadOnlyDictionary<Guid, PlayerCard>> GetCardsAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, IReadOnlyDictionary<GameMode, int>>> GetRatingsAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, PlayerLeague>> GetLeaguesAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> GetUserIdsInLeagueAsync(League league, CancellationToken cancellationToken);
}

public sealed record PlayerCard(Guid UserId, string DisplayName, string? AvatarUrl, DateTime? LastSeenAt = null);

public interface ILedgerRepository
{
    void Add(LedgerEntry entry);
}

public interface IMasterRepository
{
    Task<IReadOnlyList<Master>> ListAsync(CancellationToken cancellationToken);
    Task<Master?> GetAsync(int id, CancellationToken cancellationToken);
}

public interface IEmailVerificationRepository
{
    Task<EmailVerificationCode?> GetLatestAsync(string normalizedEmail, CancellationToken cancellationToken);

    void Add(EmailVerificationCode code);
}

public interface IQuestRepository
{
    Task<IReadOnlyList<Quest>> GetForDateAsync(DateOnly date, CancellationToken cancellationToken);

    Task<IReadOnlyList<Quest>> GetWeeklyBetweenAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken);

    Task<Quest?> GetWithProblemAsync(int questId, CancellationToken cancellationToken);

    Task<IReadOnlyList<QuestProblem>> GetApprovedProblemsAsync(QuestKind kind, Difficulty? difficulty, int? weeklyLevel, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<int, DateOnly>> GetLastUseByProblemAsync(IEnumerable<int> problemIds, CancellationToken cancellationToken);

    void Add(Quest quest);
}

public interface IQuestProgressRepository
{
    Task<QuestSession?> GetSessionAsync(Guid userId, int questId, CancellationToken cancellationToken);
    void Add(QuestSession session);

    // Cronômetros correndo: abrir uma quest congela os das outras.
    Task<IReadOnlyList<QuestSession>> GetRunningSessionsAsync(Guid userId, CancellationToken cancellationToken);

    Task<(int Likes, bool LikedByMe)> GetLikesAsync(Guid userId, int questProblemId, CancellationToken cancellationToken);
    Task<QuestProblemLike?> GetLikeAsync(Guid userId, int questProblemId, CancellationToken cancellationToken);
    void Add(QuestProblemLike like);
    void Remove(QuestProblemLike like);

    Task<IReadOnlyList<QuestHintUnlock>> GetHintUnlocksAsync(Guid userId, int questId, CancellationToken cancellationToken);
    void Add(QuestHintUnlock unlock);

    Task<QuestCompletion?> GetCompletionAsync(Guid userId, int questId, CancellationToken cancellationToken);
    Task<IReadOnlyList<QuestCompletion>> GetCompletionsAsync(Guid userId, IEnumerable<int> questIds, CancellationToken cancellationToken);
    void Add(QuestCompletion completion);
}

public interface ISubmissionRepository
{
    void Add(Submission submission);

    // Apaga as submissões de treino de um jogador nestes problemas desde um instante (treino abandonado não conta).
    Task<int> RemoveTrainingAsync(Guid userId, IReadOnlyCollection<int> trainingProblemIds, DateTime sinceUtc, CancellationToken cancellationToken);
}

public interface ITerminalCommandRepository
{
    Task<IReadOnlyList<TerminalCommand>> ListAsync(CancellationToken cancellationToken);
}

public interface ILeagueRepository
{
    Task<LeagueWeek?> GetWeekContainingAsync(DateTime utc, CancellationToken cancellationToken);

    Task<LeagueWeek?> GetWeekAsync(int weekId, CancellationToken cancellationToken);

    Task<LeagueWeek?> GetLatestWeekAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<LeagueWeek>> GetOpenWeeksEndedByAsync(DateTime utc, CancellationToken cancellationToken);

    Task<bool> HasOpenWeekBeforeAsync(DateTime startsAt, CancellationToken cancellationToken);

    Task<LeagueWeek> GetOrCreateWeekAsync(DateTime startsAt, DateTime endsAt, CancellationToken cancellationToken);

    Task<LeagueGroupMember?> GetMemberAsync(int weekId, Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<LeagueGroupMember>> GetGroupMembersAsync(long groupId, CancellationToken cancellationToken);

    Task<IReadOnlyList<LeagueGroupMember>> GetMembersAsync(int weekId, IEnumerable<Guid> userIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<LeagueGroupMember>> GetGroupedMembersInLeagueAsync(int weekId, League league, CancellationToken cancellationToken);

    Task<IReadOnlyList<LeagueGroupMember>> GetUngroupedMembersAsync(int weekId, int minimumMatches, CancellationToken cancellationToken);

    Task<LeagueGroup?> FindOpenGroupAsync(int weekId, League league, int division, CancellationToken cancellationToken);

    Task<IReadOnlyList<LeagueGroup>> GetOpenGroupsAsync(int weekId, CancellationToken cancellationToken);

    Task<LeagueGroup?> GetGroupAsync(long groupId, CancellationToken cancellationToken);

    void Add(LeagueGroup group);
    void Add(LeagueGroupMember member);
}

public interface IShopRepository
{
    Task<IReadOnlyList<Item>> ListItemsAsync(ItemType? type, ItemSlot? slot, CancellationToken cancellationToken);

    Task<Item?> GetItemAsync(int itemId, CancellationToken cancellationToken);

    // Brindes de toda conta nova (as skins de nível 1).
    Task<IReadOnlyList<Item>> GetStarterItemsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<Item>> GetItemsAsync(IEnumerable<int> itemIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<InventoryItem>> GetInventoryAsync(Guid userId, CancellationToken cancellationToken);
    Task<bool> OwnsAsync(Guid userId, int itemId, CancellationToken cancellationToken);
    void Add(InventoryItem item);

    Task<IReadOnlyList<EquippedItem>> GetEquippedAsync(Guid userId, CancellationToken cancellationToken);
    void Add(EquippedItem equipped);
    void Remove(EquippedItem equipped);

    Task<IReadOnlyList<PetState>> GetPetsAsync(Guid userId, CancellationToken cancellationToken);

    Task<PetState?> GetPetAsync(Guid userId, int itemId, CancellationToken cancellationToken);
    void Add(PetState pet);
}

// Ofensiva, inbox e amigos.
public interface ISocialRepository
{
    Task<PlayerStreak?> GetStreakAsync(Guid userId, CancellationToken cancellationToken);
    void Add(PlayerStreak streak);

    Task<IReadOnlyList<InboxMessage>> GetInboxAsync(Guid userId, int take, CancellationToken cancellationToken);
    Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken);
    Task<InboxMessage?> GetMessageAsync(Guid userId, Guid messageId, CancellationToken cancellationToken);
    Task<IReadOnlyList<InboxMessage>> GetUnreadAsync(Guid userId, CancellationToken cancellationToken);
    void Add(InboxMessage message);

    Task<Friendship?> GetFriendshipAsync(Guid id, CancellationToken cancellationToken);
    Task<Friendship?> FindFriendshipAsync(Guid a, Guid b, CancellationToken cancellationToken);

    Task<PlayerSettings?> GetSettingsAsync(Guid userId, CancellationToken cancellationToken);
    void Add(PlayerSettings settings);
    Task<IReadOnlyList<Friendship>> GetFriendshipsAsync(Guid userId, CancellationToken cancellationToken);
    void Add(Friendship friendship);
    void Remove(Friendship friendship);

    // Todos os pets, rastreados: o lembrete de cuidado passa por eles.
    Task<IReadOnlyList<PetState>> GetAllPetsAsync(CancellationToken cancellationToken);
}
