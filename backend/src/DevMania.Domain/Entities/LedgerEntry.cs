using DevMania.Domain.Enums;

namespace DevMania.Domain.Entities;

/// <summary>
/// Lançamento do livro-razão (tabela LedgerEntries, seção 6.2). Imutável: correções viram
/// novos lançamentos. Só é criado por <see cref="PlayerProfile.Post"/>.
/// </summary>
public class LedgerEntry
{
    private LedgerEntry()
    {
    }

    internal LedgerEntry(Guid userId, Currency currency, int amount, LedgerReason reason, string? refType, string? refId, int balanceAfter, DateTime createdAt)
    {
        UserId = userId;
        Currency = currency;
        Amount = amount;
        Reason = reason;
        RefType = refType;
        RefId = refId;
        BalanceAfter = balanceAfter;
        CreatedAt = createdAt;
    }

    public long Id { get; private set; }
    public Guid UserId { get; private set; }
    public Currency Currency { get; private set; }
    public int Amount { get; private set; }
    public LedgerReason Reason { get; private set; }

    /// <summary>Tipo da referência, como "Quest" ou "QuestHint".</summary>
    public string? RefType { get; private set; }

    public string? RefId { get; private set; }

    /// <summary>Saldo da moeda logo depois deste lançamento, para auditoria.</summary>
    public int BalanceAfter { get; private set; }

    public DateTime CreatedAt { get; private set; }
}
