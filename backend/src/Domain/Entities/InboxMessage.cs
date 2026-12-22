using DevMania.Domain.Enums;

namespace DevMania.Domain.Entities;

public class InboxMessage
{
    public const int TitleMaxLength = 120;
    public const int BodyMaxLength = 1000;

    private InboxMessage()
    {
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public InboxKind Kind { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;

    // FriendInvite: id da amizade. HouseInvite: id do anfitrião. GuildInvite: id do convite. Os demais: nulo.
    public Guid? RefId { get; private set; }

    // Recompensa da guilda (ouro) e prêmio do torneio (joias).
    public int? Amount { get; private set; }
    public Currency? Currency { get; private set; }

    public WeeklyOutcome? WeekOutcome { get; private set; }

    // PetCare: o item do pet.
    public int? ItemId { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? ReadAt { get; private set; }

    public static InboxMessage Create(Guid userId, InboxKind kind, string title, string body, DateTime nowUtc, Guid? refId = null)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("A mensagem precisa de título.", nameof(title));
        }

        return new InboxMessage
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Kind = kind,
            Title = title.Length > TitleMaxLength ? title[..TitleMaxLength] : title,
            Body = body.Length > BodyMaxLength ? body[..BodyMaxLength] : body,
            RefId = refId,
            CreatedAt = nowUtc
        };
    }

    public InboxMessage WithReward(int amount, Currency currency)
    {
        Amount = amount;
        Currency = currency;
        return this;
    }

    public InboxMessage WithOutcome(WeeklyOutcome outcome)
    {
        WeekOutcome = outcome;
        return this;
    }

    public InboxMessage WithItem(int itemId)
    {
        ItemId = itemId;
        return this;
    }

    public void MarkRead(DateTime nowUtc) => ReadAt ??= nowUtc;
}
