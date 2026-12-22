using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Api.IntegrationTests.Infrastructure;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Social;
using DevMania.Domain.Enums;

namespace DevMania.Api.IntegrationTests;

// Amigos na Arena: perfil de amigo, status na lista e o desafio amistoso entre amigos.
[Collection(ApiCollection.Name)]
public class FriendArenaTests(DevManiaApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed record Player(Guid UserId, string UserName, HttpClient Client);

    [MySqlFact]
    public async Task FriendProfile_OnlyForFriends()
    {
        var a = await NewPlayerAsync();
        var b = await NewPlayerAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await a.Client.GetAsync($"/api/v1/players/{b.UserId}/profile")).StatusCode);

        await BefriendAsync(a, b);
        var profile = (await a.Client.GetFromJsonAsync<FriendProfileDto>($"/api/v1/players/{b.UserId}/profile", Json))!;
        Assert.Equal((b.UserId, "Aventureiro"), (profile.Profile.UserId, profile.Profile.DisplayName));
        Assert.Equal((0, 0), (profile.HeadToHead.MyWins, profile.HeadToHead.TheirWins));
        Assert.Null(profile.WinRate);
    }

    [MySqlFact]
    public async Task FriendList_CarriesPresence()
    {
        var a = await NewPlayerAsync();
        var b = await NewPlayerAsync();
        await BefriendAsync(a, b);

        var friends = (await a.Client.GetFromJsonAsync<FriendsDto>("/api/v1/friends", Json))!;
        var friend = Assert.Single(friends.Friends);
        // Sem nenhuma conexão em tempo real aberta, o amigo aparece offline.
        Assert.Equal(FriendPresence.Offline, friend.Presence);
    }

    [MySqlFact]
    public async Task FriendDuel_RequiresFriendship_AndTheModeForBoth()
    {
        var a = await NewPlayerAsync();
        var b = await NewPlayerAsync();

        var notFriends = await a.Client.PostAsJsonAsync($"/api/v1/friends/{b.UserId}/duels", new { mode = "Fit" }, Json);
        Assert.Equal(HttpStatusCode.Forbidden, notFriends.StatusCode);

        await BefriendAsync(a, b);
        // Contas novas ainda não têm liga (sem colocação): o modo não está liberado para os dois.
        var locked = await a.Client.PostAsJsonAsync($"/api/v1/friends/{b.UserId}/duels", new { mode = "Fit" }, Json);
        Assert.Equal(HttpStatusCode.Conflict, locked.StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await b.Client.PostAsync($"/api/v1/friends/duels/{Guid.NewGuid()}/accept", null)).StatusCode);
    }

    [MySqlFact]
    public async Task NewRoutes_RequireAuthentication()
    {
        var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"/api/v1/players/{Guid.NewGuid()}/profile")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync($"/api/v1/friends/{Guid.NewGuid()}/duels", new { mode = "Fit" })).StatusCode);
    }

    private static async Task BefriendAsync(Player a, Player b)
    {
        (await a.Client.PostAsJsonAsync("/api/v1/friends", new { userName = b.UserName })).EnsureSuccessStatusCode();
        var incoming = (await b.Client.GetFromJsonAsync<FriendsDto>("/api/v1/friends", Json))!.Incoming.Single();
        (await b.Client.PostAsync($"/api/v1/friends/{incoming.FriendshipId}/accept", null)).EnsureSuccessStatusCode();
    }

    private async Task<Player> NewPlayerAsync()
    {
        var client = factory.CreateClient();
        var email = $"arena-{Guid.NewGuid():N}@exemplo.com";
        var userName = $"a{Guid.NewGuid():N}"[..16];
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
        return new Player(auth.Player.UserId, userName, client);
    }
}
