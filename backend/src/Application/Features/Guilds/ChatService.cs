using System.Collections.Concurrent;
using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.World;
using DevMania.Domain.Entities;

namespace DevMania.Application.Features.Guilds;

// Uma mensagem por segundo por jogador, em todos os canais.
public sealed class ChatThrottle(GameCalendar calendar)
{
    public static readonly TimeSpan MinInterval = TimeSpan.FromSeconds(1);
    private readonly ConcurrentDictionary<Guid, DateTime> last = new();

    public bool TryPass(Guid userId)
    {
        var now = calendar.UtcNow;
        while (true)
        {
            if (!last.TryGetValue(userId, out var previous))
            {
                if (last.TryAdd(userId, now)) return true;
                continue;
            }

            if (now - previous < MinInterval) return false;
            if (last.TryUpdate(userId, now, previous)) return true;
        }
    }
}

// Chat das salas da Taberna ("taberna:<tema>" e o Geral) e do clã ("guild:<id>").
public sealed class ChatService(IChatRepository chat, IGuildRepository guilds, IPlayerRepository players, IUnitOfWork unitOfWork,
    ChatThrottle throttle, GameCalendar calendar, HouseChatStore? houses = null)
{
    public const string GuildPrefix = "guild:";
    public const int HistorySize = 50;

    public static string GuildChannel(Guid guildId) => $"{GuildPrefix}{guildId}";

    public async Task<IReadOnlyList<ChatLineDto>> HistoryAsync(Guid userId, string channel, CancellationToken cancellationToken)
    {
        await EnsureAccessAsync(userId, channel, cancellationToken);
        var messages = await chat.GetRecentAsync(channel, HistorySize, cancellationToken);
        var cards = await players.GetCardsAsync(messages.Select(m => m.UserId).Distinct(), cancellationToken);
        return messages.Select(m => ToDto(m, cards.GetValueOrDefault(m.UserId)?.DisplayName)).ToList();
    }

    public async Task<ChatLineDto> SendAsync(Guid userId, string channel, string? text, CancellationToken cancellationToken)
    {
        await EnsureAccessAsync(userId, channel, cancellationToken);
        if (!throttle.TryPass(userId))
        {
            throw new AppException(AppErrorKind.TooManyRequests, "chat_too_fast", "Calma: uma mensagem por segundo.");
        }

        var message = ChatMessage.Create(channel, userId, text ?? string.Empty, calendar.UtcNow);
        chat.Add(message);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var name = (await players.GetCardsAsync([userId], cancellationToken)).GetValueOrDefault(userId)?.DisplayName;
        return ToDto(message, name);
    }

    // Chat de uma casa: mesmas regras (200 caracteres, 1 por segundo), mas só em memória. Quem chama garante que o jogador está na sala.
    public async Task<ChatLineDto> SendRoomAsync(Guid userId, string room, string? text, CancellationToken cancellationToken)
    {
        if (houses is null || !room.StartsWith(WorldPresence.HousePrefix, StringComparison.Ordinal))
        {
            throw AppException.Validation("invalid_channel", "Canal de chat desconhecido.");
        }

        if (!throttle.TryPass(userId))
        {
            throw new AppException(AppErrorKind.TooManyRequests, "chat_too_fast", "Calma: uma mensagem por segundo.");
        }

        var message = ChatMessage.Create(room, userId, text ?? string.Empty, calendar.UtcNow);
        var name = (await players.GetCardsAsync([userId], cancellationToken)).GetValueOrDefault(userId)?.DisplayName;
        var line = new ChatLineDto(houses.NextId(), room, userId, name ?? "Jogador", message.Text, message.CreatedAt);
        houses.Add(line);
        return line;
    }

    private async Task EnsureAccessAsync(Guid userId, string channel, CancellationToken cancellationToken)
    {
        if (WorldPresence.IsTavernChannel(channel))
        {
            return;
        }

        if (channel.StartsWith(GuildPrefix, StringComparison.Ordinal) && Guid.TryParse(channel[GuildPrefix.Length..], out var guildId))
        {
            var membership = await guilds.GetMembershipAsync(userId, cancellationToken);
            if (membership?.GuildId == guildId)
            {
                return;
            }

            throw AppException.Forbidden("not_guild_member", "Só os membros da guilda leem este chat.");
        }

        throw AppException.Validation("invalid_channel", "Canal de chat desconhecido.");
    }

    private static ChatLineDto ToDto(ChatMessage m, string? name) =>
        new(m.Id, m.Channel, m.UserId, name ?? "Jogador", m.Text, m.CreatedAt);
}
