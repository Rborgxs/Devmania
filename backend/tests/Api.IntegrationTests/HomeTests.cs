using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Api.IntegrationTests.Infrastructure;
using DevMania.Application.Dtos;
using DevMania.Domain.Enums;

namespace DevMania.Api.IntegrationTests;

// Home: perfil, calendário da ofensiva e histórico do Tesouro, com as consultas reais no MySQL.
[Collection(ApiCollection.Name)]
public class HomeTests(DevManiaApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [MySqlFact]
    public async Task NewPlayer_Profile_Streak_AndLedger()
    {
        var (userId, client) = await NewPlayerAsync();

        var profile = (await client.GetFromJsonAsync<PlayerProfileDto>("/api/v1/players/me/profile", Json))!;
        Assert.Equal((userId, "Aventureiro", "cavaleiro-1"), (profile.UserId, profile.DisplayName, profile.Skin));
        Assert.Equal((0, 0, 0), (profile.Wins, profile.Losses, profile.QuestsSolved));
        Assert.Null(profile.Pet);
        Assert.Null(profile.GuildTag);

        var streak = (await client.GetFromJsonAsync<StreakCalendarDto>("/api/v1/players/me/streak", Json))!;
        Assert.Equal(0, streak.Current);
        Assert.Empty(streak.ActiveDays);
        Assert.Equal(streak.Today.AddDays(6), streak.NextRewardDate);

        var ledger = (await client.GetFromJsonAsync<LedgerPageDto>("/api/v1/players/me/ledger", Json))!;
        var bonus = Assert.Single(ledger.Items);
        Assert.Equal((LedgerReason.SignupBonus, 50, "Bônus de boas-vindas"), (bonus.Reason, bonus.Amount, bonus.Description));
        Assert.Equal((1, 10, 1), (ledger.Page, ledger.PageSize, ledger.Total));

        var jewels = (await client.GetFromJsonAsync<LedgerPageDto>("/api/v1/players/me/ledger?currency=Jewel", Json))!;
        Assert.Empty(jewels.Items);
    }

    [MySqlFact]
    public async Task InvalidMonthOrPage_Returns400()
    {
        var (_, client) = await NewPlayerAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/v1/players/me/streak?year=2026&month=13")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/v1/players/me/ledger?pageSize=500")).StatusCode);
    }

    [MySqlFact]
    public async Task WithoutToken_Returns401()
    {
        var client = factory.CreateClient();
        foreach (var url in new[] { "/api/v1/players/me/profile", "/api/v1/players/me/streak", "/api/v1/players/me/ledger" })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(url)).StatusCode);
        }
    }

    private async Task<(Guid UserId, HttpClient Client)> NewPlayerAsync()
    {
        var client = factory.CreateClient();
        var email = $"home-{Guid.NewGuid():N}@exemplo.com";
        await client.PostAsJsonAsync("/api/v1/auth/email-code", new { email });
        var register = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email,
            code = DevManiaApiFactory.FixedEmailCode,
            password = "excalibur1",
            userName = $"h{Guid.NewGuid():N}"[..16],
            displayName = "Aventureiro"
        });
        register.EnsureSuccessStatusCode();

        var auth = (await register.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        client.DefaultRequestHeaders.Authorization = new("Bearer", auth.AccessToken);
        return (auth.Player.UserId, client);
    }
}
