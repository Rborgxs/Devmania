using DevMania.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

/// <summary>Imagens de referência do Style (seção 10.5), mostradas na tela do duelo.</summary>
[ApiController]
[Authorize]
[Route("api/v1/style-templates")]
public sealed class StyleTemplatesController(IStyleTemplateRepository templates) : ControllerBase
{
    /// <summary>PNG da tela de referência. 404 se a tela não existe ou ainda não foi renderizada.</summary>
    [HttpGet("{id:int}/image")]
    [Produces("image/png")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Image(int id, CancellationToken cancellationToken)
    {
        var png = await templates.GetImageAsync(id, cancellationToken);
        if (png is null)
        {
            return NotFound();
        }

        // A referência não muda depois de renderizada.
        Response.Headers.CacheControl = "private, max-age=86400";
        return File(png, "image/png");
    }
}
