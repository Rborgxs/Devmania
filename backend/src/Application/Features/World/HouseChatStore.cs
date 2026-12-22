using System.Collections.Concurrent;
using DevMania.Application.Dtos;

namespace DevMania.Application.Features.World;

// Chat das casas ("casa:<dono>"): só em memória, as últimas 50 linhas; some quando a casa esvazia.
public sealed class HouseChatStore
{
    public const int HistorySize = 50;

    private readonly ConcurrentDictionary<string, List<ChatLineDto>> rooms = new();
    private long lastId;

    public long NextId() => Interlocked.Increment(ref lastId);

    public void Add(ChatLineDto line)
    {
        var list = rooms.GetOrAdd(line.Channel, _ => []);
        lock (list)
        {
            list.Add(line);
            if (list.Count > HistorySize) list.RemoveRange(0, list.Count - HistorySize);
        }
    }

    public IReadOnlyList<ChatLineDto> History(string room)
    {
        if (!rooms.TryGetValue(room, out var list)) return [];
        lock (list) return list.ToList();
    }

    public void Clear(string room) => rooms.TryRemove(room, out _);
}
