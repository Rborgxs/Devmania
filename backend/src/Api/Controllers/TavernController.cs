using DevMania.Api.Security;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Guilds;
using DevMania.Application.Features.World;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/tavern")]
[Produces("application/json")]
public sealed class TavernController(WorldPresence presence, ChatService chat) : ControllerBase
{
    [HttpGet("rooms")]
    [EndpointSummary("As salas por tema da Taberna, com quantos jogadores estão em cada uma.")]
    [ProducesResponseType<IReadOnlyList<TavernThemeDto>>(StatusCodes.Status200OK)]
    public IReadOnlyList<TavernThemeDto> Rooms() =>
        WorldPresence.TavernThemes
            .Select(t => new TavernThemeDto(t.Key, t.Value, presence.Count(WorldPresence.TavernPrefix + t.Key)))
            .ToList();

    [HttpGet("rooms/{theme}/chat")]
    [EndpointSummary("As últimas 50 mensagens de uma sala da Taberna ou do canal Geral (tema \"geral\").")]
    [ProducesResponseType<IReadOnlyList<ChatLineDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<ChatLineDto>> Chat(string theme, CancellationToken cancellationToken) =>
        chat.HistoryAsync(User.GetUserId(), WorldPresence.TavernPrefix + theme, cancellationToken);
}
