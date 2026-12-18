using DevMania.Api.Security;
using DevMania.Application.Features.Duels;
using DevMania.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DevMania.Api.Realtime;

[Authorize]
public sealed class MatchmakingHub(MatchmakingService matchmaking) : Hub
{
    private Guid UserId => Context.User!.GetUserId();

    public Task EnterQueue(GameMode mode) => matchmaking.EnterAsync(UserId, mode, Context.ConnectionAborted);

    public void LeaveQueue() => matchmaking.Leave(UserId);

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        matchmaking.Leave(UserId);
        return base.OnDisconnectedAsync(exception);
    }
}
