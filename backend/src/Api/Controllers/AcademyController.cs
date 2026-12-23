using DevMania.Api.Security;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Academy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1")]
[Produces("application/json")]
public sealed class AcademyController(AcademyService academy) : ControllerBase
{
    [HttpGet("academy/topics")]
    [EndpointSummary("Assuntos, preços por questão, treinos grátis do mestre e as últimas sessões.")]
    [ProducesResponseType<AcademyOverviewDto>(StatusCodes.Status200OK)]
    public Task<AcademyOverviewDto> Topics(CancellationToken cancellationToken) =>
        academy.GetOverviewAsync(User.GetUserId(), cancellationToken);

    [HttpPost("academy/sessions")]
    [EndpointSummary("Compra uma sessão de treino (1, 3 ou 5 questões) ou usa um treino grátis do mestre.")]
    [ProducesResponseType<TrainingSessionDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TrainingSessionDto>> Start(StartTrainingRequest request, CancellationToken cancellationToken)
    {
        var session = await academy.StartAsync(User.GetUserId(), request, cancellationToken);
        return CreatedAtAction(nameof(Session), new { id = session.Id }, session);
    }

    [HttpGet("academy/sessions/{id:guid}")]
    [EndpointSummary("Uma sessão de treino com as questões (sem os testes ocultos).")]
    [ProducesResponseType<TrainingSessionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<TrainingSessionDto> Session(Guid id, CancellationToken cancellationToken) =>
        academy.GetSessionAsync(User.GetUserId(), id, cancellationToken);

    [HttpPost("academy/sessions/{id:guid}/abandon")]
    [EndpointSummary("Sai do treino no meio: a sessão não conta (some do histórico e do desempenho); o ouro não volta.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Abandon(Guid id, CancellationToken cancellationToken)
    {
        await academy.AbandonAsync(User.GetUserId(), id, cancellationToken);
        return NoContent();
    }

    [HttpPost("academy/sessions/{id:guid}/items/{order:int}/run")]
    [EndpointSummary("Roda os testes públicos de uma questão do treino.")]
    [ProducesResponseType<RunResponse>(StatusCodes.Status200OK)]
    public Task<RunResponse> Run(Guid id, int order, CodeRequest request, CancellationToken cancellationToken) =>
        academy.RunAsync(User.GetUserId(), id, order, request, cancellationToken);

    [HttpPost("academy/sessions/{id:guid}/items/{order:int}/submit")]
    [EndpointSummary("Verifica uma questão do treino com todos os testes.")]
    [ProducesResponseType<TrainingSubmitResponse>(StatusCodes.Status200OK)]
    public Task<TrainingSubmitResponse> Submit(Guid id, int order, CodeRequest request, CancellationToken cancellationToken) =>
        academy.SubmitAsync(User.GetUserId(), id, order, request, cancellationToken);

    [HttpGet("stats/me")]
    [EndpointSummary("Desempenho por assunto e envios por dia nos últimos 30 dias (gráficos da Academia).")]
    [ProducesResponseType<PlayerStatsDto>(StatusCodes.Status200OK)]
    public Task<PlayerStatsDto> Stats(CancellationToken cancellationToken) =>
        academy.GetStatsAsync(User.GetUserId(), cancellationToken);
}
