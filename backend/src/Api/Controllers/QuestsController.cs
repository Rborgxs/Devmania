using DevMania.Api.Security;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Practice;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/quests")]
[Produces("application/json")]
public sealed class QuestsController(PracticeService practice) : ControllerBase
{
    [HttpGet("today")]
    [EndpointSummary("As 3 quests diárias, o desafio semanal de hoje e o quadro da semana (domingo a sábado).")]
    [ProducesResponseType<TodayResponse>(StatusCodes.Status200OK)]
    public Task<TodayResponse> Today(CancellationToken cancellationToken) =>
        practice.GetTodayAsync(User.GetUserId(), cancellationToken);

    [HttpGet("{id:int}")]
    [EndpointSummary("Tudo que a tela da quest precisa: descrição, exemplos, testes públicos, código inicial por linguagem e dicas.")]
    [ProducesResponseType<QuestDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<QuestDetailResponse> Get(int id, CancellationToken cancellationToken) =>
        practice.GetQuestAsync(User.GetUserId(), id, cancellationToken);

    [HttpPost("{id:int}/start")]
    [EndpointSummary("Abre o cronômetro do servidor para a quest.")]
    [ProducesResponseType<StartQuestResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<StartQuestResponse> Start(int id, CancellationToken cancellationToken) =>
        practice.StartAsync(User.GetUserId(), id, cancellationToken);

    [HttpPost("{id:int}/pause")]
    [EndpointSummary("Congela o cronômetro da quest (ao sair da tela sem resolver); abrir de novo continua de onde parou.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Pause(int id, CancellationToken cancellationToken)
    {
        await practice.PauseAsync(User.GetUserId(), id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:int}/like")]
    [EndpointSummary("Curte ou descurte a quest (uma curtida por jogador).")]
    [ProducesResponseType<QuestLikeResponse>(StatusCodes.Status200OK)]
    public Task<QuestLikeResponse> Like(int id, CancellationToken cancellationToken) =>
        practice.ToggleLikeAsync(User.GetUserId(), id, cancellationToken);

    [HttpPost("{id:int}/run")]
    [EndpointSummary("Rodar/Debug: executa só os testes públicos e devolve o valor retornado e os logs de cada um.")]
    [ProducesResponseType<RunResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public Task<RunResponse> Run(int id, CodeRequest request, CancellationToken cancellationToken) =>
        practice.RunAsync(User.GetUserId(), id, request, cancellationToken);

    [HttpPost("{id:int}/submit")]
    [EndpointSummary("Verificar: roda todos os testes, inclusive os ocultos.")]
    [ProducesResponseType<SubmitResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public Task<SubmitResponse> Submit(int id, CodeRequest request, CancellationToken cancellationToken) =>
        practice.SubmitAsync(User.GetUserId(), id, request, cancellationToken);

    [HttpPost("{id:int}/hints/{order:int}")]
    [EndpointSummary("Compra a dica de número order (1 a 3, na ordem), pagando em ouro.")]
    [ProducesResponseType<UnlockHintResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public Task<UnlockHintResponse> UnlockHint(int id, int order, CancellationToken cancellationToken) =>
        practice.UnlockHintAsync(User.GetUserId(), id, order, cancellationToken);
}

[ApiController]
[Authorize]
[Route("api/v1/terminal")]
[Produces("application/json")]
public sealed class TerminalController(TerminalService terminal) : ControllerBase
{
    [HttpPost("commands")]
    [EndpointSummary("Executa um comando.")]
    [ProducesResponseType<TerminalCommandResponse>(StatusCodes.Status200OK)]
    public Task<TerminalCommandResponse> Run(TerminalCommandRequest request, CancellationToken cancellationToken) =>
        terminal.RunAsync(User.GetUserId(), request, cancellationToken);
}
