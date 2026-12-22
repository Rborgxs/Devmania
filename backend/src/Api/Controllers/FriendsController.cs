using DevMania.Api.Security;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Social;
using DevMania.Application.Features.World;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/friends")]
[Produces("application/json")]
public sealed class FriendsController(FriendService friends, FriendDuelService duels, WorldPresence presence) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Amigos, convites recebidos e convites enviados.")]
    [ProducesResponseType<FriendsDto>(StatusCodes.Status200OK)]
    public async Task<FriendsDto> List(CancellationToken cancellationToken) =>
        WithPresence(await friends.ListAsync(User.GetUserId(), cancellationToken));

    // "Na Taberna · JavaScript" para os amigos que estão numa sala da Taberna agora.
    private FriendsDto WithPresence(FriendsDto dto) => dto with
    {
        Friends = dto.Friends.Select(f => presence.RoomOf(f.UserId) is { } room && WorldPresence.IsTavern(room)
            ? f with { Where = $"Na Taberna · {WorldPresence.TavernThemes[room[WorldPresence.TavernPrefix.Length..]]}" }
            : f).ToList()
    };

    [HttpPost]
    [EndpointSummary("Convida um jogador pelo nome de usuário.")]
    [ProducesResponseType<FriendsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public Task<FriendsDto> Invite(FriendInviteRequest request, CancellationToken cancellationToken) =>
        friends.InviteAsync(User.GetUserId(), request.UserName, cancellationToken);

    [HttpPost("{id:guid}/accept")]
    [EndpointSummary("Aceita um convite recebido.")]
    [ProducesResponseType<FriendsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public Task<FriendsDto> Accept(Guid id, CancellationToken cancellationToken) =>
        friends.AcceptAsync(User.GetUserId(), id, cancellationToken);

    [HttpPost("{id:guid}/decline")]
    [EndpointSummary("Recusa um convite recebido.")]
    [ProducesResponseType<FriendsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<FriendsDto> Decline(Guid id, CancellationToken cancellationToken) =>
        friends.RemoveAsync(User.GetUserId(), id, cancellationToken);

    [HttpPost("{userId:guid}/duels")]
    [EndpointSummary("Desafia um amigo para um duelo amistoso (melhor de 3, sem rating, bits nem ouro). O convite vale 2 minutos.")]
    [ProducesResponseType<FriendDuelChallengeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<FriendDuelChallengeDto> Challenge(Guid userId, FriendDuelRequest request, CancellationToken cancellationToken) =>
        duels.ChallengeAsync(User.GetUserId(), userId, request.Mode!.Value, cancellationToken);

    [HttpPost("duels/{id:guid}/accept")]
    [EndpointSummary("Aceita o desafio de um amigo e cria a partida amistosa.")]
    [ProducesResponseType<FriendDuelStartedDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<FriendDuelStartedDto> AcceptDuel(Guid id, CancellationToken cancellationToken) =>
        duels.AcceptAsync(User.GetUserId(), id, cancellationToken);

    [HttpPost("duels/{id:guid}/decline")]
    [EndpointSummary("Recusa um desafio recebido ou cancela um enviado.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeclineDuel(Guid id, CancellationToken cancellationToken)
    {
        await duels.DeclineAsync(User.GetUserId(), id, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Cancela um convite enviado ou desfaz a amizade.")]
    [ProducesResponseType<FriendsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<FriendsDto> Remove(Guid id, CancellationToken cancellationToken) =>
        friends.RemoveAsync(User.GetUserId(), id, cancellationToken);
}
