using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Api.IntegrationTests.Infrastructure;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Domain.Enums;
using DevMania.Domain.Mentor;
using DevMania.Domain.Tournaments;
using DevMania.Infrastructure.Data;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DevMania.Api.IntegrationTests;

// Fase 6: Mestre, Academia, Taberna, Guildas e Torneios pelas rotas e pelos hubs.
[Collection(ApiCollection.Name)]
public class Phase6Tests(DevManiaApiFactory factory)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed record Player(Guid UserId, string UserName, string Token, HttpClient Client);

    [MySqlFact]
    public async Task Mentor_StartsWithTheFirstAdvice_AndAnswersTheReadyQuestions()
    {
        var player = await NewPlayerAsync();

        var today = (await player.Client.GetFromJsonAsync<MentorTodayDto>("/api/v1/mentor/today", Json))!;
        Assert.Equal(AdviceKind.Start, Assert.Single(today.Advice).Kind);

        var answer = await player.Client.PostAsJsonAsync("/api/v1/mentor/chat", new { question = "WhatNext" }, Json);
        answer.EnsureSuccessStatusCode();
        Assert.Equal(MentorQuestion.WhatNext, (await answer.Content.ReadFromJsonAsync<MentorChatAnswerDto>(Json))!.Question);

        Assert.Equal(HttpStatusCode.BadRequest, (await player.Client.PostAsJsonAsync("/api/v1/mentor/chat", new { }, Json)).StatusCode);
    }

    [MySqlFact]
    public async Task Academy_SellsATraining_ForGold()
    {
        var player = await NewPlayerAsync();
        var overview = (await player.Client.GetFromJsonAsync<AcademyOverviewDto>("/api/v1/academy/topics", Json))!;
        var topic = overview.Topics.First(t => t.Easy > 0);

        var bought = await player.Client.PostAsJsonAsync("/api/v1/academy/sessions",
            new { topic = topic.Topic, difficulty = "Easy", count = 1 }, Json);
        bought.EnsureSuccessStatusCode();
        var session = (await bought.Content.ReadFromJsonAsync<TrainingSessionDto>(Json))!;

        Assert.Single(session.Items);
        Assert.Equal(50 - 12, (await MeAsync(player)).Gold);
        Assert.Equal(HttpStatusCode.OK, (await player.Client.GetAsync($"/api/v1/academy/sessions/{session.Id}")).StatusCode);

        var tooMany = await player.Client.PostAsJsonAsync("/api/v1/academy/sessions", new { topic = topic.Topic, difficulty = "Hard", count = 5 }, Json);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, tooMany.StatusCode);
    }

    [MySqlFact]
    public async Task Tavern_RoomsByTheme_WithChatThroughTheWorldHub()
    {
        var player = await NewPlayerAsync();
        var rooms = (await player.Client.GetFromJsonAsync<List<TavernThemeDto>>("/api/v1/tavern/rooms", Json))!;
        Assert.Contains(rooms, r => r.Id == "javascript");

        await using var world = Connect(player.Token, "/hubs/world");
        var received = Expect<ChatLineDto>(world, "ChatMessage");
        await world.StartAsync();
        await world.InvokeAsync<List<JsonElement>>("JoinRoom", "taberna:javascript", 3.0, 4.0);
        await world.InvokeAsync("SendChat", "alguém aí usa reduce?");

        Assert.Equal("taberna:javascript", (await received.Task.WaitAsync(Timeout)).Channel);
        var history = (await player.Client.GetFromJsonAsync<List<ChatLineDto>>("/api/v1/tavern/rooms/javascript/chat", Json))!;
        Assert.Contains(history, l => l.Text == "alguém aí usa reduce?");
    }

    [MySqlFact]
    public async Task Guild_CreateInviteAccept_AndTheClanChatThroughTheGuildHub()
    {
        var leader = await NewPlayerAsync();
        var member = await NewPlayerAsync();
        var outsider = await NewPlayerAsync();
        await GrantAsync(leader, Currency.Gold, 200);

        var tag = $"T{Random.Shared.Next(100, 999)}";
        Assert.Equal(new GuildAvailabilityDto(false, false),
            await leader.Client.GetFromJsonAsync<GuildAvailabilityDto>($"/api/v1/guilds/availability?name=Guilda%20{tag}&tag={tag}", Json));
        var created = await leader.Client.PostAsJsonAsync("/api/v1/guilds",
            new { name = $"Guilda {tag}", tag, emblemIcon = "flame", emblemColor = "vermelho" }, Json);
        created.EnsureSuccessStatusCode();
        var guild = (await created.Content.ReadFromJsonAsync<MyGuildDto>(Json))!.Guild!;
        Assert.Equal(DevMania.Domain.Guilds.GuildRole.Leader, guild.MyRole);
        Assert.Equal(("flame", "vermelho"), (guild.EmblemIcon, guild.EmblemColor));
        Assert.Equal(new GuildAvailabilityDto(true, true),
            await leader.Client.GetFromJsonAsync<GuildAvailabilityDto>($"/api/v1/guilds/availability?name=Guilda%20{tag}&tag={tag.ToLowerInvariant()}", Json));

        Assert.Equal(HttpStatusCode.NoContent,
            (await leader.Client.PostAsJsonAsync("/api/v1/guilds/invites", new { userName = member.UserName }, Json)).StatusCode);
        var inbox = (await member.Client.GetFromJsonAsync<InboxDto>("/api/v1/inbox", Json))!;
        var invite = inbox.Messages.Single(m => m.Kind == InboxKind.GuildInvite);
        var open = Assert.Single((await member.Client.GetFromJsonAsync<List<GuildInviteDto>>("/api/v1/guilds/invites", Json))!);
        Assert.Equal((invite.RefId, guild.Id, "flame"), (open.Id, open.GuildId, open.EmblemIcon));
        var accepted = await member.Client.PostAsync($"/api/v1/guilds/invites/{invite.RefId}/accept", null);
        accepted.EnsureSuccessStatusCode();
        Assert.Equal(guild.Id, (await accepted.Content.ReadFromJsonAsync<MyGuildDto>(Json))!.Guild!.Id);
        Assert.Empty((await member.Client.GetFromJsonAsync<List<GuildInviteDto>>("/api/v1/guilds/invites", Json))!);
        Assert.Contains((await leader.Client.GetFromJsonAsync<List<GuildSummaryDto>>($"/api/v1/guilds?q={tag}", Json))!,
            g => g.Id == guild.Id && g.Members == 2 && g.EmblemColor == "vermelho");

        await using var leaderHub = Connect(leader.Token, "/hubs/guild");
        await using var memberHub = Connect(member.Token, "/hubs/guild");
        var line = Expect<ChatLineDto>(leaderHub, "ChatMessage");
        await leaderHub.StartAsync();
        await memberHub.StartAsync();

        // O OnConnectedAsync pode terminar depois do StartAsync: o Rejoin só volta com o líder já no grupo da guilda.
        await leaderHub.InvokeAsync("Rejoin");
        await memberHub.InvokeAsync("SendChat", "cheguei, clã!");

        Assert.Equal((member.UserId, "cheguei, clã!"), ((await line.Task.WaitAsync(Timeout)).UserId, (await line.Task).Text));
        Assert.Single((await leader.Client.GetFromJsonAsync<List<ChatLineDto>>("/api/v1/guilds/chat", Json))!);
        Assert.Empty((await outsider.Client.GetFromJsonAsync<List<ChatLineDto>>("/api/v1/guilds/chat", Json))!);

        await using var outsiderHub = Connect(outsider.Token, "/hubs/guild");
        await outsiderHub.StartAsync();
        await Assert.ThrowsAsync<HubException>(() => outsiderHub.InvokeAsync("SendChat", "posso entrar?"));
    }

    [MySqlFact]
    public async Task Tournament_FromRegistrationToTheJewels_WithTheDevClock()
    {
        var players = new List<Player>();
        for (var i = 0; i < 4; i++)
        {
            var player = await NewPlayerAsync();
            (await player.Client.PostAsJsonAsync("/api/v1/dev/players/league", new { league = "Rubi", division = 1 }, Json)).EnsureSuccessStatusCode();
            players.Add(player);
        }

        var tournamentId = await ResetCurrentTournamentAsync();
        var outsider = await NewPlayerAsync();
        Assert.Equal(HttpStatusCode.Conflict, (await outsider.Client.PostAsync($"/api/v1/tournaments/{tournamentId}/entry", null)).StatusCode);

        foreach (var player in players)
        {
            (await player.Client.PostAsync($"/api/v1/tournaments/{tournamentId}/entry", null)).EnsureSuccessStatusCode();
        }

        var board = (await players[0].Client.GetFromJsonAsync<TournamentBoardDto>("/api/v1/tournaments", Json))!;
        Assert.Equal((4, true), (board.Upcoming!.Entries, board.Upcoming.IsRegistered));

        // Inscrições fechadas: com 4, as quartas são só byes; as semifinais são 1×4 e 2×3.
        await AdvanceAsync(players[0]);
        var live = await LiveAsync(players[0]);
        Assert.Equal(TournamentStatus.Running, live.Status);
        var semi = live.Matches.Single(m => m.Round == 2 && m.Slot == 0);
        Assert.Equal((players[0].UserId, players[3].UserId), (semi.PlayerA!.UserId, semi.PlayerB!.UserId));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await players[0].Client.PostAsync($"/api/v1/tournaments/matches/{semi.Id}/ready", null)).StatusCode);

        // Abre a janela da semifinal: só a semente 1 clica Pronto.
        await AdvanceAsync(players[0]);
        var ready = await players[0].Client.PostAsync($"/api/v1/tournaments/matches/{semi.Id}/ready", null);
        ready.EnsureSuccessStatusCode();
        Assert.False((await ready.Content.ReadFromJsonAsync<TournamentReadyDto>(Json))!.BothReady);
        Assert.Equal(HttpStatusCode.Forbidden, (await players[1].Client.PostAsync($"/api/v1/tournaments/matches/{semi.Id}/ready", null)).StatusCode);

        // 21h: W.O. para a semente 1, a outra semifinal sai inteira e a final passa por W.O.
        await AdvanceAsync(players[0]);
        live = await LiveAsync(players[0]);
        Assert.Equal(TournamentStatus.Finished, live.Status);
        Assert.Equal(players[0].UserId, live.Matches.Single(m => m.Round == 3).WinnerId);

        Assert.Equal(50, (await MeAsync(players[0])).Jewels);
        foreach (var player in players.Skip(1))
        {
            Assert.Equal(10, (await MeAsync(player)).Jewels);
        }

        await AdvanceAsync(players[0]);
        Assert.Equal(50, (await MeAsync(players[0])).Jewels);
    }

    [MySqlFact]
    public async Task Tournaments_NeedAnAccount()
    {
        var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/v1/tournaments")).StatusCode);
    }

    // O torneio da semana com prazos controlados: inscrição fecha em 1h, quartas em 2h, no modo Fit.
    private async Task<Guid> ResetCurrentTournamentAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DevManiaDbContext>();
        var calendar = scope.ServiceProvider.GetRequiredService<GameCalendar>();
        var friday = TournamentRules.FridayOf(calendar.Today);

        await db.TournamentMatches.ExecuteDeleteAsync();
        await db.TournamentEntries.ExecuteDeleteAsync();
        await db.TournamentPrizes.ExecuteDeleteAsync();
        await db.Tournaments.ExecuteDeleteAsync();

        var now = calendar.UtcNow;
        var tournament = new Tournament(friday, GameMode.Fit, SeasonRules.For(friday).Key, now.AddHours(1), now.AddHours(2), now);
        db.Tournaments.Add(tournament);
        await db.SaveChangesAsync();
        return tournament.Id;
    }

    private static async Task AdvanceAsync(Player player) =>
        (await player.Client.PostAsync("/api/v1/dev/tournaments/advance", null)).EnsureSuccessStatusCode();

    private static async Task<TournamentDto> LiveAsync(Player player) =>
        (await player.Client.GetFromJsonAsync<TournamentBoardDto>("/api/v1/tournaments", Json))!.Live!;

    private static async Task<PlayerMeResponse> MeAsync(Player player) =>
        (await player.Client.GetFromJsonAsync<PlayerMeResponse>("/api/v1/players/me", Json))!;

    private static async Task GrantAsync(Player player, Currency currency, int amount) =>
        (await player.Client.PostAsJsonAsync("/api/v1/dev/wallet/grant", new { currency, amount }, Json)).EnsureSuccessStatusCode();

    private static TaskCompletionSource<T> Expect<T>(HubConnection connection, string eventName)
    {
        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On<T>(eventName, value => tcs.TrySetResult(value));
        return tcs;
    }

    private HubConnection Connect(string token, string path) =>
        new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, path), options =>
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
        var email = $"fase6-{Guid.NewGuid():N}@exemplo.com";
        var userName = $"f{Guid.NewGuid():N}"[..16];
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
