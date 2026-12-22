using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Api.IntegrationTests.Infrastructure;
using DevMania.Application.Dtos;

namespace DevMania.Api.IntegrationTests;

// Configurações: avisos do inbox, trocar senha, sair de todos os dispositivos e excluir conta.
[Collection(ApiCollection.Name)]
public class SettingsTests(DevManiaApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed record Player(Guid UserId, string UserName, string Token, HttpClient Client);

    [MySqlFact]
    public async Task Settings_StartAllOn_AndUpdatePartially()
    {
        var p = await NewPlayerAsync();
        Assert.Equal(new PlayerSettingsDto(true, true, true, true), await p.Client.GetFromJsonAsync<PlayerSettingsDto>("/api/v1/players/me/settings", Json));

        var updated = await p.Client.PutAsJsonAsync("/api/v1/players/me/settings", new { petCare = false }, Json);
        Assert.Equal(new PlayerSettingsDto(true, true, true, false), await updated.Content.ReadFromJsonAsync<PlayerSettingsDto>(Json));
    }

    [MySqlFact]
    public async Task LogoutAll_InvalidatesTheToken()
    {
        var p = await NewPlayerAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await p.Client.PostAsync("/api/v1/auth/logout-all", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await p.Client.GetAsync("/api/v1/players/me")).StatusCode);
    }

    [MySqlFact]
    public async Task ChangePassword_KeepsThisSession_WithTheNewToken_AndDropsTheOldOne()
    {
        var p = await NewPlayerAsync();

        var wrong = await p.Client.PostAsJsonAsync("/api/v1/auth/password", new { currentPassword = "errada123", newPassword = "camelot99" });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);

        var ok = await p.Client.PostAsJsonAsync("/api/v1/auth/password", new { currentPassword = "excalibur1", newPassword = "camelot99" });
        ok.EnsureSuccessStatusCode();
        var auth = (await ok.Content.ReadFromJsonAsync<AuthResponse>(Json))!;

        Assert.Equal(HttpStatusCode.Unauthorized, (await p.Client.GetAsync("/api/v1/players/me")).StatusCode);
        var fresh = factory.CreateClient();
        fresh.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await fresh.GetAsync("/api/v1/players/me")).StatusCode);

        var login = await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/login", new { login = p.UserName, password = "camelot99" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [MySqlFact]
    public async Task DeleteAccount_NeedsTheUserName_ThenEndsEverything()
    {
        var p = await NewPlayerAsync();

        var mismatch = await p.Client.SendAsync(new HttpRequestMessage(HttpMethod.Delete, "/api/v1/players/me") { Content = JsonContent.Create(new { userName = "outro" }) });
        Assert.Equal(HttpStatusCode.BadRequest, mismatch.StatusCode);

        var delete = await p.Client.SendAsync(new HttpRequestMessage(HttpMethod.Delete, "/api/v1/players/me") { Content = JsonContent.Create(new { userName = p.UserName }) });
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await p.Client.GetAsync("/api/v1/players/me")).StatusCode);
        var login = await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/login", new { login = p.UserName, password = "excalibur1" });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    private async Task<Player> NewPlayerAsync()
    {
        var client = factory.CreateClient();
        var email = $"cfg-{Guid.NewGuid():N}@exemplo.com";
        var userName = $"c{Guid.NewGuid():N}"[..16];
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
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return new Player(auth.Player.UserId, userName, auth.AccessToken, client);
    }
}
