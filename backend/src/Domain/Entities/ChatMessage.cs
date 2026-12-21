namespace DevMania.Domain.Entities;

// Mensagem das salas da Taberna ("taberna:<tema>") e do chat do clã ("guild:<id>").
public class ChatMessage
{
    public const int TextMax = 200;
    public const int ChannelMax = 60;

    private ChatMessage()
    {
    }

    public static ChatMessage Create(string channel, Guid userId, string text, DateTime nowUtc)
    {
        text = (text ?? string.Empty).Trim();
        if (text.Length == 0)
        {
            throw new Common.DomainException("Escreva a mensagem.", "empty_message");
        }

        return new ChatMessage
        {
            Channel = channel,
            UserId = userId,
            Text = text.Length > TextMax ? text[..TextMax] : text,
            CreatedAt = nowUtc
        };
    }

    public long Id { get; private set; }
    public string Channel { get; private set; } = string.Empty;
    public Guid UserId { get; private set; }
    public string Text { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
}
