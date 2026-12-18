using DevMania.Api.Security;
using DevMania.Application.Features.World;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DevMania.Api.Realtime;

[Authorize]
public sealed class WorldHub(TavernPresence tavern, AvatarAppearanceService appearances) : Hub
{
    public const string TavernGroup = "taberna";

    private Guid UserId => Context.User!.GetUserId();

    public async Task<IReadOnlyList<TavernPlayerDto>> JoinTavern(double x, double y)
    {
        var (name, appearance) = await appearances.GetAsync(UserId, Context.ConnectionAborted);
        var (others, me, joined) = tavern.Join(UserId, Context.ConnectionId, name, appearance, x, y);
        await Groups.AddToGroupAsync(Context.ConnectionId, TavernGroup);

        // Outra aba do mesmo jogador não é uma entrada nova, mas a posição e a aparência podem ter mudado.
        await Clients.OthersInGroup(TavernGroup).SendAsync(joined ? "PlayerJoined" : "PlayerMoved",
            joined ? me : new TavernMoveDto(me.UserId, me.X, me.Y, me.Direction, false));
        return others;
    }

    public async Task Move(double x, double y, string direction, bool moving)
    {
        if (tavern.Move(UserId, x, y, direction, moving) is { } move)
        {
            await Clients.OthersInGroup(TavernGroup).SendAsync("PlayerMoved", move);
        }
    }

    public Task LeaveTavern() => LeaveAsync();

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await LeaveAsync();
        await base.OnDisconnectedAsync(exception);
    }

    private async Task LeaveAsync()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, TavernGroup);
        if (tavern.Leave(UserId, Context.ConnectionId) is { } left)
        {
            await Clients.Group(TavernGroup).SendAsync("PlayerLeft", new { UserId = left });
        }
    }
}
