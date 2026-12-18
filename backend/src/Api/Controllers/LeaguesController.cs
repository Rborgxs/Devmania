using DevMania.Api.Security;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Leagues;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

/// <summary>Ligas da semana (seção 5.4): o grupo do jogador e o ranking global do Cristal.</summary>
[ApiController]
[Authorize]
[Route("api/v1/leagues")]
[Produces("application/json")]
public sealed class LeaguesController(LeagueService leagues, GameCalendar calendar) : ControllerBase
{
    /// <summary>
    /// A semana atual do jogador: bits, partidas (as 20 primeiras somam bits) e o ranking do grupo,
    /// com as zonas de promoção e rebaixamento. O grupo só existe a partir da 5ª partida da semana.
    /// </summary>
    [HttpGet("me/group")]
    [ProducesResponseType<MyLeagueDto>(StatusCodes.Status200OK)]
    public Task<MyLeagueDto> MyGroup(CancellationToken cancellationToken) =>
        leagues.GetMyGroupAsync(User.GetUserId(), calendar.UtcNow, cancellationToken);

    /// <summary>Ranking global do Cristal pelo rating geral; as 100 vagas valem para quem fez 5 partidas na semana.</summary>
    [HttpGet("global")]
    [ProducesResponseType<GlobalRankingDto>(StatusCodes.Status200OK)]
    public Task<GlobalRankingDto> Global(CancellationToken cancellationToken) =>
        leagues.GetGlobalAsync(User.GetUserId(), calendar.UtcNow, cancellationToken);
}
