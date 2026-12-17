using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Api.IntegrationTests.Infrastructure;
using DevMania.Application.Dtos;
using DevMania.Domain.Enums;

namespace DevMania.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class PracticeTests(DevManiaApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private const string PassingCode = "function formatName(a, b) { return a + ' ' + b; }";

    /// <summary>Cliente autenticado como um jogador novo (50 de ouro).</summary>
    private async Task<HttpClient> NewPlayerClientAsync()
    {
        var client = factory.CreateClient();
        var email = $"pratica-{Guid.NewGuid():N}@exemplo.com";
        await client.PostAsJsonAsync("/api/v1/auth/email-code", new { email });
        var register = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email,
            code = DevManiaApiFactory.FixedEmailCode,
            password = "excalibur1",
            userName = $"p{Guid.NewGuid():N}"[..16],
            displayName = "Aprendiz"
        });
        register.EnsureSuccessStatusCode();
        var auth = (await register.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return client;
    }

    private static async Task<QuestSummaryDto> EasyQuestAsync(HttpClient client)
    {
        var today = await client.GetFromJsonAsync<TodayResponse>("/api/v1/quests/today", Json);
        return today!.Daily.Single(q => q.Difficulty == Difficulty.Easy);
    }

    private static Task<HttpResponseMessage> PostCode(HttpClient client, string path, string code, string language = "JavaScript") =>
        client.PostAsJsonAsync(path, new { code, language });

    [MySqlFact]
    public async Task Today_HasThreeDailiesAndTheWeekly()
    {
        var client = await NewPlayerClientAsync();
        var today = await client.GetFromJsonAsync<TodayResponse>("/api/v1/quests/today", Json);

        Assert.NotNull(today);
        Assert.Equal([Difficulty.Easy, Difficulty.Medium, Difficulty.Hard], today.Daily.Select(q => q.Difficulty!.Value));
        Assert.Equal([10, 20, 40], today.Daily.Select(q => q.GoldReward));
        Assert.NotNull(today.Weekly);
        Assert.Equal((int)today.Date.DayOfWeek + 1, today.Weekly!.DayLevel);
        Assert.Equal(7, today.Week.Count);
        Assert.Equal(DayOfWeek.Sunday, today.Week[0].DayOfWeek);
    }

    [MySqlFact]
    public async Task Detail_ShowsOnlyPublicTestsAndThreeLanguages()
    {
        var client = await NewPlayerClientAsync();
        var quest = await EasyQuestAsync(client);

        var detail = await client.GetFromJsonAsync<QuestDetailResponse>($"/api/v1/quests/{quest.Id}", Json);

        Assert.NotNull(detail);
        Assert.Equal(3, detail.PublicTests.Count);
        Assert.Equal(3, detail.HiddenTestCount);
        Assert.Equal([ProgrammingLanguage.JavaScript, ProgrammingLanguage.Python, ProgrammingLanguage.CSharp], detail.Starters.Select(s => s.Language));
        Assert.All(detail.Hints, h => Assert.Equal((3, false, (string?)null), (h.Price, h.Unlocked, h.Text)));
        Assert.True(detail.Playable);
    }

    [MySqlFact]
    public async Task StartRunSubmit_PaysGoldOnce()
    {
        var client = await NewPlayerClientAsync();
        var quest = await EasyQuestAsync(client);

        var start = await client.PostAsync($"/api/v1/quests/{quest.Id}/start", null);
        Assert.Equal(HttpStatusCode.OK, start.StatusCode);

        var run = await PostCode(client, $"/api/v1/quests/{quest.Id}/run", PassingCode);
        Assert.Equal(HttpStatusCode.OK, run.StatusCode);
        var runBody = (await run.Content.ReadFromJsonAsync<RunResponse>(Json))!;
        Assert.Equal(3, runBody.TotalTests);
        Assert.All(runBody.Tests, t => Assert.Equal(["log de teste"], t.Logs));

        var submit = await PostCode(client, $"/api/v1/quests/{quest.Id}/submit", PassingCode);
        var result = (await submit.Content.ReadFromJsonAsync<SubmitResponse>(Json))!;
        Assert.True(result.Passed);
        Assert.Equal(6, result.TotalTests);
        Assert.Equal(10, result.Reward!.Gold);
        Assert.Equal(60, result.Reward.GoldBalance);

        var again = (await (await PostCode(client, $"/api/v1/quests/{quest.Id}/submit", PassingCode))
            .Content.ReadFromJsonAsync<SubmitResponse>(Json))!;
        Assert.True(again.AlreadyCompleted);
        Assert.Null(again.Reward);

        var me = await client.GetFromJsonAsync<PlayerMeResponse>("/api/v1/players/me", Json);
        Assert.Equal(60, me!.Gold);

        var today = await client.GetFromJsonAsync<TodayResponse>("/api/v1/quests/today", Json);
        Assert.True(today!.Daily.Single(q => q.Id == quest.Id).Completed);
    }

    [MySqlFact]
    public async Task Submit_Failing_HidesHiddenTestDetails()
    {
        var client = await NewPlayerClientAsync();
        var quest = await EasyQuestAsync(client);

        var response = await PostCode(client, $"/api/v1/quests/{quest.Id}/submit", PassingCode + " " + FakeSandboxClient.FailMarker);
        var result = (await response.Content.ReadFromJsonAsync<SubmitResponse>(Json))!;

        Assert.False(result.Passed);
        Assert.Null(result.Reward);
        foreach (var hidden in result.Tests.Where(t => t.Hidden))
        {
            Assert.Null(hidden.InputJson);
            Assert.Null(hidden.ExpectedJson);
            Assert.Null(hidden.ActualJson);
            Assert.StartsWith($"Falhou no teste {hidden.Order}", hidden.Message);
        }

        // O corpo cru também não pode vazar a entrada dos testes ocultos.
        var raw = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("gUINEVERE", raw);
    }

    [MySqlFact]
    public async Task Run_SyntaxError_IsReported()
    {
        var client = await NewPlayerClientAsync();
        var quest = await EasyQuestAsync(client);

        var result = (await (await PostCode(client, $"/api/v1/quests/{quest.Id}/run", FakeSandboxClient.SyntaxMarker))
            .Content.ReadFromJsonAsync<RunResponse>(Json))!;

        Assert.True(result.CompileError);
        Assert.Contains("Erro de sintaxe", result.Message);
    }

    [MySqlFact]
    public async Task Hint_CostsThreeGold_InOrder()
    {
        var client = await NewPlayerClientAsync();
        var quest = await EasyQuestAsync(client);

        var outOfOrder = await client.PostAsync($"/api/v1/quests/{quest.Id}/hints/2", null);
        Assert.Equal(HttpStatusCode.BadRequest, outOfOrder.StatusCode);

        var hint = (await (await client.PostAsync($"/api/v1/quests/{quest.Id}/hints/1", null))
            .Content.ReadFromJsonAsync<UnlockHintResponse>(Json))!;
        Assert.Equal((1, 3, 47), (hint.Order, hint.Price, hint.GoldBalance));
        Assert.False(string.IsNullOrWhiteSpace(hint.Text));
    }

    [MySqlFact]
    public async Task Run_EmptyCode_Is400()
    {
        var client = await NewPlayerClientAsync();
        var quest = await EasyQuestAsync(client);

        var response = await client.PostAsJsonAsync($"/api/v1/quests/{quest.Id}/run", new { code = "", language = "JavaScript" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [MySqlFact]
    public async Task UnknownQuest_Is404()
    {
        var client = await NewPlayerClientAsync();
        var response = await client.GetAsync("/api/v1/quests/999999");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [MySqlFact]
    public async Task Terminal_AcceptsOnlyKnownCommands()
    {
        var client = await NewPlayerClientAsync();

        var help = await (await client.PostAsJsonAsync("/api/v1/terminal/commands", new { command = "ajuda" }))
            .Content.ReadFromJsonAsync<TerminalCommandResponse>(Json);
        Assert.True(help!.Accepted);
        Assert.Contains("git status", help.Output);

        var unknown = await (await client.PostAsJsonAsync("/api/v1/terminal/commands", new { command = "rm -rf /" }))
            .Content.ReadFromJsonAsync<TerminalCommandResponse>(Json);
        Assert.False(unknown!.Accepted);
    }

    [MySqlFact]
    public async Task Practice_RequiresLogin()
    {
        var response = await factory.CreateClient().GetAsync("/api/v1/quests/today");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
