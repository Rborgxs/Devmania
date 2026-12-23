using DevMania.Api.Security;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Guilds;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/guilds")]
[Produces("application/json")]
public sealed class GuildsController(GuildService guilds, ChatService chat) : ControllerBase
{
    [HttpGet("mine")]
    [EndpointSummary("A guilda do jogador: membros, desafio do clã, chefe da semana e desafios de duelo (ou null).")]
    [ProducesResponseType<MyGuildDto>(StatusCodes.Status200OK)]
    public Task<MyGuildDto> Mine(CancellationToken cancellationToken) =>
        guilds.GetMineAsync(User.GetUserId(), cancellationToken);

    [HttpGet]
    [EndpointSummary("Busca guildas pelo nome ou pela tag.")]
    [ProducesResponseType<IReadOnlyList<GuildSummaryDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<GuildSummaryDto>> Search([FromQuery] string? q, CancellationToken cancellationToken) =>
        guilds.SearchAsync(q, cancellationToken);

    [HttpGet("invites")]
    [EndpointSummary("Os convites de guilda abertos para o jogador.")]
    [ProducesResponseType<IReadOnlyList<GuildInviteDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<GuildInviteDto>> Invites(CancellationToken cancellationToken) =>
        guilds.InvitesAsync(User.GetUserId(), cancellationToken);

    [HttpGet("availability")]
    [EndpointSummary("Diz se o nome e a tag já são de outra guilda.")]
    [ProducesResponseType<GuildAvailabilityDto>(StatusCodes.Status200OK)]
    public Task<GuildAvailabilityDto> Availability([FromQuery] string? name, [FromQuery] string? tag, CancellationToken cancellationToken) =>
        guilds.AvailabilityAsync(name, tag, cancellationToken);

    [HttpPost]
    [EndpointSummary("Cria uma guilda (100 de ouro); quem cria vira o líder.")]
    [ProducesResponseType<MyGuildDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public Task<MyGuildDto> Create(CreateGuildRequest request, CancellationToken cancellationToken) =>
        guilds.CreateAsync(User.GetUserId(), request, cancellationToken);

    [HttpPost("invites")]
    [EndpointSummary("Convida um jogador pelo nome de usuário (líder e oficiais); o convite chega no inbox.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Invite(GuildInviteRequest request, CancellationToken cancellationToken)
    {
        await guilds.InviteAsync(User.GetUserId(), request, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/join")]
    [EndpointSummary("Entra numa guilda com vaga, sem convite (Procurar guildas → Entrar).")]
    [ProducesResponseType<MyGuildDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public Task<MyGuildDto> Join(Guid id, CancellationToken cancellationToken) =>
        guilds.JoinAsync(User.GetUserId(), id, cancellationToken);

    [HttpPost("invites/{id:guid}/accept")]
    [EndpointSummary("Aceita um convite de guilda.")]
    [ProducesResponseType<MyGuildDto>(StatusCodes.Status200OK)]
    public Task<MyGuildDto> Accept(Guid id, CancellationToken cancellationToken) =>
        guilds.AnswerInviteAsync(User.GetUserId(), id, true, cancellationToken);

    [HttpPost("invites/{id:guid}/decline")]
    [EndpointSummary("Recusa um convite de guilda.")]
    [ProducesResponseType<MyGuildDto>(StatusCodes.Status200OK)]
    public Task<MyGuildDto> Decline(Guid id, CancellationToken cancellationToken) =>
        guilds.AnswerInviteAsync(User.GetUserId(), id, false, cancellationToken);

    [HttpPost("leave")]
    [EndpointSummary("Sai da guilda (o líder passa a liderança antes; o último a sair desfaz a guilda).")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Leave(CancellationToken cancellationToken)
    {
        await guilds.LeaveAsync(User.GetUserId(), cancellationToken);
        return NoContent();
    }

    [HttpDelete("members/{userId:guid}")]
    [EndpointSummary("Expulsa um membro (o líder expulsa qualquer um; o oficial, só membros).")]
    [ProducesResponseType<MyGuildDto>(StatusCodes.Status200OK)]
    public Task<MyGuildDto> Kick(Guid userId, CancellationToken cancellationToken) =>
        guilds.KickAsync(User.GetUserId(), userId, cancellationToken);

    [HttpPut("members/{userId:guid}/role")]
    [EndpointSummary("Muda o cargo de um membro (só o líder; Leader passa a liderança).")]
    [ProducesResponseType<MyGuildDto>(StatusCodes.Status200OK)]
    public Task<MyGuildDto> Role(Guid userId, GuildRoleRequest request, CancellationToken cancellationToken) =>
        guilds.SetRoleAsync(User.GetUserId(), userId, request.Role!.Value, cancellationToken);

    [HttpGet("chat")]
    [EndpointSummary("As últimas 50 mensagens do chat do clã.")]
    [ProducesResponseType<IReadOnlyList<ChatLineDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<ChatLineDto>> Chat(CancellationToken cancellationToken)
    {
        var mine = await guilds.GetMineAsync(User.GetUserId(), cancellationToken);
        return mine.Guild is null ? [] : await chat.HistoryAsync(User.GetUserId(), ChatService.GuildChannel(mine.Guild.Id), cancellationToken);
    }

    [HttpPost("duels")]
    [EndpointSummary("Desafia um membro para um duelo sem rating (vale 2 minutos).")]
    [ProducesResponseType<GuildDuelChallengeDto>(StatusCodes.Status200OK)]
    public Task<GuildDuelChallengeDto> Challenge(GuildDuelRequest request, CancellationToken cancellationToken) =>
        guilds.ChallengeAsync(User.GetUserId(), request, cancellationToken);

    [HttpPost("duels/{id:guid}/accept")]
    [EndpointSummary("Aceita o desafio: a partida começa e os dois vão para o duelo.")]
    [ProducesResponseType<GuildDuelStartedDto>(StatusCodes.Status200OK)]
    public Task<GuildDuelStartedDto> AcceptDuel(Guid id, CancellationToken cancellationToken) =>
        guilds.AcceptDuelAsync(User.GetUserId(), id, cancellationToken);

    [HttpPost("duels/{id:guid}/decline")]
    [EndpointSummary("Recusa (ou cancela) um desafio de duelo.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeclineDuel(Guid id, CancellationToken cancellationToken)
    {
        await guilds.DeclineDuelAsync(User.GetUserId(), id, cancellationToken);
        return NoContent();
    }
}
