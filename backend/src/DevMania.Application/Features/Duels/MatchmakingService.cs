using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DevMania.Application.Features.Duels;

/// <summary>
/// Matchmaking (seção 5.5): pareia pelo rating do modo, não pela liga. A janela começa em ±50 e
/// abre a cada minuto (±100, ±200, ±250 e depois +50). Não entra bot no ranqueado: a busca
/// continua até achar um oponente humano.
/// </summary>
public sealed class MatchmakingService(
    MatchmakingQueue queue,
    MatchRegistry registry,
    DuelCoordinator coordinator,
    IServiceScopeFactory scopes,
    IMatchmakingNotifier notifier,
    GameCalendar calendar,
    ILogger<MatchmakingService> logger)
{
    public const string QueueStatusEvent = "QueueStatus";
    public const string MatchFoundEvent = "MatchFound";

    /// <summary>Modos com duelo implementado: os três (Fix desde Safira, Style desde Rubi).</summary>
    public static readonly IReadOnlySet<GameMode> AvailableModes = new HashSet<GameMode> { GameMode.Fit, GameMode.Fix, GameMode.Style };

    public async Task EnterAsync(Guid userId, GameMode mode, CancellationToken cancellationToken)
    {
        // Quem já está numa partida volta para ela.
        if (registry.ActiveMatchOf(userId) is { } active)
        {
            await notifier.ToPlayerAsync(userId, MatchFoundEvent, new MatchFoundDto(active.Match.Id, active.Match.Kind));
            return;
        }

        if (!AvailableModes.Contains(mode))
        {
            throw AppException.Validation("mode_unavailable", "Este modo de duelo ainda não está disponível.");
        }

        await using var scope = scopes.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<DuelPersistence>();

        var league = await store.GetLeagueAsync(userId, cancellationToken);
        if (league is not { PlacementDone: true, League: { } current })
        {
            throw AppException.Conflict("placement_required", "Faça a colocação antes de entrar nos duelos ranqueados.");
        }

        if (!LeagueRules.UnlockedModes(current).Contains(mode))
        {
            throw AppException.Conflict("mode_locked", $"O modo {mode} ainda não foi liberado na sua liga.");
        }

        var (participant, _) = await store.LoadParticipantAsync(userId, mode, cancellationToken);
        var entry = new QueueEntry(userId, mode, participant.Rating, calendar.UtcNow);
        if (!queue.Add(entry))
        {
            return; // já estava na fila
        }

        logger.LogInformation("{UserId} entrou na fila do {Mode} com rating {Rating}", userId, mode, participant.Rating);
        await notifier.ToPlayerAsync(userId, QueueStatusEvent, Status(entry, calendar.UtcNow, queue.Snapshot().Count));
    }

    public void Leave(Guid userId) => queue.Remove(userId);

    /// <summary>Tenta parear os jogadores da fila; chamado a cada segundo.</summary>
    public async Task TickAsync(CancellationToken cancellationToken)
    {
        var now = calendar.UtcNow;
        var waiting = queue.Snapshot();
        var paired = new HashSet<Guid>();

        foreach (var a in waiting)
        {
            if (paired.Contains(a.UserId)) continue;

            var windowA = DuelRules.MatchmakingWindow(now - a.EnqueuedAt);
            var opponent = waiting
                .Where(b => b.UserId != a.UserId && !paired.Contains(b.UserId) && b.Mode == a.Mode)
                .Where(b => Math.Abs(a.Rating - b.Rating) <= Math.Max(windowA, DuelRules.MatchmakingWindow(now - b.EnqueuedAt)))
                .OrderBy(b => Math.Abs(a.Rating - b.Rating))
                .ThenBy(b => b.EnqueuedAt)
                .FirstOrDefault();

            if (opponent is null) continue;

            paired.Add(a.UserId);
            paired.Add(opponent.UserId);
            queue.Remove(a.UserId);
            queue.Remove(opponent.UserId);

            try
            {
                var matchId = await coordinator.CreateRankedMatchAsync(a.UserId, opponent.UserId, a.Mode, cancellationToken);
                var found = new MatchFoundDto(matchId, MatchKind.Ranked);
                await notifier.ToPlayerAsync(a.UserId, MatchFoundEvent, found);
                await notifier.ToPlayerAsync(opponent.UserId, MatchFoundEvent, found);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Falhou ao criar: os dois voltam para a fila com o tempo de espera que tinham.
                logger.LogError(ex, "Não foi possível criar a partida entre {A} e {B}", a.UserId, opponent.UserId);
                queue.Add(a);
                queue.Add(opponent);
            }
        }

        // A cada 5 segundos de espera, avisa o tempo e a janela atual.
        var remaining = queue.Snapshot();
        foreach (var entry in remaining.Where(e => (int)(now - e.EnqueuedAt).TotalSeconds % 5 == 0))
        {
            await notifier.ToPlayerAsync(entry.UserId, QueueStatusEvent, Status(entry, now, remaining.Count));
        }
    }

    private static QueueStatusDto Status(QueueEntry entry, DateTime now, int inQueue) =>
        new(entry.Mode, entry.Rating, (int)(now - entry.EnqueuedAt).TotalSeconds, DuelRules.MatchmakingWindow(now - entry.EnqueuedAt), inQueue);
}
