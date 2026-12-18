using DevMania.Api.Security;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Players;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/players")]
[Produces("application/json")]
public sealed class PlayersController(PlayerService players) : ControllerBase
{
    [HttpGet("me")]
    [EndpointSummary("Perfil, saldos, liga e ratings.")]
    [ProducesResponseType<PlayerMeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public Task<PlayerMeResponse> GetMe(CancellationToken cancellationToken) =>
        players.GetMeAsync(User.GetUserId(), cancellationToken);

    [HttpPut("me")]
    [EndpointSummary("Edita nome de exibição, bio, linguagem preferida e mestre.")]
    [ProducesResponseType<PlayerMeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public Task<PlayerMeResponse> UpdateMe(UpdatePlayerRequest request, CancellationToken cancellationToken) =>
        players.UpdateMeAsync(User.GetUserId(), request, cancellationToken);
}

[ApiController]
[Route("api/v1/masters")]
[Produces("application/json")]
public sealed class MastersController(PlayerService players) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Mestres disponíveis no cadastro.")]
    [ProducesResponseType<IReadOnlyList<MasterDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<MasterDto>> List(CancellationToken cancellationToken) =>
        players.ListMastersAsync(cancellationToken);
}
