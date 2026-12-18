using DevMania.Application.Features.Fix;
using Quartz;

namespace DevMania.Workers.Jobs;

[DisallowConcurrentExecution]
public sealed class FixVariantJob(IServiceScopeFactory scopes, ILogger<FixVariantJob> logger) : IJob
{
    public static readonly JobKey Key = new("fix-variant-stock", "fix");

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var created = await scope.ServiceProvider.GetRequiredService<FixStockService>().RefillAsync(cancellationToken);
        logger.LogInformation("Estoque do Fix conferido: {Created} variante(s) gerada(s)", created);
    }
}
