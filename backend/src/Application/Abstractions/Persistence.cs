using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Abstractions;

/// <summary>
/// Unidade de trabalho. A Infrastructure implementa com o DbContext; a Application não
/// conhece o EF Core.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Grava as mudanças. Uma violação de índice único vira
    /// <see cref="Common.UniqueConstraintViolationException"/>.
    /// </summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>Descarta o que foi carregado ou alterado e ainda não foi gravado.</summary>
    void ClearTracking();

    /// <summary>
    /// Executa a operação numa transação do banco. Em conflito de concorrência (campo Version),
    /// desfaz, descarta o que foi carregado e tenta de novo; por isso a operação deve ler os
    /// dados de dentro do delegate. Esgotadas as tentativas, lança ConcurrencyConflictException.
    /// </summary>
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

    /// <summary>Nome e avatar (a imagem do mestre) de vários jogadores, para os rankings.</summary>
    Task<IReadOnlyDictionary<Guid, PlayerCard>> GetCardsAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken);

    /// <summary>Ratings por modo de vários jogadores; quem não tem linha num modo fica sem a chave.</summary>
    Task<IReadOnlyDictionary<Guid, IReadOnlyDictionary<GameMode, int>>> GetRatingsAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, PlayerLeague>> GetLeaguesAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken);

    /// <summary>Quem está numa liga agora (o Cristal inteiro, no ranking global).</summary>
    Task<IReadOnlyList<Guid>> GetUserIdsInLeagueAsync(League league, CancellationToken cancellationToken);
}

/// <summary>Como um jogador aparece nas listas: nome de exibição e avatar.</summary>
public sealed record PlayerCard(Guid UserId, string DisplayName, string? AvatarUrl);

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
    /// <summary>Código mais recente pedido para o e-mail (já normalizado).</summary>
    Task<EmailVerificationCode?> GetLatestAsync(string normalizedEmail, CancellationToken cancellationToken);

    void Add(EmailVerificationCode code);
}

public interface IQuestRepository
{
    /// <summary>Quests de uma data, com o problema (sem testes).</summary>
    Task<IReadOnlyList<Quest>> GetForDateAsync(DateOnly date, CancellationToken cancellationToken);

    /// <summary>Desafios semanais entre duas datas (inclusive), com o problema.</summary>
    Task<IReadOnlyList<Quest>> GetWeeklyBetweenAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken);

    /// <summary>Quest com o problema completo: testes, código inicial e dicas.</summary>
    Task<Quest?> GetWithProblemAsync(int questId, CancellationToken cancellationToken);

    /// <summary>Problemas aprovados de um tipo, filtrados pela dificuldade (diária) ou pelo nível (semanal).</summary>
    Task<IReadOnlyList<QuestProblem>> GetApprovedProblemsAsync(QuestKind kind, Difficulty? difficulty, int? weeklyLevel, CancellationToken cancellationToken);

    /// <summary>Última data em que cada problema virou quest, para a rotação.</summary>
    Task<IReadOnlyDictionary<int, DateOnly>> GetLastUseByProblemAsync(IEnumerable<int> problemIds, CancellationToken cancellationToken);

    void Add(Quest quest);
}

public interface IQuestProgressRepository
{
    Task<QuestSession?> GetSessionAsync(Guid userId, int questId, CancellationToken cancellationToken);
    void Add(QuestSession session);

    Task<IReadOnlyList<QuestHintUnlock>> GetHintUnlocksAsync(Guid userId, int questId, CancellationToken cancellationToken);
    void Add(QuestHintUnlock unlock);

    Task<QuestCompletion?> GetCompletionAsync(Guid userId, int questId, CancellationToken cancellationToken);
    Task<IReadOnlyList<QuestCompletion>> GetCompletionsAsync(Guid userId, IEnumerable<int> questIds, CancellationToken cancellationToken);
    void Add(QuestCompletion completion);
}

public interface ISubmissionRepository
{
    void Add(Submission submission);
}

public interface ITerminalCommandRepository
{
    Task<IReadOnlyList<TerminalCommand>> ListAsync(CancellationToken cancellationToken);
}

/// <summary>Semanas, grupos e participações da liga (seção 5.4).</summary>
public interface ILeagueRepository
{
    /// <summary>Semana com StartsAt &lt;= utc &lt; EndsAt.</summary>
    Task<LeagueWeek?> GetWeekContainingAsync(DateTime utc, CancellationToken cancellationToken);

    Task<LeagueWeek?> GetWeekAsync(int weekId, CancellationToken cancellationToken);

    /// <summary>A semana que começou por último.</summary>
    Task<LeagueWeek?> GetLatestWeekAsync(CancellationToken cancellationToken);

    /// <summary>Semanas abertas com EndsAt &lt;= utc, da mais antiga para a mais nova.</summary>
    Task<IReadOnlyList<LeagueWeek>> GetOpenWeeksEndedByAsync(DateTime utc, CancellationToken cancellationToken);

    /// <summary>Há semana aberta que começou antes de <paramref name="startsAt"/> (ainda não fechada pelo job)?</summary>
    Task<bool> HasOpenWeekBeforeAsync(DateTime startsAt, CancellationToken cancellationToken);

    /// <summary>
    /// Cria a semana se ainda não existe uma com o mesmo início (índice único) e devolve a gravada.
    /// Grava na hora, fora da unidade de trabalho: duas requisições ao mesmo tempo não falham.
    /// </summary>
    Task<LeagueWeek> GetOrCreateWeekAsync(DateTime startsAt, DateTime endsAt, CancellationToken cancellationToken);

    /// <summary>Participação do jogador na semana, com o grupo.</summary>
    Task<LeagueGroupMember?> GetMemberAsync(int weekId, Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<LeagueGroupMember>> GetGroupMembersAsync(long groupId, CancellationToken cancellationToken);

    /// <summary>Participações de vários jogadores na semana.</summary>
    Task<IReadOnlyList<LeagueGroupMember>> GetMembersAsync(int weekId, IEnumerable<Guid> userIds, CancellationToken cancellationToken);

    /// <summary>Membros da semana que estão em grupos de uma liga (todos os grupos do Cristal, no ranking global).</summary>
    Task<IReadOnlyList<LeagueGroupMember>> GetGroupedMembersInLeagueAsync(int weekId, League league, CancellationToken cancellationToken);

    /// <summary>Linhas da semana ainda sem grupo e sem resultado; com <paramref name="minimumMatches"/>, só quem já jogou isso.</summary>
    Task<IReadOnlyList<LeagueGroupMember>> GetUngroupedMembersAsync(int weekId, int minimumMatches, CancellationToken cancellationToken);

    /// <summary>Primeiro grupo aberto e com vaga da divisão na semana.</summary>
    Task<LeagueGroup?> FindOpenGroupAsync(int weekId, League league, int division, CancellationToken cancellationToken);

    /// <summary>Grupos ainda não fechados da semana.</summary>
    Task<IReadOnlyList<LeagueGroup>> GetOpenGroupsAsync(int weekId, CancellationToken cancellationToken);

    Task<LeagueGroup?> GetGroupAsync(long groupId, CancellationToken cancellationToken);

    void Add(LeagueGroup group);
    void Add(LeagueGroupMember member);
}

/// <summary>Catálogo, inventário e equipamento (seção 11.5).</summary>
public interface IShopRepository
{
    /// <summary>Itens à venda, com filtros opcionais.</summary>
    Task<IReadOnlyList<Item>> ListItemsAsync(ItemType? type, ItemSlot? slot, CancellationToken cancellationToken);

    Task<Item?> GetItemAsync(int itemId, CancellationToken cancellationToken);

    /// <summary>Itens pelos ids, inclusive os que saíram de venda.</summary>
    Task<IReadOnlyList<Item>> GetItemsAsync(IEnumerable<int> itemIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<InventoryItem>> GetInventoryAsync(Guid userId, CancellationToken cancellationToken);
    Task<bool> OwnsAsync(Guid userId, int itemId, CancellationToken cancellationToken);
    void Add(InventoryItem item);

    Task<IReadOnlyList<EquippedItem>> GetEquippedAsync(Guid userId, CancellationToken cancellationToken);
    void Add(EquippedItem equipped);
    void Remove(EquippedItem equipped);

    /// <summary>Pets do jogador com o estado de cuidado (rastreados, para alterar).</summary>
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
    Task<IReadOnlyList<Friendship>> GetFriendshipsAsync(Guid userId, CancellationToken cancellationToken);
    void Add(Friendship friendship);
    void Remove(Friendship friendship);

    // Todos os pets, rastreados: o lembrete de cuidado passa por eles.
    Task<IReadOnlyList<PetState>> GetAllPetsAsync(CancellationToken cancellationToken);
}
