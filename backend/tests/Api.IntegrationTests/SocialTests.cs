using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Api.IntegrationTests.Infrastructure;
using DevMania.Application.Dtos;
using DevMania.Domain.Enums;

namespace DevMania.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class SocialTests(DevManiaApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed record Player(Guid UserId, string UserName, HttpClient Client);

    [MySqlFact]
    public async Task NewPlayer_HasTheWelcome_AndAStreakOfZero()
    {
        var player = await NewPlayerAsync();

        var inbox = (await player.Client.GetFromJsonAsync<InboxDto>("/api/v1/inbox", Json))!;
        var welcome = Assert.Single(inbox.Messages);
        Assert.Equal((InboxKind.Welcome, 1), (welcome.Kind, inbox.Unread));

        var me = (await player.Client.GetFromJsonAsync<PlayerMeResponse>("/api/v1/players/me", Json))!;
        Assert.Equal((0, 0, 1), (me.Streak!.Current, me.Streak.Best, me.UnreadInbox));

        var read = await player.Client.PostAsync($"/api/v1/inbox/{welcome.Id}/read", null);
        Assert.Equal(0, (await read.Content.ReadFromJsonAsync<InboxDto>(Json))!.Unread);
        Assert.Equal(HttpStatusCode.NotFound, (await player.Client.PostAsync($"/api/v1/inbox/{Guid.NewGuid()}/read", null)).StatusCode);
        (await player.Client.PostAsync("/api/v1/inbox/read-all", null)).EnsureSuccessStatusCode();
    }

    [MySqlFact]
    public async Task Invite_Accept_AndUnfriend_BetweenTwoAccounts()
    {
        var a = await NewPlayerAsync();
        var b = await NewPlayerAsync();

        var sent = await a.Client.PostAsJsonAsync("/api/v1/friends", new { userName = b.UserName });
        sent.EnsureSuccessStatusCode();
        var invite = Assert.Single((await sent.Content.ReadFromJsonAsync<FriendsDto>(Json))!.Outgoing);

        var again = await b.Client.PostAsJsonAsync("/api/v1/friends", new { userName = a.UserName });
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await a.Client.PostAsJsonAsync("/api/v1/friends", new { userName = a.UserName })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await a.Client.PostAsJsonAsync("/api/v1/friends", new { userName = "ninguem-aqui" })).StatusCode);

        var inbox = (await b.Client.GetFromJsonAsync<InboxDto>("/api/v1/inbox", Json))!;
        Assert.Contains(inbox.Messages, m => m.Kind == InboxKind.FriendInvite && m.RefId == invite.FriendshipId);

        var accepted = await b.Client.PostAsync($"/api/v1/friends/{invite.FriendshipId}/accept", null);
        accepted.EnsureSuccessStatusCode();
        Assert.Equal(a.UserId, Assert.Single((await accepted.Content.ReadFromJsonAsync<FriendsDto>(Json))!.Friends).UserId);

        var removed = await a.Client.DeleteAsync($"/api/v1/friends/{invite.FriendshipId}");
        Assert.Empty((await removed.Content.ReadFromJsonAsync<FriendsDto>(Json))!.Friends);
        Assert.Empty((await b.Client.GetFromJsonAsync<FriendsDto>("/api/v1/friends", Json))!.Friends);
    }

    private async Task<Player> NewPlayerAsync()
    {
        var client = factory.CreateClient();
        var email = $"social-{Guid.NewGuid():N}@exemplo.com";
        var userName = $"s{Guid.NewGuid():N}"[..16];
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
