using DevMania.Api.Security;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Social;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/inbox")]
[Produces("application/json")]
public sealed class InboxController(InboxService inbox) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Últimas mensagens do jogador e quantas não foram lidas.")]
    [ProducesResponseType<InboxDto>(StatusCodes.Status200OK)]
    public Task<InboxDto> List(CancellationToken cancellationToken) =>
        inbox.ListAsync(User.GetUserId(), cancellationToken);

    [HttpPost("{id:guid}/read")]
    [EndpointSummary("Marca uma mensagem como lida.")]
    [ProducesResponseType<InboxDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<InboxDto> Read(Guid id, CancellationToken cancellationToken) =>
        inbox.MarkReadAsync(User.GetUserId(), id, cancellationToken);

    [HttpPost("read-all")]
    [EndpointSummary("Marca todas as mensagens como lidas.")]
    [ProducesResponseType<InboxDto>(StatusCodes.Status200OK)]
    public Task<InboxDto> ReadAll(CancellationToken cancellationToken) =>
        inbox.MarkAllReadAsync(User.GetUserId(), cancellationToken);
}
