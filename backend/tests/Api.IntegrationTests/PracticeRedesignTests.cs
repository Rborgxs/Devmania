using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Api.IntegrationTests.Infrastructure;
using DevMania.Application.Dtos;
using DevMania.Domain.Enums;

namespace DevMania.Api.IntegrationTests;

// Nova tela da Prática: cronômetro congelável, curtidas, desafio em projeto, pop-up e soluções.
[Collection(ApiCollection.Name)]
public class PracticeRedesignTests(DevManiaApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private const string PassingCode = "function formatName(a, b) { return a + ' ' + b; }";

    private async Task<HttpClient> NewPlayerClientAsync()
    {
        var client = factory.CreateClient();
        var email = $"solucoes-{Guid.NewGuid():N}@exemplo.com";
        await client.PostAsJsonAsync("/api/v1/auth/email-code", new { email });
        var register = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email,
            code = DevManiaApiFactory.FixedEmailCode,
            password = "excalibur1",
            userName = $"s{Guid.NewGuid():N}"[..16],
            displayName = "Escudeiro"
        });
        register.EnsureSuccessStatusCode();
        var auth = (await register.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return client;
    }

    private static async Task<TodayResponse> TodayAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<TodayResponse>("/api/v1/quests/today", Json))!;

    [MySqlFact]
    public async Task Solutions_AreLockedUntilSolved_ThenListedWithLikesAndComments()
    {
        var client = await NewPlayerClientAsync();
        var quest = (await TodayAsync(client)).Daily.Single(q => q.Difficulty == Difficulty.Easy);

        var locked = await client.GetAsync($"/api/v1/quests/{quest.Id}/solutions");
        Assert.Equal(HttpStatusCode.Forbidden, locked.StatusCode);

        await client.PostAsync($"/api/v1/quests/{quest.Id}/start", null);
        var submit = (await (await client.PostAsJsonAsync($"/api/v1/quests/{quest.Id}/submit", new { code = PassingCode, language = "JavaScript" }))
            .Content.ReadFromJsonAsync<SubmitResponse>(Json))!;
        Assert.True(submit.Passed);
        Assert.True(submit.FirstCompletion);
        Assert.NotNull(submit.FinalDurationSeconds);

        var again = (await (await client.PostAsJsonAsync($"/api/v1/quests/{quest.Id}/submit", new { code = PassingCode, language = "JavaScript" }))
            .Content.ReadFromJsonAsync<SubmitResponse>(Json))!;
        Assert.False(again.FirstCompletion);
        Assert.Null(again.Reward);
        Assert.Equal(submit.FinalDurationSeconds, again.FinalDurationSeconds);

        var page = (await client.GetFromJsonAsync<SolutionsPageDto>($"/api/v1/quests/{quest.Id}/solutions?filter=Mine&language=JavaScript", Json))!;
        var mine = Assert.Single(page.Items);
        Assert.True(mine.Mine);
        Assert.Equal(PassingCode, mine.Code);
        Assert.NotNull(page.Mentor);
        Assert.DoesNotContain(page.NextQuests, q => q.QuestId == quest.Id);

        var liked = (await (await client.PostAsync($"/api/v1/solutions/{mine.Id}/like", null)).Content.ReadFromJsonAsync<SolutionLikeResponse>(Json))!;
        Assert.Equal((1, true), (liked.Likes, liked.Liked));
        var unliked = (await (await client.PostAsync($"/api/v1/solutions/{mine.Id}/like", null)).Content.ReadFromJsonAsync<SolutionLikeResponse>(Json))!;
        Assert.Equal((0, false), (unliked.Likes, unliked.Liked));

        var comment = await client.PostAsJsonAsync($"/api/v1/solutions/{mine.Id}/comments", new { text = "Primeira solução!" });
        comment.EnsureSuccessStatusCode();
        var tooFast = await client.PostAsJsonAsync($"/api/v1/solutions/{mine.Id}/comments", new { text = "De novo" });
        Assert.Equal(HttpStatusCode.TooManyRequests, tooFast.StatusCode);
        var tooLong = await client.PostAsJsonAsync($"/api/v1/solutions/{mine.Id}/comments", new { text = new string('a', 501) });
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);

        var comments = await client.GetFromJsonAsync<List<SolutionCommentDto>>($"/api/v1/solutions/{mine.Id}/comments", Json);
        Assert.Equal(["Primeira solução!"], comments!.Select(c => c.Text));
    }

    [MySqlFact]
    public async Task QuestClock_PausesAndResumes_AndTheQuestCanBeLiked()
    {
        var client = await NewPlayerClientAsync();
        var quest = (await TodayAsync(client)).Daily.Single(q => q.Difficulty == Difficulty.Medium);

        var start = (await (await client.PostAsync($"/api/v1/quests/{quest.Id}/start", null)).Content.ReadFromJsonAsync<StartQuestResponse>(Json))!;
        Assert.True(start.Running);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync($"/api/v1/quests/{quest.Id}/pause", null)).StatusCode);
        var paused = (await client.GetFromJsonAsync<QuestDetailResponse>($"/api/v1/quests/{quest.Id}", Json))!;
        Assert.False(paused.Running);

        var like = (await (await client.PostAsync($"/api/v1/quests/{quest.Id}/like", null)).Content.ReadFromJsonAsync<QuestLikeResponse>(Json))!;
        Assert.True(like.Liked);
        Assert.True((await client.GetFromJsonAsync<QuestDetailResponse>($"/api/v1/quests/{quest.Id}", Json))!.LikedByMe);
    }

    [MySqlFact]
    public async Task WeeklyChallenge_IsAJavaScriptProject()
    {
        var client = await NewPlayerClientAsync();
        var weekly = (await TodayAsync(client)).Weekly!;
        var detail = (await client.GetFromJsonAsync<QuestDetailResponse>($"/api/v1/quests/{weekly.Id}", Json))!;

        Assert.True(detail.Files.Count >= 2);
        Assert.Single(detail.Files, f => f.Editable);
        Assert.Equal([ProgrammingLanguage.JavaScript], detail.Starters.Select(s => s.Language));

        var editable = detail.Files.Single(f => f.Editable);
        var run = await client.PostAsJsonAsync($"/api/v1/quests/{weekly.Id}/run",
            new { language = "JavaScript", files = new Dictionary<string, string> { [editable.Path] = editable.Content } });
        run.EnsureSuccessStatusCode();
    }

    [MySqlFact]
    public async Task Terminal_RefusesUnknownCommands_AndListsTheQuestFiles()
    {
        var client = await NewPlayerClientAsync();
        var weekly = (await TodayAsync(client)).Weekly!;

        var refused = (await (await client.PostAsJsonAsync("/api/v1/terminal/commands", new { command = "rm -rf /" }))
            .Content.ReadFromJsonAsync<TerminalCommandResponse>(Json))!;
        Assert.Equal((false, "comando não permitido nesta prática"), (refused.Accepted, refused.Output));

        var ls = (await (await client.PostAsJsonAsync("/api/v1/terminal/commands", new { command = "ls", questId = weekly.Id }))
            .Content.ReadFromJsonAsync<TerminalCommandResponse>(Json))!;
        Assert.Contains("src/", ls.Output);
    }
}
