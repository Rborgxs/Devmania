using DevMania.Api.Security;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Duels;
using DevMania.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

/// <summary>
/// Partidas encerradas e histórico. A partida ao vivo acontece pelo hub <c>/hubs/duel</c>; a fila,
/// pelo hub <c>/hubs/matchmaking</c>.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/matches")]
[Produces("application/json")]
public sealed class MatchesController(MatchQueryService matches, DuelCoordinator coordinator) : ControllerBase
{
    /// <summary>As 20 últimas partidas encerradas do jogador (ranqueadas e colocação).</summary>
    [HttpGet("history")]
    [ProducesResponseType<IReadOnlyList<MatchSummaryDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<MatchSummaryDto>> History(CancellationToken cancellationToken) =>
        matches.HistoryAsync(User.GetUserId(), cancellationToken);

    /// <summary>Resumo de uma partida que o jogador jogou: placar, rating e ouro de cada lado.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<MatchSummaryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<MatchSummaryDto> Get(Guid id, CancellationToken cancellationToken) =>
        matches.GetAsync(User.GetUserId(), id, cancellationToken);

    /// <summary>
    /// Denuncia o adversário de uma partida (em andamento ou recém-encerrada). As últimas mensagens
    /// do chat vão junto como evidência.
    /// </summary>
    [HttpPost("{id:guid}/report")]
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

/// <summary>Colocação (seção 5.2): 3 desafios contra o PlacementBot, guiados pelo mestre, que definem a divisão inicial.</summary>
[ApiController]
[Authorize]
[Route("api/v1/placement")]
[Produces("application/json")]
public sealed class PlacementController(PlacementService placement) : ControllerBase
{
    /// <summary>Se a colocação já foi feita, a liga e a divisão definidas, e a partida de colocação em andamento, se houver.</summary>
    [HttpGet]
    [ProducesResponseType<PlacementStatusDto>(StatusCodes.Status200OK)]
    public Task<PlacementStatusDto> Status(CancellationToken cancellationToken) =>
        placement.GetStatusAsync(User.GetUserId(), cancellationToken);

    /// <summary>Começa a colocação (ou devolve a que está em andamento). Depois, entre na partida pelo hub do duelo.</summary>
    [HttpPost("start")]
    [ProducesResponseType<MatchFoundDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<MatchFoundDto> Start(CancellationToken cancellationToken) =>
        placement.StartAsync(User.GetUserId(), cancellationToken);
}

/// <summary>
/// Cadastro de problemas de duelo pela plataforma (só admins, definidos em <c>Admin:Emails</c>).
/// O problema entra como rascunho e só vai para o sorteio depois de aprovado.
/// </summary>
[ApiController]
[Authorize(Policy = AdminAuthorization.Policy)]
[Route("api/v1/duel-problems")]
[Produces("application/json")]
public sealed class DuelProblemsController(DuelProblemAdminService admin) : ControllerBase
{
    /// <summary>Lista os problemas, com filtros opcionais por situação, liga e dificuldade.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<DuelProblemAdminDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<DuelProblemAdminDto>> List([FromQuery] ReviewStatus? status, [FromQuery] League? league,
        [FromQuery] Difficulty? difficulty, CancellationToken cancellationToken) =>
        admin.ListAsync(status, league, difficulty, cancellationToken);

    /// <summary>
    /// Cadastra um problema como rascunho. Cada teste tem a entrada (lista JSON com os argumentos da
    /// função) e o valor esperado (JSON); é preciso ter testes públicos e ocultos.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<DuelProblemAdminDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(CreateDuelProblemRequest request, CancellationToken cancellationToken)
    {
        var created = await admin.CreateAsync(User.GetUserId(), request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    /// <summary>Aprova o problema: a partir daí ele entra no sorteio da liga e dificuldade dele.</summary>
    [HttpPost("{id:int}/approve")]
    [ProducesResponseType<DuelProblemAdminDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<DuelProblemAdminDto> Approve(int id, CancellationToken cancellationToken) =>
        admin.ApproveAsync(id, cancellationToken);
}
