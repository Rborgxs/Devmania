using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Api.IntegrationTests.Infrastructure;
using DevMania.Application.Dtos;
using DevMania.Application.Features.World;
using DevMania.Domain.Enums;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;

namespace DevMania.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class SocialTests(DevManiaApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed record Player(Guid UserId, string UserName, string Token, HttpClient Client);

    [MySqlFact]
    public async Task NewPlayer_HasTheWelcome_AndAStreakOfZero()
    {
        var player = await NewPlayerAsync();

        var inbox = (await player.Client.GetFromJsonAsync<InboxDto>("/api/v1/inbox", Json))!;
        var welcome = Assert.Single(inbox.Messages);
        Assert.Equal((InboxKind.Welcome, 1), (welcome.Kind, inbox.Unread));

        var me = (await player.Client.GetFromJsonAsync<PlayerMeResponse>("/api/v1/players/me", Json))!;
        Assert.Equal((0, 0, 1), (me.Streak!.Current, me.Streak.Best, me.UnreadInbox));

        var read = await player.Client.PostAsync($"/api/v1/inbox/{welcome.Id}/read", null);
        Assert.Equal(0, (await read.Content.ReadFromJsonAsync<InboxDto>(Json))!.Unread);
        Assert.Equal(HttpStatusCode.NotFound, (await player.Client.PostAsync($"/api/v1/inbox/{Guid.NewGuid()}/read", null)).StatusCode);
        (await player.Client.PostAsync("/api/v1/inbox/read-all", null)).EnsureSuccessStatusCode();
    }

    [MySqlFact]
    public async Task Invite_Accept_AndUnfriend_BetweenTwoAccounts()
    {
        var a = await NewPlayerAsync();
        var b = await NewPlayerAsync();

        var sent = await a.Client.PostAsJsonAsync("/api/v1/friends", new { userName = b.UserName });
        sent.EnsureSuccessStatusCode();
        var invite = Assert.Single((await sent.Content.ReadFromJsonAsync<FriendsDto>(Json))!.Outgoing);

        var again = await b.Client.PostAsJsonAsync("/api/v1/friends", new { userName = a.UserName });
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await a.Client.PostAsJsonAsync("/api/v1/friends", new { userName = a.UserName })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await a.Client.PostAsJsonAsync("/api/v1/friends", new { userName = "ninguem-aqui" })).StatusCode);

        var inbox = (await b.Client.GetFromJsonAsync<InboxDto>("/api/v1/inbox", Json))!;
        Assert.Contains(inbox.Messages, m => m.Kind == InboxKind.FriendInvite && m.RefId == invite.FriendshipId);

        var accepted = await b.Client.PostAsync($"/api/v1/friends/{invite.FriendshipId}/accept", null);
        accepted.EnsureSuccessStatusCode();
        Assert.Equal(a.UserId, Assert.Single((await accepted.Content.ReadFromJsonAsync<FriendsDto>(Json))!.Friends).UserId);

        var removed = await a.Client.DeleteAsync($"/api/v1/friends/{invite.FriendshipId}");
        Assert.Empty((await removed.Content.ReadFromJsonAsync<FriendsDto>(Json))!.Friends);
        Assert.Empty((await b.Client.GetFromJsonAsync<FriendsDto>("/api/v1/friends", Json))!.Friends);
    }

    [MySqlFact]
    public async Task HouseInvite_GoesToTheInbox_AndOnlyFriendsEnterTheHouse()
    {
        var host = await NewPlayerAsync();
        var friend = await NewPlayerAsync();
        var stranger = await NewPlayerAsync();

        var early = await host.Client.PostAsJsonAsync("/api/v1/house/invites", new { friendId = friend.UserId });
        Assert.Equal(HttpStatusCode.Conflict, early.StatusCode);

        var sent = await host.Client.PostAsJsonAsync("/api/v1/friends", new { userName = friend.UserName });
        var invite = Assert.Single((await sent.Content.ReadFromJsonAsync<FriendsDto>(Json))!.Outgoing);
        (await friend.Client.PostAsync($"/api/v1/friends/{invite.FriendshipId}/accept", null)).EnsureSuccessStatusCode();

        var house = await host.Client.PostAsJsonAsync("/api/v1/house/invites", new { friendId = friend.UserId });
        Assert.Equal(HttpStatusCode.NoContent, house.StatusCode);
        var inbox = (await friend.Client.GetFromJsonAsync<InboxDto>("/api/v1/inbox", Json))!;
        Assert.Contains(inbox.Messages, m => m.Kind == InboxKind.HouseInvite && m.RefId == host.UserId);

        var room = $"casa:{host.UserId}";
        await using var hostHub = Connect(host.Token);
        await using var friendHub = Connect(friend.Token);
        await using var strangerHub = Connect(stranger.Token);
        await Task.WhenAll(hostHub.StartAsync(), friendHub.StartAsync(), strangerHub.StartAsync());

        Assert.Empty(await hostHub.InvokeAsync<List<TavernPlayerDto>>("JoinRoom", room, 14.0, 10.0));
        var others = await friendHub.InvokeAsync<List<TavernPlayerDto>>("JoinRoom", room, 14.0, 11.0);
        Assert.Equal(host.UserId, Assert.Single(others).UserId);
        await Assert.ThrowsAsync<HubException>(() => strangerHub.InvokeAsync<List<TavernPlayerDto>>("JoinRoom", room, 14.0, 11.0));
    }

    private HubConnection Connect(string token) =>
        new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, "/hubs/world"), options =>
            {
                options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                options.Transports = HttpTransportType.LongPolling;
                options.AccessTokenProvider = () => Task.FromResult<string?>(token);
            })
            .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
            .Build();

    private async Task<Player> NewPlayerAsync()
    {
        var client = factory.CreateClient();
        var email = $"social-{Guid.NewGuid():N}@exemplo.com";
        var userName = $"s{Guid.NewGuid():N}"[..16];
        await client.PostAsJsonAsync("/api/v1/auth/email-code", new { email });
        var register = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email,
            code = DevManiaApiFactory.FixedEmailCode,
            password = "excalibur1",
            userName,
            displayName = "Aventureiro"
        });
        register.EnsureSuccessStatusCode();

        var auth = (await register.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        client.DefaultRequestHeaders.Authorization = new("Bearer", auth.AccessToken);
        return new Player(auth.Player.UserId, userName, auth.AccessToken, client);
    }
}
