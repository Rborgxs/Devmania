using DevMania.Api.Security;
using DevMania.Application.Common;
using DevMania.Application.Features.Guilds;
using DevMania.Application.Features.Social;
using DevMania.Application.Features.World;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DevMania.Api.Realtime;

// Salas multiplayer do mapa: as salas por tema da Taberna (com chat) e as casas, onde só entram o anfitrião e os amigos dele.
[Authorize]
public sealed class WorldHub(WorldPresence presence, AvatarAppearanceService appearances, HouseService houses, ChatService chat) : Hub
{
    private Guid UserId => Context.User!.GetUserId();

    public async Task<IReadOnlyList<TavernPlayerDto>> JoinRoom(string room, double x, double y)
    {
        if (!WorldPresence.TryParse(room, out var host))
        {
            throw AppException.Validation("invalid_room", "Sala desconhecida.");
        }

        if (host is { } hostId && !await houses.CanVisitAsync(UserId, hostId, Context.ConnectionAborted))
        {
            throw AppException.Conflict("house_not_allowed", "Só os amigos do dono podem entrar nesta casa.");
        }

        var (name, appearance) = await appearances.GetAsync(UserId, Context.ConnectionAborted);
        var (others, me, joined, previous) = presence.Join(room, UserId, Context.ConnectionId, name, appearance, x, y);
        if (previous is not null)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, previous);
            await Clients.Group(previous).SendAsync("PlayerLeft", new { UserId });
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, room);
        // Outra aba do mesmo jogador não é uma entrada nova, mas a posição e a aparência podem ter mudado.
        await Clients.OthersInGroup(room).SendAsync(joined ? "PlayerJoined" : "PlayerMoved",
            joined ? me : new TavernMoveDto(me.UserId, me.X, me.Y, me.Direction, false));
        return others;
    }

    public async Task Move(double x, double y, string direction, bool moving)
    {
        if (presence.Move(UserId, x, y, direction, moving) is var (room, move))
        {
            await Clients.OthersInGroup(room).SendAsync("PlayerMoved", move);
        }
    }

    // Chat da sala da Taberna onde o jogador está.
    public async Task SendChat(string text)
    {
        var room = presence.RoomOf(UserId);
        if (!WorldPresence.IsTavern(room))
        {
            throw AppException.Conflict("no_chat_here", "O chat fica nas salas da Taberna.");
        }

        var line = await chat.SendAsync(UserId, room!, text, Context.ConnectionAborted);
        await Clients.Group(room!).SendAsync("ChatMessage", line);
    }

    public Task LeaveRoom() => LeaveAsync();

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await LeaveAsync();
        await base.OnDisconnectedAsync(exception);
    }

    private async Task LeaveAsync()
    {
        if (presence.Leave(UserId, Context.ConnectionId) is { } room)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, room);
            await Clients.Group(room).SendAsync("PlayerLeft", new { UserId });
        }
    }
}
