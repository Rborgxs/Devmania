using DevMania.Application.Features.Duels;

namespace DevMania.Api.Realtime;

/// <summary>
/// Pareamento da fila, uma vez por segundo. Roda no processo da Api, junto dos hubs e do registro
/// das partidas em memória (seção 9.4).
/// </summary>
public sealed class MatchmakingWorker(MatchmakingService matchmaking, ILogger<MatchmakingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await matchmaking.TickAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Erro no ciclo do matchmaking");
            }
        }
    }
}

/// <summary>
/// Relógio dos duelos: ao subir, restaura as partidas que estavam em andamento no MySQL; depois,
/// a cada segundo, confere os prazos (tempo da rodada, pedido de pulo, reconexão e o bot da colocação).
/// </summary>
public sealed class DuelClockWorker(DuelCoordinator coordinator, ILogger<DuelClockWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await coordinator.RestoreAsync(stoppingToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Não foi possível restaurar as partidas em andamento");
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await coordinator.TickAsync(stoppingToken);
        }
    }
}
