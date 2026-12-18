using System.Collections.Concurrent;
using DevMania.Application.Common;

namespace DevMania.Application.Features.World;

/// <summary>Aparência do avatar para os outros jogadores: as camadas na ordem de desenho e o pet.</summary>
/// <param name="Layers">Ids dos itens equipados, na ordem de desenho (LayerOrder, seção 13.3), sem o pet.</param>
public sealed record AvatarAppearanceDto(IReadOnlyList<int> Layers, int? PetItemId, bool PetSad);

/// <summary>Um jogador dentro da Taberna. Posição em tiles do mapa (pode ter fração).</summary>
public sealed record TavernPlayerDto(Guid UserId, string DisplayName, double X, double Y, string Direction, bool Moving,
    AvatarAppearanceDto Appearance);

/// <summary>Evento PlayerMoved.</summary>
public sealed record TavernMoveDto(Guid UserId, double X, double Y, string Direction, bool Moving);

/// <summary>
/// Quem está na Taberna (seções 9.3 e 13.1): a única área multiplayer do mapa. Em memória, numa
/// instância só (como o MatchRegistry). O jogador é identificado pelo UserId do JWT; cada aba é uma
/// conexão, e ele só sai quando a última fecha. A posição é presa aos limites do mapa, e cada
/// jogador manda no máximo <see cref="MaxMovesPerSecond"/> movimentos por segundo (os outros são ignorados).
/// </summary>
public sealed class TavernPresence(GameCalendar calendar)
{
    /// <summary>Tamanho do mapa da Taberna, em tiles (taberna.json: 20×15).</summary>
    public const double Width = 20;
    public const double Height = 15;
    public const int MaxMovesPerSecond = 10;

    public static readonly IReadOnlySet<string> Directions = new HashSet<string> { "SE", "SW", "NE", "NW" };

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

    /// <summary>Entra (ou abre outra aba). Devolve quem já estava lá, sem o próprio jogador, e se é uma entrada nova.</summary>
    public (IReadOnlyList<TavernPlayerDto> Others, TavernPlayerDto Me, bool Joined) Join(Guid userId, string connectionId, string displayName,
        AvatarAppearanceDto appearance, double x, double y)
    {
        lock (sync)
        {
            var me = new TavernPlayerDto(userId, displayName, ClampX(x), ClampY(y), "SE", false, appearance);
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

    /// <summary>Movimento. Nulo se o jogador não está na Taberna ou mandou rápido demais.</summary>
    public TavernMoveDto? Move(Guid userId, double x, double y, string direction, bool moving)
    {
        if (!Directions.Contains(direction))
        {
            throw AppException.Validation("invalid_direction", "Direção inválida (SE, SW, NE ou NW).");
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

    /// <summary>Fechou uma conexão. Devolve o jogador se era a última (ele saiu da Taberna).</summary>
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
