using System.Collections.Concurrent;
using DevMania.Application.Common;

namespace DevMania.Application.Features.World;

public sealed record AvatarAppearanceDto(string Skin, string? Pet, bool PetSad);

public sealed record TavernPlayerDto(Guid UserId, string DisplayName, double X, double Y, string Direction, bool Moving,
    AvatarAppearanceDto Appearance);

public sealed record TavernMoveDto(Guid UserId, double X, double Y, string Direction, bool Moving);

public sealed class TavernPresence(GameCalendar calendar)
{
    // Tamanho de frontend/public/game/maps/taberna.tmj, em tiles.
    public const double Width = 20;
    public const double Height = 14;
    public const int MaxMovesPerSecond = 10;

    public static readonly IReadOnlySet<string> Directions = new HashSet<string> { "baixo", "esquerda", "direita", "cima" };

    private static readonly TimeSpan MinMoveInterval = TimeSpan.FromMilliseconds(1000.0 / MaxMovesPerSecond);

    private readonly ConcurrentDictionary<Guid, Entry> players = new();
    private readonly object sync = new();

    private sealed class Entry(TavernPlayerDto player)
    {
        public TavernPlayerDto Player { get; set; } = player;
        public HashSet<string> Connections { get; } = [];
        public DateTime LastMoveAt { get; set; } = DateTime.MinValue;
    }

    public int Count => players.Count;

    public (IReadOnlyList<TavernPlayerDto> Others, TavernPlayerDto Me, bool Joined) Join(Guid userId, string connectionId, string displayName,
        AvatarAppearanceDto appearance, double x, double y)
    {
        lock (sync)
        {
            var me = new TavernPlayerDto(userId, displayName, ClampX(x), ClampY(y), "baixo", false, appearance);
            var joined = !players.TryGetValue(userId, out var entry);
            if (joined)
            {
                entry = new Entry(me);
                players[userId] = entry;
            }
            else
            {
                entry!.Player = me;
            }

            entry.Connections.Add(connectionId);
            var others = players.Values.Where(e => e.Player.UserId != userId).Select(e => e.Player).OrderBy(p => p.DisplayName).ToList();
            return (others, me, joined);
        }
    }

    public TavernMoveDto? Move(Guid userId, double x, double y, string direction, bool moving)
    {
        if (!Directions.Contains(direction))
        {
            throw AppException.Validation("invalid_direction", "Direção inválida (baixo, esquerda, direita ou cima).");
        }

        if (double.IsNaN(x) || double.IsNaN(y) || double.IsInfinity(x) || double.IsInfinity(y))
        {
            throw AppException.Validation("invalid_position", "Posição inválida.");
        }

        lock (sync)
        {
            if (!players.TryGetValue(userId, out var entry))
            {
                return null;
            }

            var now = calendar.UtcNow;
            if (now - entry.LastMoveAt < MinMoveInterval)
            {
                return null;
            }

            entry.LastMoveAt = now;
            entry.Player = entry.Player with { X = ClampX(x), Y = ClampY(y), Direction = direction, Moving = moving };
            return new TavernMoveDto(userId, entry.Player.X, entry.Player.Y, direction, moving);
        }
    }

    public Guid? Leave(Guid userId, string connectionId)
    {
        lock (sync)
        {
            if (!players.TryGetValue(userId, out var entry))
            {
                return null;
            }

            entry.Connections.Remove(connectionId);
            if (entry.Connections.Count > 0)
            {
                return null;
            }

            players.TryRemove(userId, out _);
            return userId;
        }
    }

    public IReadOnlyList<TavernPlayerDto> All() => players.Values.Select(e => e.Player).ToList();

    private static double ClampX(double x) => Math.Clamp(x, 0, Width - 0.01);
    private static double ClampY(double y) => Math.Clamp(y, 0, Height - 0.01);
}
