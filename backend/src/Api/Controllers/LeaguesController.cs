using DevMania.Api.Security;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Leagues;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/leagues")]
[Produces("application/json")]
public sealed class LeaguesController(LeagueService leagues, GameCalendar calendar) : ControllerBase
{
    [HttpGet("me/group")]
    [EndpointSummary("A semana atual do jogador: bits, partidas (as 20 primeiras somam bits) e o ranking do grupo, com as zonas de promoção e rebaixamento.")]
    [ProducesResponseType<MyLeagueDto>(StatusCodes.Status200OK)]
    public Task<MyLeagueDto> MyGroup(CancellationToken cancellationToken) =>
        leagues.GetMyGroupAsync(User.GetUserId(), calendar.UtcNow, cancellationToken);

    [HttpGet("global")]
    [EndpointSummary("Ranking global do Cristal pelo rating geral; as 100 vagas valem para quem fez 5 partidas na semana.")]
    [ProducesResponseType<GlobalRankingDto>(StatusCodes.Status200OK)]
    public Task<GlobalRankingDto> Global(CancellationToken cancellationToken) =>
        leagues.GetGlobalAsync(User.GetUserId(), calendar.UtcNow, cancellationToken);
}
