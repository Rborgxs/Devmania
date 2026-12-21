using DevMania.Application.Features.Mentor;
using Quartz;

namespace DevMania.Workers.Jobs;

[DisallowConcurrentExecution]
public sealed class MentorStatsJob(IServiceScopeFactory scopes, ILogger<MentorStatsJob> logger) : IJob
{
    public static readonly JobKey Key = new(" {Count} jogador(es) recalculado(s):mentor-stats", "mentor");

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var count = await scope.ServiceProvider.GetRequiredService<MentorService>().RecomputeStatsAsync(cancellationToken);
        logger.LogInformation("Estatísticas do mestre", count);
    }
}
