using DevMania.Api.Security;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Guilds;
using DevMania.Application.Features.Social;
using DevMania.Application.Features.World;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DevMania.Api.Realtime;

// Salas multiplayer do mapa: as salas por tema da Taberna e as casas (só o anfitrião e os amigos dele), todas com chat.
[Authorize]
public sealed class WorldHub(WorldPresence presence, AvatarAppearanceService appearances, HouseService houses, ChatService chat,
    HouseChatStore houseChat) : Hub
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
            if (IsHouse(previous) && presence.Count(previous) == 0)
            {
                houseChat.Clear(previous);
            }
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, room);
        if (WorldPresence.IsTavern(room))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, WorldPresence.TavernGeneral);
        }
        else
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, WorldPresence.TavernGeneral);
        }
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

    // Chat da sala onde o jogador está: a mesa da Taberna (gravada no banco) ou a casa (só em memória).
    public async Task SendChat(string text)
    {
        var room = presence.RoomOf(UserId);
        if (WorldPresence.IsTavern(room))
        {
            var line = await chat.SendAsync(UserId, room!, text, Context.ConnectionAborted);
            await Clients.Group(room!).SendAsync("ChatMessage", line);
            return;
        }

        if (IsHouse(room))
        {
            var line = await chat.SendRoomAsync(UserId, room!, text, Context.ConnectionAborted);
            await Clients.Group(room!).SendAsync("ChatMessage", line);
            return;
        }

        throw AppException.Conflict("no_chat_here", "O chat fica nas salas da Taberna e nas casas.");
    }

    // Canal Geral: todos que estão em qualquer sala da Taberna. Gravado no banco, com as regras do chat das salas.
    public async Task SendGeneralChat(string text)
    {
        if (!WorldPresence.IsTavern(presence.RoomOf(UserId)))
        {
            throw AppException.Conflict("no_chat_here", "O canal Geral é de quem está na Taberna.");
        }

        var line = await chat.SendAsync(UserId, WorldPresence.TavernGeneral, text, Context.ConnectionAborted);
        await Clients.Group(WorldPresence.TavernGeneral).SendAsync("ChatMessage", line);
    }

    // Histórico do chat da casa em que o jogador está (vazio fora de uma casa).
    public IReadOnlyList<ChatLineDto> RoomChat()
    {
        var room = presence.RoomOf(UserId);
        return IsHouse(room) ? houseChat.History(room!) : [];
    }

    private static bool IsHouse(string? room) =>
        room is not null && room.StartsWith(WorldPresence.HousePrefix, StringComparison.Ordinal);

    public Task LeaveRoom() => LeaveAsync();

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await LeaveAsync();
        await base.OnDisconnectedAsync(exception);
    }

    private async Task LeaveAsync()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, WorldPresence.TavernGeneral);
        if (presence.Leave(UserId, Context.ConnectionId) is { } room)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, room);
            await Clients.Group(room).SendAsync("PlayerLeft", new { UserId });
            if (IsHouse(room) && presence.Count(room) == 0)
            {
                houseChat.Clear(room);
            }
        }
    }
}
