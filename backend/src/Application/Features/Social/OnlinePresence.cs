using System.Collections.Concurrent;
using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Features.Duels;

namespace DevMania.Application.Features.Social;

public enum FriendPresence
{
    Online = 1,
    InDuel = 2,
    Offline = 3
}

// Quem está conectado em algum hub agora (conta as conexões: várias abas contam como uma pessoa).
public sealed class OnlinePresence
{
    private readonly ConcurrentDictionary<Guid, int> counts = new();

    public void Connected(Guid userId) => counts.AddOrUpdate(userId, 1, (_, n) => n + 1);

    // Devolve true quando a última conexão do jogador caiu.
    public bool Disconnected(Guid userId)
    {
        while (true)
        {
            if (!counts.TryGetValue(userId, out var n)) return true;
            if (n <= 1 ? counts.TryRemove(new KeyValuePair<Guid, int>(userId, n)) : counts.TryUpdate(userId, n - 1, n))
            {
                return n <= 1;
            }
        }
    }

    public bool IsOnline(Guid userId) => counts.ContainsKey(userId);
}

// Status de um jogador para os amigos: em duelo (partida ativa) > online (conectado) > offline.
public sealed class PresenceService(OnlinePresence online, MatchRegistry registry, IPlayerRepository players, IUnitOfWork unitOfWork,
    GameCalendar calendar)
{
    public FriendPresence StatusOf(Guid userId) =>
        registry.ActiveMatchOf(userId) is not null ? FriendPresence.InDuel
        : online.IsOnline(userId) ? FriendPresence.Online
        : FriendPresence.Offline;

    public void Connected(Guid userId) => online.Connected(userId);

    public async Task DisconnectedAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (!online.Disconnected(userId)) return;
        var profile = await players.GetProfileAsync(userId, cancellationToken);
        if (profile is null) return;
        profile.MarkSeen(calendar.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
