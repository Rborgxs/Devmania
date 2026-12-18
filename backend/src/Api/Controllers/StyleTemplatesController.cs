using DevMania.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/style-templates")]
public sealed class StyleTemplatesController(IStyleTemplateRepository templates) : ControllerBase
{
    [HttpGet("{id:int}/image")]
    [EndpointSummary("PNG da tela de referência.")]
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
