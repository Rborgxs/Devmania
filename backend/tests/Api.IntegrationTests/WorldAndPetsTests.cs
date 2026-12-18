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
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DevMania.Api.IntegrationTests;

/// <summary>
/// Fase 5c contra o MySQL: o Veterinário (compra cria o estado do pet, alimentar cobra pelo
/// livro-razão, brincar tem espera) e a Taberna pelo WorldHub com dois clientes de verdade.
/// </summary>
[Collection(ApiCollection.Name)]
public class WorldAndPetsTests(DevManiaApiFactory factory)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private const int Frog = 19; // Sapo Compilador: pet comum, 90 de ouro.

    [MySqlFact]
    public async Task Pet_IsBought_Fed_AndPlayedWith()
    {
        var player = await NewPlayerAsync();
        await player.Client.PostAsJsonAsync("/api/v1/dev/wallet/grant", new { currency = "Gold", amount = 500 });
        (await player.Client.PostAsync($"/api/v1/shop/items/{Frog}/purchase", null)).EnsureSuccessStatusCode(); // 550 - 90 = 460

        var pets = (await player.Client.GetFromJsonAsync<List<PetDto>>("/api/v1/pets", Json))!;
        var pet = Assert.Single(pets);
        Assert.Equal((Frog, 100, 100, false), (pet.ItemId, pet.Hunger, pet.Happiness, pet.Sad));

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

        var alone = await worldA.InvokeAsync<List<TavernPlayerDto>>("JoinTavern", 3.0, 4.0);
        var others = await worldB.InvokeAsync<List<TavernPlayerDto>>("JoinTavern", 8.0, 6.0);

        Assert.DoesNotContain(alone, p => p.UserId == b.UserId);
        Assert.Contains(others, p => p.UserId == a.UserId && p.X == 3.0 && p.Y == 4.0);

        var arrival = await joined.Task.WaitAsync(Timeout);
        Assert.Equal((b.UserId, Frog), (arrival.UserId, arrival.Appearance.PetItemId));

        await worldB.InvokeAsync("Move", 9.5, 6.25, "NE", true);
        var move = await moved.Task.WaitAsync(Timeout);
        Assert.Equal((b.UserId, 9.5, 6.25, "NE", true), (move.UserId, move.X, move.Y, move.Direction, move.Moving));

        await worldB.StopAsync();
        var gone = await left.Task.WaitAsync(Timeout);
        Assert.Equal(b.UserId, gone.GetProperty("userId").GetGuid());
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
