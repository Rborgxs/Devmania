using DevMania.Api.Security;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Duels;
using DevMania.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/matches")]
[Produces("application/json")]
public sealed class MatchesController(MatchQueryService matches, DuelCoordinator coordinator) : ControllerBase
{
    [HttpGet("history")]
    [EndpointSummary("As 20 últimas partidas encerradas do jogador (ranqueadas e colocação).")]
    [ProducesResponseType<IReadOnlyList<MatchSummaryDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<MatchSummaryDto>> History(CancellationToken cancellationToken) =>
        matches.HistoryAsync(User.GetUserId(), cancellationToken);

    [HttpGet("{id:guid}")]
    [EndpointSummary("Resumo de uma partida que o jogador jogou: placar, rating e ouro de cada lado.")]
    [ProducesResponseType<MatchSummaryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<MatchSummaryDto> Get(Guid id, CancellationToken cancellationToken) =>
        matches.GetAsync(User.GetUserId(), id, cancellationToken);

    [HttpPost("{id:guid}/report")]
    [EndpointSummary("Denuncia o adversário de uma partida (em andamento ou recém-encerrada).")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Report(Guid id, ReportRequest request, CancellationToken cancellationToken)
    {
        await coordinator.ReportAsync(User.GetUserId(), id, request.Reason!.Value, request.Comment, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Authorize]
[Route("api/v1/placement")]
[Produces("application/json")]
public sealed class PlacementController(PlacementService placement) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Se a colocação já foi feita, a liga e a divisão definidas, e a partida de colocação em andamento, se houver.")]
    [ProducesResponseType<PlacementStatusDto>(StatusCodes.Status200OK)]
    public Task<PlacementStatusDto> Status(CancellationToken cancellationToken) =>
        placement.GetStatusAsync(User.GetUserId(), cancellationToken);

    [HttpPost("start")]
    [EndpointSummary("Começa a colocação (ou devolve a que está em andamento).")]
    [ProducesResponseType<MatchFoundDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<MatchFoundDto> Start(CancellationToken cancellationToken) =>
        placement.StartAsync(User.GetUserId(), cancellationToken);
}

[ApiController]
[Authorize(Policy = AdminAuthorization.Policy)]
[Route("api/v1/duel-problems")]
[Produces("application/json")]
public sealed class DuelProblemsController(DuelProblemAdminService admin) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Lista os problemas, com filtros opcionais por situação, liga e dificuldade.")]
    [ProducesResponseType<IReadOnlyList<DuelProblemAdminDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<DuelProblemAdminDto>> List([FromQuery] ReviewStatus? status, [FromQuery] League? league,
        [FromQuery] Difficulty? difficulty, CancellationToken cancellationToken) =>
        admin.ListAsync(status, league, difficulty, cancellationToken);

    [HttpPost]
    [EndpointSummary("Cadastra um problema como rascunho.")]
    [ProducesResponseType<DuelProblemAdminDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(CreateDuelProblemRequest request, CancellationToken cancellationToken)
    {
        var created = await admin.CreateAsync(User.GetUserId(), request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPost("{id:int}/approve")]
    [EndpointSummary("Aprova o problema: a partir daí ele entra no sorteio da liga e dificuldade dele.")]
    [ProducesResponseType<DuelProblemAdminDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<DuelProblemAdminDto> Approve(int id, CancellationToken cancellationToken) =>
        admin.ApproveAsync(id, cancellationToken);
}
