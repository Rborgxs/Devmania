using DevMania.Application.Abstractions;
using DevMania.Domain.Rules;
using Microsoft.Extensions.Logging;

namespace DevMania.Application.Features.Fix;

/// <summary>
/// Mantém variantes prontas de cada projeto do Fix (seção 10.4: "geradas de antemão por um job,
/// para a partida começar sem espera"). Chamado pelo FixVariantJob do Workers.
/// </summary>
public sealed class FixStockService(IFixRepository fixes, FixVariantGenerator generator, ILogger<FixStockService> logger)
{
    /// <summary>Completa o estoque de cada projeto até <see cref="FixLineRules.VariantsPerProject"/>. Devolve quantas variantes gerou.</summary>
    public async Task<int> RefillAsync(CancellationToken cancellationToken)
    {
        var created = 0;
        foreach (var (projectId, _, variants) in await fixes.GetStockAsync(cancellationToken))
        {
            for (var i = variants; i < FixLineRules.VariantsPerProject; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (await generator.GenerateAsync(projectId, cancellationToken) is null)
                {
                    // Projeto com problema ou sandbox fora do ar: tenta na próxima execução.
                    break;
                }

                created++;
            }
        }

        if (created > 0)
        {
            logger.LogInformation("Fix: {Created} variante(s) nova(s) no estoque", created);
        }

        return created;
    }
}
