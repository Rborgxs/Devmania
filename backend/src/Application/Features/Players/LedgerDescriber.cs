using DevMania.Application.Abstractions;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Features.Players;

// Motivo legível de cada lançamento do livro-razão, com o nome da quest, da partida ou do item quando existe.
public sealed class LedgerDescriber(IPlayerOverviewQueries queries)
{
    public async Task<IReadOnlyList<string>> DescribeAsync(Guid userId, IReadOnlyList<LedgerEntry> entries, CancellationToken cancellationToken)
    {
        var questIds = entries
            .Where(e => e.Reason is LedgerReason.QuestReward or LedgerReason.HintPurchase)
            .Select(e => QuestIdOf(e.RefId))
            .OfType<int>()
            .Distinct()
            .ToList();
        var matchIds = entries
            .Where(e => e.Reason == LedgerReason.DuelReward)
            .Select(e => Guid.TryParse(e.RefId, out var id) ? id : (Guid?)null)
            .OfType<Guid>()
            .Distinct()
            .ToList();
        var itemIds = entries
            .Where(e => e.Reason == LedgerReason.ItemPurchase)
            .Select(e => int.TryParse(e.RefId, out var id) ? id : (int?)null)
            .OfType<int>()
            .Distinct()
            .ToList();

        var quests = questIds.Count == 0 ? [] : (await queries.GetQuestsAsync(questIds, cancellationToken)).ToDictionary(q => q.Id);
        var matches = matchIds.Count == 0 ? [] : (await queries.GetMatchesAsync(matchIds, cancellationToken)).ToDictionary(m => m.Id);
        var items = itemIds.Count == 0 ? new Dictionary<int, string>() : await queries.GetItemNamesAsync(itemIds, cancellationToken);

        return entries.Select(e => Describe(userId, e, quests, matches, items)).ToList();
    }

    private static string Describe(Guid userId, LedgerEntry entry, IReadOnlyDictionary<int, QuestRef> quests,
        IReadOnlyDictionary<Guid, MatchRef> matches, IReadOnlyDictionary<int, string> items)
    {
        switch (entry.Reason)
        {
            case LedgerReason.QuestReward:
                return QuestIdOf(entry.RefId) is { } questId && quests.TryGetValue(questId, out var quest)
                    ? quest.Kind == QuestKind.Weekly ? $"Desafio semanal: {quest.Title}" : $"Quest {DifficultyLabel(quest.Difficulty)}: {quest.Title}"
                    : "Recompensa de quest";
            case LedgerReason.HintPurchase:
                return QuestIdOf(entry.RefId) is { } hintQuest && quests.TryGetValue(hintQuest, out var hinted)
                    ? $"Dica comprada: {hinted.Title}"
                    : "Dica comprada";
            case LedgerReason.DuelReward:
                if (Guid.TryParse(entry.RefId, out var matchId) && matches.TryGetValue(matchId, out var match))
                {
                    var outcome = match.WinnerId == userId ? "Vitória" : "Derrota";
                    return $"{outcome} no duelo ({match.Mode})";
                }

                return "Recompensa de duelo";
            case LedgerReason.StreakReward:
                return int.TryParse(entry.RefId, out var days) ? $"Ofensiva de {days} dias" : "Ofensiva";
            case LedgerReason.ItemPurchase:
                return int.TryParse(entry.RefId, out var itemId) && items.TryGetValue(itemId, out var name)
                    ? $"Compra na loja: {name}"
                    : "Compra na loja";
            default:
                return Label(entry.Reason);
        }
    }

    public static string Label(LedgerReason reason) => reason switch
    {
        LedgerReason.SignupBonus => "Bônus de boas-vindas",
        LedgerReason.QuestReward => "Recompensa de quest",
        LedgerReason.HintPurchase => "Dica comprada",
        LedgerReason.DuelReward => "Recompensa de duelo",
        LedgerReason.ItemPurchase => "Compra na loja",
        LedgerReason.DevGrant => "Ajuste",
        LedgerReason.PetFood => "Comida para o pet",
        LedgerReason.StreakReward => "Ofensiva",
        LedgerReason.TrainingPurchase => "Treino na Academia",
        LedgerReason.GuildCreation => "Guilda criada",
        LedgerReason.GuildReward => "Recompensa da guilda",
        LedgerReason.TournamentPrize => "Prêmio do torneio",
        _ => reason.ToString()
    };

    private static string DifficultyLabel(Difficulty? difficulty) => difficulty switch
    {
        Difficulty.Easy => "fácil",
        Difficulty.Medium => "média",
        Difficulty.Hard => "difícil",
        _ => "do dia"
    };

    // Quest: "42"; dica: "42:1" (quest e ordem da dica).
    private static int? QuestIdOf(string? refId) =>
        refId is not null && int.TryParse(refId.Split(':')[0], out var id) ? id : null;
}
