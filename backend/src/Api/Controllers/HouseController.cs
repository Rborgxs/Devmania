using DevMania.Api.Security;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Social;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/house")]
[Produces("application/json")]
public sealed class HouseController(HouseService houses) : ControllerBase
{
    [HttpPost("invites")]
    [EndpointSummary("Convida um amigo para visitar a sua casa (chega no inbox dele).")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Invite(HouseInviteRequest request, CancellationToken cancellationToken)
    {
        await houses.InviteAsync(User.GetUserId(), request.FriendId!.Value, cancellationToken);
        return NoContent();
    }
}
