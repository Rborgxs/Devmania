using DevMania.Application.Features.Duels;

namespace DevMania.Api.Realtime;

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
