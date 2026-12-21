using DevMania.Application.Features.Guilds;
using Quartz;

namespace DevMania.Workers.Jobs;

[DisallowConcurrentExecution]
public sealed class WorldEventJob(IServiceScopeFactory scopes, ILogger<WorldEventJob> logger) : IJob
{
    public static readonly JobKey Key = new("world-event", "guilds");

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var events = scope.ServiceProvider.GetRequiredService<GuildEventService>();
        var paid = await events.CloseEndedAsync(cancellationToken);
        var current = await events.EnsureCurrentEventAsync(cancellationToken);
        logger.LogInformation("Eventos da guilda: {Paid} recompensa(s) paga(s); chefe da semana: {Name}", paid, current.Name);
    }
}
