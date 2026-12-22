using DevMania.Api.Security;
using DevMania.Application.Abstractions;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Solutions;
using DevMania.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1")]
[Produces("application/json")]
public sealed class SolutionsController(SolutionService solutions) : ControllerBase
{
    [HttpGet("quests/{questId:int}/solutions")]
    [EndpointSummary("Soluções da quest (só para quem já resolveu): filtro likes, used ou mine, por linguagem, paginado; com o comentário do Mestre e as próximas quests.")]
    [ProducesResponseType<SolutionsPageDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<SolutionsPageDto> List(int questId, [FromQuery] SolutionFilter filter = SolutionFilter.Likes,
        [FromQuery] ProgrammingLanguage? language = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default) =>
        solutions.ListAsync(User.GetUserId(), questId, filter, language, page, pageSize, cancellationToken);

    [HttpPost("solutions/{id:guid}/like")]
    [EndpointSummary("Curte ou descurte uma solução (uma curtida por jogador).")]
    [ProducesResponseType<SolutionLikeResponse>(StatusCodes.Status200OK)]
    public Task<SolutionLikeResponse> Like(Guid id, CancellationToken cancellationToken) =>
        solutions.ToggleLikeAsync(User.GetUserId(), id, cancellationToken);

    [HttpGet("solutions/{id:guid}/comments")]
    [EndpointSummary("Comentários de uma solução.")]
    [ProducesResponseType<IReadOnlyList<SolutionCommentDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<SolutionCommentDto>> Comments(Guid id, CancellationToken cancellationToken) =>
        solutions.CommentsAsync(User.GetUserId(), id, cancellationToken);

    [HttpPost("solutions/{id:guid}/comments")]
    [EndpointSummary("Comenta uma solução (até 500 caracteres, um comentário a cada 10 segundos).")]
    [ProducesResponseType<SolutionCommentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public Task<SolutionCommentDto> Comment(Guid id, SolutionCommentRequest request, CancellationToken cancellationToken) =>
        solutions.CommentAsync(User.GetUserId(), id, request.Text, cancellationToken);
}
