using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Api.IntegrationTests.Infrastructure;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Players;

namespace DevMania.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class DevSeedRouteTests(DevManiaApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [MySqlFact]
    public async Task Seed_CreatesFriendsThatCanLogIn()
    {
        var prefix = $"s{Guid.NewGuid():N}"[..9];
        var response = await factory.CreateClient().PostAsJsonAsync("/api/v1/dev/players/seed",
            new { count = 3, prefix, league = "Safira", division = 3, gold = 200 }, Json);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = (await response.Content.ReadFromJsonAsync<DevSeedResultDto>(Json))!;
        Assert.Equal(3, result.Accounts.Count);
        Assert.Equal(3, result.Friendships);

        var first = result.Accounts[0];
        var login = await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/login", new { login = first.UserName, password = first.Password });
        login.EnsureSuccessStatusCode();
        var auth = (await login.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        Assert.Equal(("Safira", 3), (auth.Player.League.League?.ToString(), auth.Player.League.Division));

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        var friends = (await client.GetFromJsonAsync<FriendsDto>("/api/v1/friends", Json))!;
        Assert.Equal(2, friends.Friends.Count);
    }

    [MySqlFact]
    public async Task Seed_WithRatingAndRankedWeek_LandsInTheLeagueGroup()
    {
        var prefix = $"r{Guid.NewGuid():N}"[..9];
        var response = await factory.CreateClient().PostAsJsonAsync("/api/v1/dev/players/seed",
            new { count = 3, prefix, league = "Rubi", division = 2, ratingMin = 700, ratingMax = 900, rankedWeek = 5, friends = false }, Json);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = (await response.Content.ReadFromJsonAsync<DevSeedResultDto>(Json))!;
        Assert.Equal([700, 800, 900], result.Accounts.Select(a => a.Rating));
        Assert.All(result.Accounts, a => Assert.Equal(5, a.WeekMatches));

        var last = result.Accounts[^1];
        var login = await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/login", new { login = last.UserName, password = last.Password });
        var auth = (await login.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        Assert.Equal(900, auth.Player.Ratings.Fit); // Rubi: rating visível

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        var group = (await client.GetFromJsonAsync<MyLeagueDto>("/api/v1/leagues/me/group", Json))!;
        Assert.Equal(5, group.MatchesPlayed);
        Assert.Equal(last.InGroup, group.InGroup);
    }
}
