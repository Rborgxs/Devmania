using DevMania.Domain.Enums;

namespace DevMania.Domain.Entities;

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

    public string? RefType { get; private set; }

    public string? RefId { get; private set; }

    public int BalanceAfter { get; private set; }

    public DateTime CreatedAt { get; private set; }
}
