using DevMania.Api.Security;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Tournaments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/tournaments")]
[Produces("application/json")]
public sealed class TournamentsController(TournamentService tournaments) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("A temporada do mês, o torneio em andamento (ou o último) e o próximo com inscrições abertas.")]
    [ProducesResponseType<TournamentBoardDto>(StatusCodes.Status200OK)]
    public Task<TournamentBoardDto> Board(CancellationToken cancellationToken) =>
        tournaments.GetBoardAsync(User.GetUserId(), cancellationToken);

    [HttpPost("{id:guid}/entry")]
    [EndpointSummary("Inscreve o jogador no torneio (desde Safira, com o modo do mês liberado, até 8 inscritos e sexta 18h).")]
    [ProducesResponseType<TournamentBoardDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public Task<TournamentBoardDto> Register(Guid id, CancellationToken cancellationToken) =>
        tournaments.RegisterAsync(User.GetUserId(), id, cancellationToken);

    [HttpDelete("{id:guid}/entry")]
    [EndpointSummary("Cancela a inscrição, até sexta às 18h.")]
    [ProducesResponseType<TournamentBoardDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<TournamentBoardDto> Unregister(Guid id, CancellationToken cancellationToken) =>
        tournaments.UnregisterAsync(User.GetUserId(), id, cancellationToken);

    [HttpPost("matches/{id:guid}/ready")]
    [EndpointSummary("Pronto para a partida da chave (20h às 21h). Com os dois prontos, o duelo começa.")]
    [ProducesResponseType<TournamentReadyDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public Task<TournamentReadyDto> Ready(Guid id, CancellationToken cancellationToken) =>
        tournaments.ReadyAsync(User.GetUserId(), id, cancellationToken);
}
