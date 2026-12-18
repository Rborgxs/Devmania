using DevMania.Api.Security;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Players;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

/// <summary>Perfil do jogador autenticado.</summary>
[ApiController]
[Authorize]
[Route("api/v1/players")]
[Produces("application/json")]
public sealed class PlayersController(PlayerService players) : ControllerBase
{
    /// <summary>Perfil, saldos, liga e ratings. Nas ligas da base o rating vem oculto.</summary>
    [HttpGet("me")]
    [ProducesResponseType<PlayerMeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public Task<PlayerMeResponse> GetMe(CancellationToken cancellationToken) =>
        players.GetMeAsync(User.GetUserId(), cancellationToken);

    /// <summary>Edita nome de exibição, bio, linguagem preferida e mestre. Campos ausentes ficam como estão.</summary>
    [HttpPut("me")]
    [ProducesResponseType<PlayerMeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public Task<PlayerMeResponse> UpdateMe(UpdatePlayerRequest request, CancellationToken cancellationToken) =>
        players.UpdateMeAsync(User.GetUserId(), request, cancellationToken);
}

/// <summary>Mestres disponíveis no cadastro.</summary>
[ApiController]
[Route("api/v1/masters")]
[Produces("application/json")]
public sealed class MastersController(PlayerService players) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<MasterDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<MasterDto>> List(CancellationToken cancellationToken) =>
        players.ListMastersAsync(cancellationToken);
}
