using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Api.IntegrationTests.Infrastructure;
using DevMania.Application.Dtos;

namespace DevMania.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class AuthAndPlayersTests(DevManiaApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient client = factory.CreateClient();

    private static string UniqueEmail() => $"jogador-{Guid.NewGuid():N}@exemplo.com";
    private static string UniqueUserName() => $"u{Guid.NewGuid():N}"[..16];

    private async Task<AuthResponse> RegisterNewPlayerAsync(string? email = null, string? userName = null, string password = "excalibur1")
    {
        email ??= UniqueEmail();
        userName ??= UniqueUserName();

        var codeResponse = await client.PostAsJsonAsync("/api/v1/auth/email-code", new { email });
        Assert.Equal(HttpStatusCode.NoContent, codeResponse.StatusCode);

        var register = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email,
            code = DevManiaApiFactory.FixedEmailCode,
            password,
            userName,
            displayName = "Aventureiro",
            masterId = 7
        });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        return (await register.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
    }

    private static async Task<string?> ProblemCodeAsync(HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.TryGetProperty("code", out var code) ? code.GetString() : null;
    }

    [MySqlFact]
    public async Task Health_ReportsApiMySqlAndSandbox()
    {
        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Healthy", doc.RootElement.GetProperty("status").GetString());
        var checks = doc.RootElement.GetProperty("checks");
        Assert.Equal("Healthy", checks.GetProperty("api").GetProperty("status").GetString());
        Assert.Equal("Healthy", checks.GetProperty("mysql").GetProperty("status").GetString());
        Assert.Equal("Healthy", checks.GetProperty("sandbox").GetProperty("status").GetString());
    }

    [MySqlFact]
    public async Task Masters_ComeFromTheSeed()
    {
        var masters = await client.GetFromJsonAsync<List<MasterDto>>("/api/v1/masters", Json);
        Assert.NotNull(masters);
        Assert.Equal(7, masters.Count);
        Assert.Contains(masters, m => m.Name == "Ronald" && m.Title == "Cavaleiro Real");
    }

    [MySqlFact]
    public async Task FullSignupFlow_ThenProfile()
    {
        var email = UniqueEmail();
        var codeResponse = await client.PostAsJsonAsync("/api/v1/auth/email-code", new { email });
        Assert.Equal(HttpStatusCode.NoContent, codeResponse.StatusCode);
        Assert.Contains(DevManiaApiFactory.FixedEmailCode, factory.Emails.LastTo(email)!.TextBody);

        var verify = await client.PostAsJsonAsync("/api/v1/auth/email-code/verify", new { email, code = DevManiaApiFactory.FixedEmailCode });
        Assert.Equal(HttpStatusCode.NoContent, verify.StatusCode);

        var userName = UniqueUserName();
        var register = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email,
            code = DevManiaApiFactory.FixedEmailCode,
            password = "excalibur1",
            userName,
            displayName = "Arthur Pendragon",
            masterId = 7
        });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        var auth = (await register.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        Assert.False(string.IsNullOrWhiteSpace(auth.AccessToken));
        Assert.Equal(50, auth.Player.Gold);
        Assert.Null(auth.Player.League.League);

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/players/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        var me = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var profile = (await me.Content.ReadFromJsonAsync<PlayerMeResponse>(Json))!;
        Assert.Equal(userName, profile.UserName);
        Assert.Equal("Ronald", profile.Master?.Name);
    }

    [MySqlFact]
    public async Task Login_ByUserName_AndWrongPassword()
    {
        var userName = UniqueUserName();
        await RegisterNewPlayerAsync(userName: userName);

        var ok = await client.PostAsJsonAsync("/api/v1/auth/login", new { login = userName, password = "excalibur1" });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);

        var wrong = await client.PostAsJsonAsync("/api/v1/auth/login", new { login = userName, password = "errada123" });
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal("invalid_credentials", await ProblemCodeAsync(wrong));
    }

    [MySqlFact]
    public async Task UpdateMe_PersistsChanges()
    {
        var auth = await RegisterNewPlayerAsync();

        var request = new HttpRequestMessage(HttpMethod.Put, "/api/v1/players/me")
        {
            Content = JsonContent.Create(new { bio = "Dev de dia, mago à noite", preferredLanguage = "Python", masterId = 1 })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = (await response.Content.ReadFromJsonAsync<PlayerMeResponse>(Json))!;
        Assert.Equal("Dev de dia, mago à noite", updated.Bio);
        Assert.Equal(DevMania.Domain.Enums.ProgrammingLanguage.Python, updated.PreferredLanguage);
        Assert.Equal(1, updated.Master?.Id);
    }

    [MySqlFact]
    public async Task Me_WithoutToken_Is401()
    {
        var response = await client.GetAsync("/api/v1/players/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [MySqlFact]
    public async Task EmailCode_ForRegisteredEmail_Is409()
    {
        var email = UniqueEmail();
        await RegisterNewPlayerAsync(email: email);

        var response = await client.PostAsJsonAsync("/api/v1/auth/email-code", new { email });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("email_in_use", await ProblemCodeAsync(response));
    }

    [MySqlFact]
    public async Task Register_InvalidBody_Is400WithPortugueseMessages()
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email = "nao-e-email",
            code = "12",
            password = "curta",
            userName = "a",
            displayName = ""
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("validation_error", await ProblemCodeAsync(response));
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("E-mail inválido.", body);
        Assert.Contains("O código tem 6 dígitos.", body);
    }

    [MySqlFact]
    public async Task Register_WrongCode_Is400()
    {
        var email = UniqueEmail();
        await client.PostAsJsonAsync("/api/v1/auth/email-code", new { email });

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email,
            code = "999999",
            password = "excalibur1",
            userName = UniqueUserName(),
            displayName = "Mordred"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("wrong_code", await ProblemCodeAsync(response));
    }

    [MySqlFact]
    public async Task Swagger_DocumentIsServed()
    {
        var response = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = await response.Content.ReadAsStringAsync();
        Assert.Contains("/api/v1/auth/login", document);
        Assert.Contains("Últimas mensagens do jogador", document);
    }
}
