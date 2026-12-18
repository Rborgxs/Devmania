using DevMania.Application.Features.Style;
using Quartz;

namespace DevMania.Workers.Jobs;

/// <summary>
/// Imagens de referência do Style (seção 10.5, passo 1): renderiza com o Playwright as telas que ainda
/// não têm imagem. Roda ao iniciar o Workers e a cada hora (para telas novas).
/// </summary>
[DisallowConcurrentExecution]
public sealed class StyleReferenceJob(IServiceScopeFactory scopes, ILogger<StyleReferenceJob> logger) : IJob
{
    public static readonly JobKey Key = new("style-reference-images", "style");

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var rendered = await scope.ServiceProvider.GetRequiredService<StyleReferenceService>().RenderMissingAsync(cancellationToken);
        logger.LogInformation("Telas do Style conferidas: {Rendered} imagem(ns) renderizada(s)", rendered);
    }
}
