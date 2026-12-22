using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Api.IntegrationTests.Infrastructure;
using DevMania.Application.Dtos;
using DevMania.Application.Features.World;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;

namespace DevMania.Api.IntegrationTests;

// Chat da casa pelo WorldHub: só quem está na casa envia e recebe, 1 mensagem por segundo, histórico em memória.
[Collection(ApiCollection.Name)]
public class HouseChatTests(DevManiaApiFactory factory)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [MySqlFact]
    public async Task OnlyPlayersInTheHouse_SendAndReceive_AndTheHistoryLeavesWithThem()
    {
        var host = await NewPlayerAsync();
        var friend = await NewPlayerAsync();
        var stranger = await NewPlayerAsync();
        await BefriendAsync(host, friend);
        var house = $"casa:{host.UserId}";

        await using var hostHub = Connect(host.Token);
        await using var friendHub = Connect(friend.Token);
        await using var strangerHub = Connect(stranger.Token);
        var arrived = Expect<TavernPlayerDto>(hostHub, "PlayerJoined");
        var heard = Expect<ChatLineDto>(friendHub, "ChatMessage");
        var strangerHeard = Expect<ChatLineDto>(strangerHub, "ChatMessage");
        await hostHub.StartAsync();
        await friendHub.StartAsync();
        await strangerHub.StartAsync();

        await hostHub.InvokeAsync<List<TavernPlayerDto>>("JoinRoom", house, 14.0, 10.0);
        var others = await friendHub.InvokeAsync<List<TavernPlayerDto>>("JoinRoom", house, 14.0, 10.0);
        Assert.Contains(others, p => p.UserId == host.UserId && p.JoinedAt > DateTime.UtcNow.AddMinutes(-5));
        Assert.Equal(friend.UserId, (await arrived.Task.WaitAsync(Timeout)).UserId);

        // O estranho não entra na casa e, na Taberna, o chat dele vai para a mesa, não para a casa.
        await Assert.ThrowsAsync<HubException>(() => strangerHub.InvokeAsync<List<TavernPlayerDto>>("JoinRoom", house, 1.0, 1.0));
        await strangerHub.InvokeAsync<List<TavernPlayerDto>>("JoinRoom", "taberna:papo", 1.0, 1.0);
        Assert.Empty(await strangerHub.InvokeAsync<List<ChatLineDto>>("RoomChat"));

        await hostHub.InvokeAsync("SendChat", "bem-vindo!");
        var line = await heard.Task.WaitAsync(Timeout);
        Assert.Equal((host.UserId, "bem-vindo!", house), (line.UserId, line.Text, line.Channel));

        var tooFast = await Assert.ThrowsAsync<HubException>(() => hostHub.InvokeAsync("SendChat", "de novo"));
        Assert.Contains("uma mensagem por segundo", tooFast.Message);

        Assert.Equal(["bem-vindo!"], (await friendHub.InvokeAsync<List<ChatLineDto>>("RoomChat")).Select(l => l.Text));
        await Task.Delay(300);
        Assert.False(strangerHeard.Task.IsCompleted);

        // Todos saem: o histórico some.
        await friendHub.InvokeAsync("LeaveRoom");
        await hostHub.InvokeAsync("LeaveRoom");
        await hostHub.InvokeAsync<List<TavernPlayerDto>>("JoinRoom", house, 14.0, 10.0);
        Assert.Empty(await hostHub.InvokeAsync<List<ChatLineDto>>("RoomChat"));
    }

    private sealed record Player(Guid UserId, string UserName, string Token, HttpClient Client);

    private async Task BefriendAsync(Player a, Player b)
    {
        (await a.Client.PostAsJsonAsync("/api/v1/friends", new { userName = b.UserName })).EnsureSuccessStatusCode();
        var friends = (await b.Client.GetFromJsonAsync<FriendsDto>("/api/v1/friends", Json))!;
        (await b.Client.PostAsync($"/api/v1/friends/{friends.Incoming.Single().FriendshipId}/accept", null)).EnsureSuccessStatusCode();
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

    private static TaskCompletionSource<T> Expect<T>(HubConnection connection, string eventName)
    {
        var source = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On<T>(eventName, payload => source.TrySetResult(payload));
        return source;
    }

    private async Task<Player> NewPlayerAsync()
    {
        var client = factory.CreateClient();
        var email = $"casa-{Guid.NewGuid():N}@exemplo.com";
        var userName = $"c{Guid.NewGuid():N}"[..16];
        await client.PostAsJsonAsync("/api/v1/auth/email-code", new { email });
        var register = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email,
            code = DevManiaApiFactory.FixedEmailCode,
            password = "excalibur1",
            userName,
            displayName = "Morador"
        });
        register.EnsureSuccessStatusCode();

        var auth = (await register.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        client.DefaultRequestHeaders.Authorization = new("Bearer", auth.AccessToken);
        return new Player(auth.Player.UserId, userName, auth.AccessToken, client);
    }
}
