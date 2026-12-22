using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Api.IntegrationTests.Infrastructure;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Pets;
using DevMania.Application.Features.World;
using DevMania.Domain.Enums;
using DevMania.Infrastructure.Data;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DevMania.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class WorldAndPetsTests(DevManiaApiFactory factory)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private const int Frog = 43; // Ovelha: pet raro, 90 de ouro.

    [MySqlFact]
    public async Task Pet_IsBought_Fed_AndPlayedWith()
    {
        var player = await NewPlayerAsync();
        await player.Client.PostAsJsonAsync("/api/v1/dev/wallet/grant", new { currency = "Gold", amount = 500 });
        var tooLong = await player.Client.PostAsJsonAsync($"/api/v1/shop/items/{Frog}/purchase", new { nickname = new string('x', 21) });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, tooLong.StatusCode);
        (await player.Client.PostAsJsonAsync($"/api/v1/shop/items/{Frog}/purchase", new { nickname = "Lã" })).EnsureSuccessStatusCode(); // 550 - 90 = 460

        var pets = (await player.Client.GetFromJsonAsync<List<PetDto>>("/api/v1/pets", Json))!;
        var pet = Assert.Single(pets);
        Assert.Equal((Frog, "Lã", 100, 100, false), (pet.ItemId, pet.Nickname, pet.Hunger, pet.Happiness, pet.Sad));

        var renamed = await player.Client.PutAsJsonAsync($"/api/v1/pets/{Frog}/name", new { name = "Nuvem" });
        renamed.EnsureSuccessStatusCode();
        Assert.Equal("Nuvem", (await renamed.Content.ReadFromJsonAsync<PetDto>(Json))!.Nickname);
        var blank = await player.Client.PutAsJsonAsync($"/api/v1/pets/{Frog}/name", new { name = " " });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, blank.StatusCode);

        var fed = await player.Client.PostAsJsonAsync($"/api/v1/pets/{Frog}/care", new { action = "Feed" });
        fed.EnsureSuccessStatusCode();
        Assert.Equal(455, (await fed.Content.ReadFromJsonAsync<PetCareResultDto>(Json))!.Wallet.Gold);

        (await player.Client.PostAsJsonAsync($"/api/v1/pets/{Frog}/care", new { action = "Play" })).EnsureSuccessStatusCode();
        var tired = await player.Client.PostAsJsonAsync($"/api/v1/pets/{Frog}/care", new { action = "Play" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, tired.StatusCode);

        var notMine = await player.Client.PostAsJsonAsync("/api/v1/pets/9/care", new { action = "Feed" });
        Assert.Equal(HttpStatusCode.NotFound, notMine.StatusCode);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DevManiaDbContext>();
        Assert.Equal(1, await db.LedgerEntries.CountAsync(e => e.UserId == player.UserId && e.Reason == LedgerReason.PetFood));
        Assert.Equal(1, await db.PetStates.CountAsync(p => p.UserId == player.UserId));
    }

    [MySqlFact]
    public async Task Tavern_PlayersSeeEachOther_Move_AndLeave()
    {
        var a = await NewPlayerAsync();
        var b = await NewPlayerAsync();

        // B equipa o pet: a aparência vai junto quando entra na Taberna.
        await b.Client.PostAsJsonAsync("/api/v1/dev/wallet/grant", new { currency = "Gold", amount = 500 });
        (await b.Client.PostAsync($"/api/v1/shop/items/{Frog}/purchase", null)).EnsureSuccessStatusCode();
        (await b.Client.PutAsJsonAsync("/api/v1/inventory/equipment/Pet", new { itemId = Frog })).EnsureSuccessStatusCode();

        await using var worldA = Connect(a.Token);
        await using var worldB = Connect(b.Token);
        var joined = Expect<TavernPlayerDto>(worldA, "PlayerJoined");
        var moved = Expect<TavernMoveDto>(worldA, "PlayerMoved");
        var left = Expect<JsonElement>(worldA, "PlayerLeft");
        await worldA.StartAsync();
        await worldB.StartAsync();

        var alone = await worldA.InvokeAsync<List<TavernPlayerDto>>("JoinRoom", "taberna:javascript", 3.0, 4.0);
        var others = await worldB.InvokeAsync<List<TavernPlayerDto>>("JoinRoom", "taberna:javascript", 8.0, 6.0);

        Assert.DoesNotContain(alone, p => p.UserId == b.UserId);
        Assert.Contains(others, p => p.UserId == a.UserId && p.X == 3.0 && p.Y == 4.0);

        var arrival = await joined.Task.WaitAsync(Timeout);
        Assert.Equal((b.UserId, "ovelha", "cavaleiro-1"), (arrival.UserId, arrival.Appearance.Pet, arrival.Appearance.Skin));

        await worldB.InvokeAsync("Move", 9.5, 6.25, "cima", true);
        var move = await moved.Task.WaitAsync(Timeout);
        Assert.Equal((b.UserId, 9.5, 6.25, "cima", true), (move.UserId, move.X, move.Y, move.Direction, move.Moving));

        await worldB.StopAsync();
        var gone = await left.Task.WaitAsync(Timeout);
        Assert.Equal(b.UserId, gone.GetProperty("userId").GetGuid());
    }

    [MySqlFact]
    public async Task TavernGeneral_ReachesEveryRoom_ButNotWhoIsOutside()
    {
        var a = await NewPlayerAsync();
        var b = await NewPlayerAsync();
        var outside = await NewPlayerAsync();

        await using var worldA = Connect(a.Token);
        await using var worldB = Connect(b.Token);
        await using var worldOut = Connect(outside.Token);
        var heardByB = Expect<ChatLineDto>(worldB, "ChatMessage");
        var heardOutside = Expect<ChatLineDto>(worldOut, "ChatMessage");
        await worldA.StartAsync();
        await worldB.StartAsync();
        await worldOut.StartAsync();

        await worldA.InvokeAsync<List<TavernPlayerDto>>("JoinRoom", "taberna:javascript", 3.0, 4.0);
        await worldB.InvokeAsync<List<TavernPlayerDto>>("JoinRoom", "taberna:papo", 3.0, 4.0);
        await Assert.ThrowsAsync<HubException>(() => worldOut.InvokeAsync<List<TavernPlayerDto>>("JoinRoom", "taberna:geral", 1.0, 1.0));
        await Assert.ThrowsAsync<HubException>(() => worldOut.InvokeAsync("SendGeneralChat", "oi?"));

        await worldA.InvokeAsync("SendGeneralChat", "boa noite, Taberna!");
        var line = await heardByB.Task.WaitAsync(Timeout);
        Assert.Equal((a.UserId, "boa noite, Taberna!", "taberna:geral"), (line.UserId, line.Text, line.Channel));

        var tooFast = await Assert.ThrowsAsync<HubException>(() => worldA.InvokeAsync("SendGeneralChat", "de novo"));
        Assert.Contains("uma mensagem por segundo", tooFast.Message);

        var history = (await b.Client.GetFromJsonAsync<List<ChatLineDto>>("/api/v1/tavern/rooms/geral/chat", Json))!;
        Assert.Contains(history, l => l.Text == "boa noite, Taberna!");
        Assert.DoesNotContain((await b.Client.GetFromJsonAsync<List<TavernThemeDto>>("/api/v1/tavern/rooms", Json))!, r => r.Id == "geral");

        await Task.Delay(300);
        Assert.False(heardOutside.Task.IsCompleted);
    }

    private sealed record Player(Guid UserId, string Token, HttpClient Client);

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
        var email = $"mundo-{Guid.NewGuid():N}@exemplo.com";
        await client.PostAsJsonAsync("/api/v1/auth/email-code", new { email });
        var register = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email,
            code = DevManiaApiFactory.FixedEmailCode,
            password = "excalibur1",
            userName = $"m{Guid.NewGuid():N}"[..16],
            displayName = "Aventureiro"
        });
        register.EnsureSuccessStatusCode();

        var auth = (await register.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        client.DefaultRequestHeaders.Authorization = new("Bearer", auth.AccessToken);
        return new Player(auth.Player.UserId, auth.AccessToken, client);
    }
}
