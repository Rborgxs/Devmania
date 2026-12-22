using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Api.IntegrationTests.Infrastructure;
using DevMania.Application.Dtos;
using DevMania.Infrastructure.Data;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DevMania.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class DuelHubTests(DevManiaApiFactory factory)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [MySqlFact]
    public async Task FullRankedMatch_ThroughTheHubs()
    {
        var a = await NewPlacedPlayerAsync();
        var b = await NewPlacedPlayerAsync();

        // ---------- Fila ----------
        await using var queueA = Connect("/hubs/matchmaking", a.Token);
        await using var queueB = Connect("/hubs/matchmaking", b.Token);
        var foundA = Expect<MatchFoundDto>(queueA, "MatchFound");
        var foundB = Expect<MatchFoundDto>(queueB, "MatchFound");
        var statusA = Expect<QueueStatusDto>(queueA, "QueueStatus");
        await queueA.StartAsync();
        await queueB.StartAsync();

        await queueA.InvokeAsync("EnterQueue", "Fit");
        Assert.Equal(50, (await statusA.Task.WaitAsync(Timeout)).Window);
        await queueB.InvokeAsync("EnterQueue", "Fit");

        var matchId = (await foundA.Task.WaitAsync(Timeout)).MatchId;
        Assert.Equal(matchId, (await foundB.Task.WaitAsync(Timeout)).MatchId);

        // ---------- Partida ----------
        await using var duelA = Connect("/hubs/duel", a.Token);
        await using var duelB = Connect("/hubs/duel", b.Token);
        var resultA = Expect<DuelValidationResultDto>(duelA, "ValidationResult");
        var firstRoundWon = Expect<JsonElement>(duelB, "RoundWon");
        var secondRound = ExpectWhere<RoundStartedDto>(duelA, "RoundStarted", r => r.Round == 2);
        var endedA = Expect<MatchRewardDto>(duelA, "MatchEnded");
        var endedB = Expect<MatchRewardDto>(duelB, "MatchEnded");
        var progressB = Expect<OpponentProgressDto>(duelB, "OpponentProgress");
        await duelA.StartAsync();
        await duelB.StartAsync();

        var stateA = await duelA.InvokeAsync<MatchStateDto>("JoinMatch", matchId);
        var stateB = await duelB.InvokeAsync<MatchStateDto>("JoinMatch", matchId);
        Assert.Equal(a.UserId, stateA.You);
        Assert.Equal(b.UserId, stateB.You);
        Assert.Equal(1, stateA.Round);
        Assert.NotNull(stateA.Problem);
        Assert.Equal(stateA.Problem!.Id, stateB.Problem!.Id);
        Assert.True(stateA.RoundDeadline > stateA.ServerTime);
        Assert.All(stateA.Players, p => Assert.False(string.IsNullOrEmpty(p.Skin)));

        // Testar: só para quem testou, e o oponente vê apenas a contagem.
        var test = await duelA.InvokeAsync<DuelValidationResultDto>("Test", matchId, "function solve() { return 1; }");
        Assert.All(test.Tests, t => Assert.False(t.Hidden));
        var progress = await progressB.Task.WaitAsync(Timeout);
        Assert.Equal((a.UserId, test.PassedTests, test.TotalTests), (progress.PlayerId, progress.Passed, progress.Total));
        Assert.False(resultA.Task.IsCompleted);

        // Rodada 1: A envia e passa.
        await duelA.InvokeAsync("Submit", matchId, "function solve() { return 1; }");
        Assert.True((await resultA.Task.WaitAsync(Timeout)).Passed);
        var won = await firstRoundWon.Task.WaitAsync(Timeout);
        Assert.Equal(a.UserId, won.GetProperty("winnerId").GetGuid());

        // Rodada 2: os dois seguem; A vence de novo e leva a partida por 2 a 0.
        var round2 = await secondRound.Task.WaitAsync(Timeout);
        Assert.Equal("NewRound", round2.Reason);
        await duelA.InvokeAsync("Submit", matchId, "function solve() { return 2; }");

        var rewardA = await endedA.Task.WaitAsync(Timeout);
        var rewardB = await endedB.Task.WaitAsync(Timeout);
        Assert.Equal(DuelResult.Victory, rewardA.Result);
        Assert.Equal(DuelResult.Defeat, rewardB.Result);
        Assert.Equal(30, rewardA.Gold);
        Assert.Equal(10, rewardB.Gold);
        Assert.Equal(2, rewardA.Score[a.UserId]);
        // Pedra 3 ainda é liga da base: o rating não aparece no pop-up.
        Assert.False(rewardA.RatingVisible);

        // Bits da semana: 2 a 0 no Fit vale 125; a derrota sem rodada vale 0, mas conta para o mínimo.
        Assert.Equal((125m, true), (rewardA.Bits, rewardA.BitsCounted));
        Assert.Equal((0m, true), (rewardB.Bits, rewardB.BitsCounted));

        // O resumo REST bate com o pop-up.
        var summary = await a.Client.GetFromJsonAsync<MatchSummaryDto>($"/api/v1/matches/{matchId}", Json);
        Assert.Equal(a.UserId, summary!.WinnerId);
    }

    [MySqlFact]
    public async Task Hubs_RequireAuthentication()
    {
        await using var connection = Connect("/hubs/duel", token: null);
        await Assert.ThrowsAnyAsync<Exception>(() => connection.StartAsync());
    }

    [MySqlFact]
    public async Task EnterQueue_WithoutPlacement_ReturnsTheGameMessage()
    {
        var player = await NewPlayerAsync();
        await using var queue = Connect("/hubs/matchmaking", player.Token);
        await queue.StartAsync();

        var error = await Assert.ThrowsAsync<HubException>(() => queue.InvokeAsync("EnterQueue", "Fit"));
        Assert.Contains("colocação", error.Message);
    }

    private sealed record Player(Guid UserId, string Token, HttpClient Client);

    private HubConnection Connect(string path, string? token) =>
        new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, path), options =>
            {
                options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                // O TestServer não tem WebSocket pelo handler; o long polling manda o token no cabeçalho.
                options.Transports = HttpTransportType.LongPolling;
                if (token is not null)
                {
                    options.AccessTokenProvider = () => Task.FromResult<string?>(token);
                }
            })
            .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
            .Build();

    private static TaskCompletionSource<T> Expect<T>(HubConnection connection, string eventName) =>
        ExpectWhere<T>(connection, eventName, _ => true);

    private static TaskCompletionSource<T> ExpectWhere<T>(HubConnection connection, string eventName, Func<T, bool> match)
    {
        var source = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On<T>(eventName, payload =>
        {
            if (match(payload))
            {
                source.TrySetResult(payload);
            }
        });
        return source;
    }

    private async Task<Player> NewPlayerAsync()
    {
        var client = factory.CreateClient();
        var email = $"hub-{Guid.NewGuid():N}@exemplo.com";
        await client.PostAsJsonAsync("/api/v1/auth/email-code", new { email });
        var register = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email,
            code = DevManiaApiFactory.FixedEmailCode,
            password = "excalibur1",
            userName = $"h{Guid.NewGuid():N}"[..16],
            displayName = "Duelista do hub"
        });
        register.EnsureSuccessStatusCode();

        var auth = (await register.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        client.DefaultRequestHeaders.Authorization = new("Bearer", auth.AccessToken);
        return new Player(auth.Player.UserId, auth.AccessToken, client);
    }

    private async Task<Player> NewPlacedPlayerAsync()
    {
        var player = await NewPlayerAsync();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DevManiaDbContext>();
        var league = await db.PlayerLeagues.SingleAsync(l => l.UserId == player.UserId);
        league.CompletePlacement(150);
        await db.SaveChangesAsync();
        return player;
    }
}
