using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace DevMania.Application.Features.Style;

public sealed class StyleReferenceService(
    IStyleTemplateRepository templates,
    IStyleRenderer renderer,
    IUnitOfWork unitOfWork,
    GameCalendar calendar,
    ILogger<StyleReferenceService> logger)
{
    public async Task<int> RenderMissingAsync(CancellationToken cancellationToken)
    {
        var rendered = 0;
        foreach (var id in await templates.GetUnrenderedIdsAsync(cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await EnsureRenderedAsync(id, cancellationToken) is not null)
            {
                rendered++;
            }
        }

        if (rendered > 0)
        {
            logger.LogInformation("Style: {Rendered} imagem(ns) de referência renderizada(s)", rendered);
        }

        return rendered;
    }

    public async Task<StyleTemplate?> EnsureRenderedAsync(int id, CancellationToken cancellationToken)
    {
        var template = await templates.GetAsync(id, cancellationToken);
        if (template is null || template.IsRendered)
        {
            return template;
        }

        var image = await renderer.RenderAsync(template.ReferenceHtml, template.ViewportWidth, template.ViewportHeight, cancellationToken);
        template.SetReferenceImage(image.Png, calendar.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return template;
    }
}
