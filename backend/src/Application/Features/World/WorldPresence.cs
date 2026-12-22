using System.Collections.Concurrent;
using DevMania.Application.Common;

namespace DevMania.Application.Features.World;

public sealed record AvatarAppearanceDto(string Skin, string? Pet, bool PetSad);

// JoinedAt: a primeira entrada na sala atual ("chegou às 09:12" na casa).
public sealed record TavernPlayerDto(Guid UserId, string DisplayName, double X, double Y, string Direction, bool Moving,
    AvatarAppearanceDto Appearance, DateTime JoinedAt);

public sealed record TavernMoveDto(Guid UserId, double X, double Y, string Direction, bool Moving);

// Quem está em cada sala multiplayer do mapa: a Taberna e as casas ("casa:<anfitrião>"). Posições em tiles.
public sealed class WorldPresence(GameCalendar calendar)
{
    public const string Tavern = "taberna";
    public const string TavernPrefix = "taberna:";
    public const string HousePrefix = "casa:";
    // Canal de chat de todos que estão em qualquer sala da Taberna. Não é sala de presença.
    public const string TavernGeneral = "taberna:geral";
    public const int MaxMovesPerSecond = 10;

    // Salas por tema da Taberna ("taberna:<tema>").
    public static readonly IReadOnlyDictionary<string, string> TavernThemes = new Dictionary<string, string>
    {
        ["javascript"] = "JavaScript",
        ["html-css"] = "HTML e CSS",
        ["carreira"] = "Carreira",
        ["papo"] = "Papo livre"
    };

    public static readonly IReadOnlySet<string> Directions = new HashSet<string> { "baixo", "esquerda", "direita", "cima" };

    private static readonly TimeSpan MinMoveInterval = TimeSpan.FromMilliseconds(1000.0 / MaxMovesPerSecond);

    private readonly ConcurrentDictionary<Guid, Entry> players = new();
    private readonly object sync = new();

    private sealed class Entry(string room, TavernPlayerDto player)
    {
        public string Room { get; set; } = room;
        public TavernPlayerDto Player { get; set; } = player;
        public HashSet<string> Connections { get; } = [];
        public DateTime LastMoveAt { get; set; } = DateTime.MinValue;
    }

    // Tamanho de cada sala (frontend/public/game/maps/taberna.tmj e casa.tmj), em tiles.
    public static bool IsTavernChannel(string? channel) => channel == TavernGeneral || IsTavern(channel);

    public static (double Width, double Height) SizeOf(string room) => IsTavern(room) ? (20, 14) : (18, 14);

    public static bool IsTavern(string? room) =>
        room is not null && room.StartsWith(TavernPrefix, StringComparison.Ordinal) && TavernThemes.ContainsKey(room[TavernPrefix.Length..]);

    // "taberna:<tema>" ou "casa:<guid>"; devolve o anfitrião da casa.
    public static bool TryParse(string? room, out Guid? host)
    {
        host = null;
        if (IsTavern(room)) return true;
        if (room is not null && room.StartsWith(HousePrefix, StringComparison.Ordinal) && Guid.TryParse(room[HousePrefix.Length..], out var id))
        {
            host = id;
            return true;
        }
        return false;
    }

    public int Count(string room) => players.Values.Count(e => e.Room == room);

    public string? RoomOf(Guid userId) => players.TryGetValue(userId, out var entry) ? entry.Room : null;

    public TavernPlayerDto? PlayerOf(Guid userId) => players.TryGetValue(userId, out var entry) ? entry.Player : null;

    // Entrar numa sala tira o jogador da anterior (Previous), que precisa saber que ele saiu.
    public (IReadOnlyList<TavernPlayerDto> Others, TavernPlayerDto Me, bool Joined, string? Previous) Join(
        string room, Guid userId, string connectionId, string displayName, AvatarAppearanceDto appearance, double x, double y)
    {
        lock (sync)
        {
            var me = new TavernPlayerDto(userId, displayName, ClampX(room, x), ClampY(room, y), "baixo", false, appearance, calendar.UtcNow);
            string? previous = null;
            var joined = true;
            if (players.TryGetValue(userId, out var entry))
            {
                if (entry.Room == room)
                {
                    joined = false;
                    me = me with { JoinedAt = entry.Player.JoinedAt };
                }
                else previous = entry.Room;
                entry.Room = room;
                entry.Player = me;
            }
            else
            {
                entry = new Entry(room, me);
                players[userId] = entry;
            }

            entry.Connections.Add(connectionId);
            var others = players.Values.Where(e => e.Room == room && e.Player.UserId != userId).Select(e => e.Player).OrderBy(p => p.DisplayName).ToList();
            return (others, me, joined, previous);
        }
    }

    public (string Room, TavernMoveDto Move)? Move(Guid userId, double x, double y, string direction, bool moving)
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
            entry.Player = entry.Player with { X = ClampX(entry.Room, x), Y = ClampY(entry.Room, y), Direction = direction, Moving = moving };
            return (entry.Room, new TavernMoveDto(userId, entry.Player.X, entry.Player.Y, direction, moving));
        }
    }

    // Sai quando a última aba do jogador fecha; devolve a sala de onde saiu.
    public string? Leave(Guid userId, string connectionId)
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
            return entry.Room;
        }
    }

    private static double ClampX(string room, double x) => Math.Clamp(x, 0, SizeOf(room).Width - 0.01);
    private static double ClampY(string room, double y) => Math.Clamp(y, 0, SizeOf(room).Height - 0.01);
}
