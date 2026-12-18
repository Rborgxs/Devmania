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

    // Convite de amigo: o id da amizade.
    public Guid? RefId { get; private set; }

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

    public void MarkRead(DateTime nowUtc) => ReadAt ??= nowUtc;
}
