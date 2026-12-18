using System.Collections.Concurrent;
using DevMania.Application.Abstractions;
using DevMania.Application.Dtos;
using DevMania.Domain.Duels;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Application.Features.Duels;

/// <summary>Nome e avatar de um jogador na tela do duelo.</summary>
public sealed record DuelPlayerInfo(string DisplayName, string? AvatarUrl);

/// <summary>
/// Partida ao vivo em memória (seção 9.4): a máquina de estados, o problema atual, o chat e o que
/// já foi sorteado. Toda alteração passa pelo <see cref="Gate"/>, um por partida.
/// </summary>
public sealed class LiveMatch(DuelMatch match, GameMode mode, string backgroundId, IReadOnlyDictionary<Guid, DuelPlayerInfo> info,
    IReadOnlySet<int> recentProblemIds, IReadOnlyList<int>? placementProblemIds)
{
    public const int ChatKept = 30;

    public DuelMatch Match { get; } = match;
    public GameMode Mode { get; } = mode;
    public string BackgroundId { get; } = backgroundId;
    public IReadOnlyDictionary<Guid, DuelPlayerInfo> Info { get; } = info;

    /// <summary>Últimos desafios dos dois jogadores: não são sorteados de novo (seção 4.5).</summary>
    public IReadOnlySet<int> RecentProblemIds { get; } = recentProblemIds;

    /// <summary>Na colocação, o problema fixo de cada rodada.</summary>
    public IReadOnlyList<int>? PlacementProblemIds { get; } = placementProblemIds;

    public SemaphoreSlim Gate { get; } = new(1, 1);
    public DuelProblem? CurrentProblem { get; set; }

    /// <summary>Fix: projeto, variante e arquivos da rodada atual.</summary>
    public FixChallenge? CurrentFix { get; set; }

    /// <summary>Style: a tela da rodada atual.</summary>
    public StyleChallenge? CurrentStyle { get; set; }
    public List<int> UsedProblemIds { get; } = [];
    public List<ChatMessageDto> Chat { get; } = [];

    /// <summary>1 enquanto há uma rotina validando os envios desta partida.</summary>
    public int Draining;

    private readonly List<Func<Task>> afterGate = [];

    /// <summary>
    /// Trabalho que precisa da trava (como a avaliação do Style) e por isso só é agendado depois que ela
    /// é solta. Só chame com a trava na mão.
    /// </summary>
    public void RunAfterGate(Func<Task> work) => afterGate.Add(work);

    /// <summary>Tira o trabalho adiado (com a trava na mão, logo antes de soltá-la).</summary>
    public IReadOnlyList<Func<Task>> TakeAfterGate()
    {
        var work = afterGate.ToList();
        afterGate.Clear();
        return work;
    }

    public void AddChat(ChatMessageDto message)
    {
        Chat.Add(message);
        if (Chat.Count > ChatKept)
        {
            Chat.RemoveAt(0);
        }
    }
}

/// <summary>Rodada do Fix em memória: o projeto (com os testes), a variante e o que o jogador recebe.</summary>
public sealed record FixChallenge(FixProject Project, FixVariant Variant, IReadOnlyList<FixBug> Bugs, IReadOnlyDictionary<string, string> Files);

/// <summary>
/// Rodada do Style em memória: a tela (com o PNG da referência) e os pixels da referência, decodificados
/// uma vez, na primeira avaliação.
/// </summary>
public sealed class StyleChallenge(StyleTemplate template)
{
    public StyleTemplate Template { get; } = template;
    public byte[]? ReferenceRgba { get; set; }
}

/// <summary>Partidas ao vivo desta instância da API.</summary>
public sealed class MatchRegistry
{
    /// <summary>Por quanto tempo o chat de uma partida encerrada fica guardado para a denúncia pelo pop-up final.</summary>
    public static readonly TimeSpan FinishedChatKept = TimeSpan.FromMinutes(30);

    private readonly ConcurrentDictionary<Guid, LiveMatch> matches = new();
    private readonly ConcurrentDictionary<Guid, (IReadOnlyList<ChatMessageDto> Chat, DateTime Until)> finishedChats = new();

    public void Add(LiveMatch live) => matches[live.Match.Id] = live;
    public LiveMatch? Get(Guid matchId) => matches.TryGetValue(matchId, out var live) ? live : null;
    public void Remove(Guid matchId) => matches.TryRemove(matchId, out _);

    /// <summary>Guarda o chat de uma partida que acabou (o chat não vai para o banco).</summary>
    public void KeepFinishedChat(Guid matchId, IReadOnlyList<ChatMessageDto> chat, DateTime now)
    {
        foreach (var (id, entry) in finishedChats)
        {
            if (entry.Until <= now)
            {
                finishedChats.TryRemove(id, out _);
            }
        }

        finishedChats[matchId] = (chat, now + FinishedChatKept);
    }

    public IReadOnlyList<ChatMessageDto> FinishedChat(Guid matchId, DateTime now) =>
        finishedChats.TryGetValue(matchId, out var entry) && entry.Until > now ? entry.Chat : [];
    public IReadOnlyList<LiveMatch> All() => matches.Values.ToList();

    /// <summary>Partida em andamento de um jogador (cada jogador está em no máximo uma).</summary>
    public LiveMatch? ActiveMatchOf(Guid userId) =>
        matches.Values.FirstOrDefault(m => m.Match.IsPlayer(userId) && !m.Match.IsFinished);
}

/// <summary>Jogador esperando na fila do matchmaking.</summary>
public sealed record QueueEntry(Guid UserId, GameMode Mode, int Rating, DateTime EnqueuedAt);

/// <summary>Fila do matchmaking em memória.</summary>
public sealed class MatchmakingQueue
{
    private readonly ConcurrentDictionary<Guid, QueueEntry> entries = new();

    public bool Add(QueueEntry entry) => entries.TryAdd(entry.UserId, entry);
    public bool Remove(Guid userId) => entries.TryRemove(userId, out _);
    public bool Contains(Guid userId) => entries.ContainsKey(userId);
    public IReadOnlyList<QueueEntry> Snapshot() => entries.Values.OrderBy(e => e.EnqueuedAt).ToList();
}

/// <summary>Como o problema foi escolhido, para o log quando faltar conteúdo.</summary>
public enum ProblemPickSource
{
    SameLeague,
    NearestLeague,
    RepeatedSameLeague,
    RepeatedAnyLeague
}

/// <summary>
/// Sorteio do problema de uma rodada (Apêndice A.6): da liga da partida, sem os desafios recentes
/// dos dois jogadores nem os já usados na partida. Se faltar, tenta a liga mais próxima; se ainda
/// faltar, libera repetição.
/// </summary>
public static class ProblemPicker
{
    public static (int ProblemId, ProblemPickSource Source)? Pick(
        IReadOnlyList<DuelProblemCandidate> candidates, League league, IReadOnlySet<int> excluded, IRandomSource random)
    {
        if (candidates.Count == 0)
        {
            return null;
        }

        var fresh = candidates.Where(c => !excluded.Contains(c.Id)).ToList();

        var sameLeague = fresh.Where(c => c.League == league).ToList();
        if (sameLeague.Count > 0)
        {
            return (Choose(sameLeague, random), ProblemPickSource.SameLeague);
        }

        if (fresh.Count > 0)
        {
            // Liga mais próxima; no empate de distância, a mais baixa (problema mais fácil).
            var nearestDistance = fresh.Min(c => Math.Abs(c.League - league));
            var nearest = fresh.Where(c => Math.Abs(c.League - league) == nearestDistance)
                .GroupBy(c => c.League).OrderBy(g => g.Key).First().ToList();
            return (Choose(nearest, random), ProblemPickSource.NearestLeague);
        }

        var repeatedSame = candidates.Where(c => c.League == league).ToList();
        return repeatedSame.Count > 0
            ? (Choose(repeatedSame, random), ProblemPickSource.RepeatedSameLeague)
            : (Choose(candidates, random), ProblemPickSource.RepeatedAnyLeague);
    }

    private static int Choose(IReadOnlyList<DuelProblemCandidate> options, IRandomSource random)
    {
        var ordered = options.OrderBy(c => c.Id).ToList();
        var index = Math.Min(ordered.Count - 1, (int)(random.NextDouble() * ordered.Count));
        return ordered[index].Id;
    }
}

/// <summary>
/// Falas do mestre na colocação (seção 5.2): um tutorial passo a passo, em textos fixos, sem IA.
/// </summary>
public static class PlacementMentorScript
{
    public static string RoundStarted(int round, Difficulty difficulty) => round switch
    {
        1 => "Bem-vindo à colocação! São 3 desafios: fácil, médio e difícil. Leia o problema, escreva a função no editor e clique em Testar. " +
             "Seu código entra numa fila e é testado no servidor. Se passar em todos os testes dentro dos 10 minutos, você ganha os pontos.",
        2 => "Agora um desafio médio. No duelo de verdade, o primeiro a passar nos testes vence a rodada, então capriche e seja rápido.",
        _ => "Último desafio, o difícil! Ele vale 100 pontos. Não desista: até o fim do tempo, cada tentativa conta."
    };

    public const string ValidationFailed =
        "Quase! Alguns testes falharam. Veja no terminal quais foram, ajuste o código e teste de novo. Você pode tentar quantas vezes quiser.";

    public const string BotFinished =
        "Minha sombra de treino terminou este desafio. Não se preocupe: na colocação, o que vale é você resolver dentro do tempo.";

    public const string RoundWon = "Muito bem! Desafio resolvido.";

    public const string RoundUnsolved = "O tempo acabou neste desafio. Sem problema, vamos para o próximo!";

    public static string Finished(int points, League league, int division) =>
        $"Colocação concluída com {points} pontos! Você começa em {league} {division}. Agora já pode entrar nos duelos ranqueados.";
}
