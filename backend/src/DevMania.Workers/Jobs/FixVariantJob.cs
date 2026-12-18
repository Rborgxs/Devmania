using DevMania.Application.Features.Fix;
using Quartz;

namespace DevMania.Workers.Jobs;

/// <summary>
/// Estoque de variantes do Fix (seção 10.4): gera de antemão o que falta para cada projeto ter
/// <see cref="Domain.Rules.FixLineRules.VariantsPerProject"/> variantes prontas, para a partida
/// começar sem espera. Roda ao iniciar o Workers e a cada hora; usa o sandbox configurado
/// (no Development, o LocalNodeSandboxClient).
/// </summary>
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
