using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Abstractions;

public sealed record QuestRef(int Id, string Title, QuestKind Kind, Difficulty? Difficulty);

public sealed record MatchRef(Guid Id, GameMode Mode, MatchKind Kind, Guid? WinnerId);

public sealed record GuildRef(string Name, string Tag);

// Consultas só de leitura da Home (Tesouro, perfil e calendário da ofensiva).
public interface IPlayerOverviewQueries
{
    Task<IReadOnlyList<LedgerEntry>> GetLedgerAsync(Guid userId, Currency? currency, int skip, int take, CancellationToken cancellationToken);
    Task<int> CountLedgerAsync(Guid userId, Currency? currency, CancellationToken cancellationToken);
    Task<IReadOnlyList<DateTime>> GetStreakRewardTimesAsync(Guid userId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);

    Task<IReadOnlyList<QuestRef>> GetQuestsAsync(IEnumerable<int> questIds, CancellationToken cancellationToken);
    Task<IReadOnlyList<MatchRef>> GetMatchesAsync(IEnumerable<Guid> matchIds, CancellationToken cancellationToken);
    Task<IReadOnlyDictionary<int, string>> GetItemNamesAsync(IEnumerable<int> itemIds, CancellationToken cancellationToken);

    Task<(int Wins, int Losses)> CountRankedResultsAsync(Guid userId, CancellationToken cancellationToken);
    Task<int> CountQuestsSolvedAsync(Guid userId, CancellationToken cancellationToken);
    Task<string?> GetGuildTagAsync(Guid userId, CancellationToken cancellationToken);
    Task<GuildRef?> GetGuildAsync(Guid userId, CancellationToken cancellationToken);

    // Amistosos encerrados entre os dois: vitórias de cada um.
    Task<(int AWins, int BWins)> CountFriendlyResultsAsync(Guid a, Guid b, CancellationToken cancellationToken);
}
