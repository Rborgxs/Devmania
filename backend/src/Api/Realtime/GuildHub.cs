using DevMania.Api.Security;
using DevMania.Application.Abstractions;
using DevMania.Application.Features.Guilds;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DevMania.Api.Realtime;

// Chat do clã e avisos da guilda (desafios de duelo, mudanças de membros). Cada membro entra no grupo da sua guilda.
[Authorize]
public sealed class GuildHub(IGuildRepository guilds, ChatService chat) : Hub
{
    public const string ChatEvent = "ChatMessage";

    public static string GroupOf(Guid guildId) => ChatService.GuildChannel(guildId);

    private Guid UserId => Context.User!.GetUserId();

    public override async Task OnConnectedAsync()
    {
        if (await guilds.GetMembershipAsync(UserId, Context.ConnectionAborted) is { } membership)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, GroupOf(membership.GuildId));
            await Clients.OthersInGroup(GroupOf(membership.GuildId)).SendAsync(GuildService.PresenceEvent, new { UserId });
        }

        await base.OnConnectedAsync();
    }

    // O salão online dos outros membros recarrega quando alguém entra ou sai.
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = UserId;
        if (await guilds.GetMembershipAsync(userId, CancellationToken.None) is { } membership)
        {
            await Clients.OthersInGroup(GroupOf(membership.GuildId)).SendAsync(GuildService.PresenceEvent, new { UserId = userId });
        }

        await base.OnDisconnectedAsync(exception);
    }

    // Depois de entrar numa guilda (ou trocar), o cliente pede para entrar no grupo.
    public async Task Rejoin()
    {
        if (await guilds.GetMembershipAsync(UserId, Context.ConnectionAborted) is { } membership)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, GroupOf(membership.GuildId));
        }
    }

    public async Task SendChat(string text)
    {
        var membership = await guilds.GetMembershipAsync(UserId, Context.ConnectionAborted)
            ?? throw new HubException("Você não está numa guilda.");
        var line = await chat.SendAsync(UserId, GroupOf(membership.GuildId), text, Context.ConnectionAborted);
        await Clients.Group(GroupOf(membership.GuildId)).SendAsync(ChatEvent, line);
    }
}

public sealed class GuildHubNotifier(IHubContext<GuildHub> hub) : IGuildNotifier
{
    public Task ToGuildAsync(Guid guildId, string eventName, object payload) =>
        hub.Clients.Group(GuildHub.GroupOf(guildId)).SendAsync(eventName, payload);

    public Task ToPlayerAsync(Guid userId, string eventName, object payload) =>
        hub.Clients.User(userId.ToString()).SendAsync(eventName, payload);
}
