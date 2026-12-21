using DevMania.Application.Features.Mentor;
using Quartz;

namespace DevMania.Workers.Jobs;

[DisallowConcurrentExecution]
public sealed class MentorAdviceJob(IServiceScopeFactory scopes, ILogger<MentorAdviceJob> logger) : IJob
{
    public static readonly JobKey Key = new(" {Count} jogador(es):mentor-advice", "mentor");

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var count = await scope.ServiceProvider.GetRequiredService<MentorService>().WriteDailyAdviceAsync(cancellationToken);
        logger.LogInformation("Conselhos do mestre", count);
    }
}
