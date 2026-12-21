using DevMania.Api.Security;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Mentor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/mentor")]
[Produces("application/json")]
public sealed class MentorController(MentorService mentor) : ControllerBase
{
    [HttpGet("today")]
    [EndpointSummary("Conselhos do mestre para hoje, treinos grátis disponíveis e estatísticas por assunto.")]
    [ProducesResponseType<MentorTodayDto>(StatusCodes.Status200OK)]
    public Task<MentorTodayDto> Today(CancellationToken cancellationToken) =>
        mentor.GetTodayAsync(User.GetUserId(), cancellationToken);

    [HttpPost("chat")]
    [EndpointSummary("Pergunta pronta ao mestre (why_failed, improve_time, what_next), respondida pelo último envio.")]
    [ProducesResponseType<MentorChatAnswerDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<MentorChatAnswerDto> Chat(MentorChatRequest request, CancellationToken cancellationToken) =>
        mentor.AskAsync(User.GetUserId(), request, cancellationToken);
}
