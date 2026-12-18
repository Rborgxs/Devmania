using DevMania.Api.Security;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Practice;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

/// <summary>
/// Prática (seção 3): quests diárias e desafio semanal. Só a quest do dia atual pode ser jogada.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/quests")]
[Produces("application/json")]
public sealed class QuestsController(PracticeService practice) : ControllerBase
{
    /// <summary>As 3 quests diárias, o desafio semanal de hoje e o quadro da semana (domingo a sábado).</summary>
    [HttpGet("today")]
    [ProducesResponseType<TodayResponse>(StatusCodes.Status200OK)]
    public Task<TodayResponse> Today(CancellationToken cancellationToken) =>
        practice.GetTodayAsync(User.GetUserId(), cancellationToken);

    /// <summary>Tudo que a tela da quest precisa: descrição, exemplos, testes públicos, código inicial por linguagem e dicas.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<QuestDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<QuestDetailResponse> Get(int id, CancellationToken cancellationToken) =>
        practice.GetQuestAsync(User.GetUserId(), id, cancellationToken);

    /// <summary>Abre o cronômetro do servidor para a quest. Chamar de novo não reinicia o tempo.</summary>
    [HttpPost("{id:int}/start")]
    [ProducesResponseType<StartQuestResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<StartQuestResponse> Start(int id, CancellationToken cancellationToken) =>
        practice.StartAsync(User.GetUserId(), id, cancellationToken);

    /// <summary>Rodar/Debug: executa só os testes públicos e devolve o valor retornado e os logs de cada um.</summary>
    [HttpPost("{id:int}/run")]
    [ProducesResponseType<RunResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public Task<RunResponse> Run(int id, CodeRequest request, CancellationToken cancellationToken) =>
        practice.RunAsync(User.GetUserId(), id, request, cancellationToken);

    /// <summary>
    /// Verificar: roda todos os testes, inclusive os ocultos. Se todos passarem pela primeira vez,
    /// entrega a quest e paga o ouro.
    /// </summary>
    [HttpPost("{id:int}/submit")]
    [ProducesResponseType<SubmitResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public Task<SubmitResponse> Submit(int id, CodeRequest request, CancellationToken cancellationToken) =>
        practice.SubmitAsync(User.GetUserId(), id, request, cancellationToken);

    /// <summary>Compra a dica de número <paramref name="order"/> (1 a 3, na ordem), pagando em ouro.</summary>
    [HttpPost("{id:int}/hints/{order:int}")]
    [ProducesResponseType<UnlockHintResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public Task<UnlockHintResponse> UnlockHint(int id, int order, CancellationToken cancellationToken) =>
        practice.UnlockHintAsync(User.GetUserId(), id, order, cancellationToken);
}

/// <summary>CMD da Prática: aceita só os comandos da lista (seção 10.6).</summary>
[ApiController]
[Authorize]
[Route("api/v1/terminal")]
[Produces("application/json")]
public sealed class TerminalController(TerminalService terminal) : ControllerBase
{
    /// <summary>Executa um comando. Comando fora da lista volta com accepted = false.</summary>
    [HttpPost("commands")]
    [ProducesResponseType<TerminalCommandResponse>(StatusCodes.Status200OK)]
    public Task<TerminalCommandResponse> Run(TerminalCommandRequest request, CancellationToken cancellationToken) =>
        terminal.RunAsync(request, cancellationToken);
}
