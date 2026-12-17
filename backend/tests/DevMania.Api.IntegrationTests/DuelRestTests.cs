using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Api.IntegrationTests.Infrastructure;
using DevMania.Application.Dtos;
using DevMania.Domain.Enums;

namespace DevMania.Api.IntegrationTests;

/// <summary>REST da fase 3: colocação, partidas e cadastro de problemas de duelo.</summary>
[Collection(ApiCollection.Name)]
public class DuelRestTests(DevManiaApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private async Task<HttpClient> NewPlayerClientAsync(string? email = null)
    {
        var client = factory.CreateClient();
        HttpResponseMessage? register = null;
        if (email is not null)
        {
            // O admin é o mesmo e-mail em todos os testes: se a conta já existe, só entra.
            register = await client.PostAsJsonAsync("/api/v1/auth/login", new { login = email, password = "excalibur1" });
        }

        email ??= $"duelo-{Guid.NewGuid():N}@exemplo.com";
        if (register is not { IsSuccessStatusCode: true })
        {
            await client.PostAsJsonAsync("/api/v1/auth/email-code", new { email });
            register = await client.PostAsJsonAsync("/api/v1/auth/register", new
            {
                email,
                code = DevManiaApiFactory.FixedEmailCode,
                password = "excalibur1",
                userName = $"d{Guid.NewGuid():N}"[..16],
                displayName = "Duelista"
            });
        }

        register.EnsureSuccessStatusCode();
        var auth = (await register.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return client;
    }

    private static object NewProblem(string title) => new
    {
        title,
        description = "Retorne o triplo de n.",
        functionName = "triplo",
        starterCode = "function triplo(n) {\n  return null;\n}\n",
        examples = new[] { new { input = "triplo(2)", output = "6" } },
        league = "Pedra",
        difficulty = "Easy",
        tests = new[]
        {
            new { inputJson = "[2]", expectedJson = "6", hidden = false },
            new { inputJson = "[0]", expectedJson = "0", hidden = true }
        }
    };

    [MySqlFact]
    public async Task Placement_StatusAndStart()
    {
        var client = await NewPlayerClientAsync();

        var status = await client.GetFromJsonAsync<PlacementStatusDto>("/api/v1/placement", Json);
        Assert.False(status!.Done);
        Assert.Null(status.ActiveMatchId);

        var start = await client.PostAsync("/api/v1/placement/start", null);
        Assert.Equal(HttpStatusCode.OK, start.StatusCode);
        var found = (await start.Content.ReadFromJsonAsync<MatchFoundDto>(Json))!;
        Assert.Equal(MatchKind.Placement, found.Kind);

        // Pedir de novo devolve a mesma partida.
        var again = await (await client.PostAsync("/api/v1/placement/start", null)).Content.ReadFromJsonAsync<MatchFoundDto>(Json);
        Assert.Equal(found.MatchId, again!.MatchId);

        status = await client.GetFromJsonAsync<PlacementStatusDto>("/api/v1/placement", Json);
        Assert.Equal(found.MatchId, status!.ActiveMatchId);
    }

    [MySqlFact]
    public async Task Matches_HistoryStartsEmpty_AndUnknownMatchIsNotFound()
    {
        var client = await NewPlayerClientAsync();

        var history = await client.GetFromJsonAsync<List<MatchSummaryDto>>("/api/v1/matches/history", Json);
        Assert.Empty(history!);

        var missing = await client.GetAsync($"/api/v1/matches/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [MySqlFact]
    public async Task DuelProblems_OnlyForAdmins()
    {
        var player = await NewPlayerClientAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await player.GetAsync("/api/v1/duel-problems")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await player.PostAsJsonAsync("/api/v1/duel-problems", NewProblem("Proibido"))).StatusCode);

        var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/v1/duel-problems")).StatusCode);
    }

    [MySqlFact]
    public async Task DuelProblems_CreateAsDraft_ThenApprove()
    {
        var admin = await NewPlayerClientAsync(DevManiaApiFactory.AdminEmail);

        var seeded = await admin.GetFromJsonAsync<List<DuelProblemAdminDto>>("/api/v1/duel-problems?league=Madeira&difficulty=Easy", Json);
        Assert.Equal(6 + 1, seeded!.Count); // 6 do ranqueado + o 1º desafio da colocação

        var create = await admin.PostAsJsonAsync("/api/v1/duel-problems", NewProblem($"Triplo {Guid.NewGuid():N}"[..20]), Json);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = (await create.Content.ReadFromJsonAsync<DuelProblemAdminDto>(Json))!;
        Assert.True(created.Id >= 10000);
        Assert.Equal(ReviewStatus.Draft, created.ReviewStatus);
        Assert.Equal((2, 1), (created.TestCount, created.HiddenTestCount));

        var approve = await admin.PostAsync($"/api/v1/duel-problems/{created.Id}/approve", null);
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);
        Assert.Equal(ReviewStatus.Approved, (await approve.Content.ReadFromJsonAsync<DuelProblemAdminDto>(Json))!.ReviewStatus);
    }

    [MySqlFact]
    public async Task DuelProblems_InvalidTestJson_IsRejected()
    {
        var admin = await NewPlayerClientAsync(DevManiaApiFactory.AdminEmail);
        var problem = new
        {
            title = "Quebrado",
            description = "x",
            functionName = "f",
            starterCode = "function f() {}",
            league = "Pedra",
            difficulty = "Easy",
            tests = new[] { new { inputJson = "não é json", expectedJson = "1", hidden = false } }
        };

        var response = await admin.PostAsJsonAsync("/api/v1/duel-problems", problem);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
