using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Api.IntegrationTests.Infrastructure;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Leagues;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Infrastructure.Data;
using DevMania.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DevMania.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class LeagueAndShopTests(DevManiaApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // ---------- Virada de semana ----------

    [MySqlFact]
    public async Task WeekClose_FullAndIncompleteGroups()
    {
        var client = await NewPlayerClientAsync();

        // Pedra 2 com 30 (sobem 8, descem 3); Safira 3 com 9 (sobem 2, descem 2); um jogador com 3 partidas.
        var (weekId, pedra) = await SeedGroupAsync(League.Pedra, 2, Descending(30));
        var (_, safira) = await SeedGroupAsync(League.Safira, 3, Descending(9));
        var casual = await SeedUngroupedAsync(League.Pedra, 2, matches: 3);

        var report = await ForceCloseAsync(client);
        Assert.Contains(report.ClosedWeeks, w => w.WeekId == weekId);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DevManiaDbContext>();
        var divisions = await db.PlayerLeagues.AsNoTracking()
            .Where(l => pedra.Contains(l.UserId) || safira.Contains(l.UserId) || l.UserId == casual)
            .ToDictionaryAsync(l => l.UserId, l => (l.League!.Value, l.Division!.Value));

        for (var i = 0; i < 30; i++)
        {
            var expected = i < 8 ? (League.Pedra, 1) : i < 27 ? (League.Pedra, 2) : (League.Pedra, 3);
            Assert.Equal(expected, divisions[pedra[i]]);
        }

        Assert.Equal((League.Safira, 2), divisions[safira[0]]);
        Assert.Equal((League.Safira, 2), divisions[safira[1]]);
        Assert.All(safira.Skip(2).Take(5), id => Assert.Equal((League.Safira, 3), divisions[id]));
        Assert.Equal((League.Safira, 4), divisions[safira[7]]);
        Assert.Equal((League.Safira, 4), divisions[safira[8]]);
        Assert.Equal((League.Pedra, 2), divisions[casual]);

        var rows = await db.LeagueGroupMembers.AsNoTracking().Where(m => m.WeekId == weekId).ToListAsync();
        Assert.Equal(WeeklyOutcome.NotRanked, rows.Single(m => m.UserId == casual).Outcome);
        Assert.Equal(1, rows.Single(m => m.UserId == pedra[0]).FinalPosition);
        Assert.All(rows, m => Assert.NotNull(m.Outcome));

        // A semana fechou e a nova começa onde ela terminou, sem bits.
        var closed = await db.LeagueWeeks.AsNoTracking().SingleAsync(w => w.Id == weekId);
        Assert.Equal(LeagueWeekStatus.Closed, closed.Status);
        var current = await db.LeagueWeeks.AsNoTracking().SingleAsync(w => w.Id == report.CurrentWeekId);
        Assert.Equal((LeagueWeekStatus.Open, closed.EndsAt), (current.Status, current.StartsAt));
        Assert.False(await db.LeagueGroupMembers.AnyAsync(m => m.WeekId == current.Id && pedra.Contains(m.UserId)));

        // Rodar de novo não fecha nada que já foi fechado.
        await using var jobScope = factory.Services.CreateAsyncScope();
        var again = await jobScope.ServiceProvider.GetRequiredService<WeeklyCloseService>()
            .CloseDueWeeksAsync(DateTime.UtcNow, CancellationToken.None);
        Assert.Empty(again.ClosedWeeks);
    }

    [MySqlFact]
    public async Task MyGroup_ReturnsTheWeekAndProgress()
    {
        var client = await NewPlayerClientAsync();

        var mine = await client.GetFromJsonAsync<MyLeagueDto>("/api/v1/leagues/me/group", Json);

        Assert.NotNull(mine);
        Assert.False(mine!.InGroup);
        Assert.Equal((0m, 0, 5, 20), (mine.Bits, mine.MatchesPlayed, mine.MinimumMatches, mine.MatchesCountedLimit));
        Assert.True(mine.WeekEndsAt > DateTime.UtcNow);

        var global = await client.GetFromJsonAsync<GlobalRankingDto>("/api/v1/leagues/global", Json);
        Assert.Equal(100, global!.Capacity);
    }

    // ---------- Liga de teste ----------

    [MySqlFact]
    public async Task DevLeague_PutsThePlayerInSafira_AndUnlocksFix()
    {
        var client = await NewPlayerClientAsync();

        var response = await client.PostAsJsonAsync("/api/v1/dev/players/league", new { league = "Safira", division = 4 });

        response.EnsureSuccessStatusCode();
        var result = (await response.Content.ReadFromJsonAsync<DevMania.Application.Features.Players.DevLeagueDto>(Json))!;
        Assert.Equal((League.Safira, 4), (result.League, result.Division));
        Assert.Contains(GameMode.Fix, result.UnlockedModes);
        Assert.DoesNotContain(GameMode.Style, result.UnlockedModes);

        var invalid = await client.PostAsJsonAsync("/api/v1/dev/players/league", new { league = "Cristal", division = 2 });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal("invalid_division", await CodeOf(invalid));
    }

    // ---------- Loja ----------

    [MySqlFact]
    public async Task TenSimultaneousPurchases_WithGoldForOne_SpendOnce()
    {
        var client = await NewPlayerClientAsync();
        await GrantAsync(client, Currency.Gold, 100); // 50 do cadastro + 100 = 150

        // Skins e pets de 90 a 120 de ouro: qualquer um cabe em 150, dois nunca (o Gato, 45, saiu da loja: entra a Ovelha, 43).
        int[] items = [31, 32, 33, 37, 43, 31, 32, 33, 37, 43];
        var responses = await Task.WhenAll(items.Select(id => client.PostAsync($"/api/v1/shop/items/{id}/purchase", null)));

        var succeeded = responses.Where(r => r.IsSuccessStatusCode).ToList();
        Assert.Single(succeeded);
        foreach (var failed in responses.Where(r => !r.IsSuccessStatusCode))
        {
            Assert.Contains(await CodeOf(failed), new[] { "insufficient_funds", "item_owned", "concurrency_conflict" });
        }

        var bought = (await succeeded[0].Content.ReadFromJsonAsync<PurchaseResultDto>(Json))!;
        Assert.Equal(150 - bought.Item.Price, bought.Wallet.Gold);

        var me = await client.GetFromJsonAsync<PlayerMeResponse>("/api/v1/players/me", Json);
        Assert.Equal(150 - bought.Item.Price, me!.Gold);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DevManiaDbContext>();
        Assert.Equal(1, await db.LedgerEntries.CountAsync(e => e.UserId == me.UserId && e.Reason == LedgerReason.ItemPurchase));
        Assert.Equal(1, await db.Inventory.CountAsync(i => i.UserId == me.UserId && !db.Items.Any(x => x.Id == i.ItemId && x.IsStarter)));
    }

    [MySqlFact]
    public async Task SameItemTwiceAtOnce_OneGetsItemOwned()
    {
        var client = await NewPlayerClientAsync();
        await GrantAsync(client, Currency.Gold, 1000);

        var responses = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => client.PostAsync("/api/v1/shop/items/43/purchase", null)));

        Assert.Single(responses, r => r.IsSuccessStatusCode);
        var failed = responses.Single(r => !r.IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.Conflict, failed.StatusCode);
        Assert.Equal("item_owned", await CodeOf(failed));

        var me = await client.GetFromJsonAsync<PlayerMeResponse>("/api/v1/players/me", Json);
        Assert.Equal(1050 - 90, me!.Gold);
    }

    [MySqlFact]
    public async Task NewAccount_HasTheStarterSkins_WithTheKnightEquipped()
    {
        var client = await NewPlayerClientAsync();

        var inventory = (await client.GetFromJsonAsync<InventoryDto>("/api/v1/inventory", Json))!;
        Assert.Equal([28, 29, 30], inventory.Items.Select(i => i.Item.Id).Order());
        Assert.Equal((ItemSlot.Skin, 28), (inventory.Equipped.Single().Slot, inventory.Equipped.Single().ItemId));
        Assert.Equal("cavaleiro-1", (await client.GetFromJsonAsync<PlayerMeResponse>("/api/v1/players/me", Json))!.Skin);

        var catalog = (await client.GetFromJsonAsync<List<ShopItemDto>>("/api/v1/shop/items?slot=Skin", Json))!;
        Assert.DoesNotContain(catalog, i => i.Id is 28 or 29 or 30);
        Assert.Equal([31, 32, 33, 34, 35, 36], catalog.Select(i => i.Id).Order());

        var everything = (await client.GetFromJsonAsync<List<ShopItemDto>>("/api/v1/shop/items", Json))!;
        Assert.DoesNotContain(everything, i => i.Id < 28);
    }

    [MySqlFact]
    public async Task JewelSkin_BuyEquipAndKeep()
    {
        var client = await NewPlayerClientAsync();

        var broke = await client.PostAsync("/api/v1/shop/items/34/purchase", null); // Cavaleiro Real: 12 joias
        Assert.Equal(HttpStatusCode.UnprocessableEntity, broke.StatusCode);
        Assert.Equal("insufficient_funds", await CodeOf(broke));

        await GrantAsync(client, Currency.Jewel, 12);
        var bought = await client.PostAsync("/api/v1/shop/items/34/purchase", null);
        bought.EnsureSuccessStatusCode();
        Assert.Equal(0, (await bought.Content.ReadFromJsonAsync<PurchaseResultDto>(Json))!.Wallet.Jewels);

        var wrongSlot = await client.PutAsJsonAsync("/api/v1/inventory/equipment/Pet", new { itemId = 34 });
        Assert.Equal("wrong_slot", await CodeOf(wrongSlot));
        var notOwned = await client.PutAsJsonAsync("/api/v1/inventory/equipment/Skin", new { itemId = 35 });
        Assert.Equal("item_not_owned", await CodeOf(notOwned));

        var equipped = await client.PutAsJsonAsync("/api/v1/inventory/equipment/Skin", new { itemId = 34 });
        equipped.EnsureSuccessStatusCode();
        Assert.Equal(34, (await equipped.Content.ReadFromJsonAsync<InventoryDto>(Json))!.Equipped.Single().ItemId);
        Assert.Equal("cavaleiro-3", (await client.GetFromJsonAsync<PlayerMeResponse>("/api/v1/players/me", Json))!.Skin);

        var removed = await client.DeleteAsync("/api/v1/inventory/equipment/Skin");
        Assert.Equal(HttpStatusCode.Conflict, removed.StatusCode);
        Assert.Equal("skin_required", await CodeOf(removed));

        var gift = await client.PostAsync("/api/v1/shop/items/29/purchase", null);
        Assert.Equal("item_owned", await CodeOf(gift));
    }

    // ---------- Apoio ----------

    private static IReadOnlyList<decimal> Descending(int count) =>
        Enumerable.Range(0, count).Select(i => (decimal)(count - i) * 10).ToList();

    private async Task<WeeklyCloseReportDto> ForceCloseAsync(HttpClient client)
    {
        for (var attempt = 1; ; attempt++)
        {
            var response = await client.PostAsync("/api/v1/dev/leagues/close-week", null);
            if (response.StatusCode == HttpStatusCode.Conflict && attempt < 3)
            {
                // Outro teste acabou de virar a semana no mesmo segundo.
                await Task.Delay(TimeSpan.FromSeconds(1.1));
                continue;
            }

            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<WeeklyCloseReportDto>(Json))!;
        }
    }

    private static async Task GrantAsync(HttpClient client, Currency currency, int amount)
    {
        var response = await client.PostAsJsonAsync("/api/v1/dev/wallet/grant", new { currency, amount }, Json);
        response.EnsureSuccessStatusCode();
    }

    private static async Task<string?> CodeOf(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.TryGetProperty("code", out var code) ? code.GetString() : null;
    }

    private async Task<(int WeekId, List<Guid> Ids)> SeedGroupAsync(League league, int division, IReadOnlyList<decimal> bits)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DevManiaDbContext>();
        var now = scope.ServiceProvider.GetRequiredService<GameCalendar>().UtcNow;
        var week = await scope.ServiceProvider.GetRequiredService<LeagueService>().EnsureCurrentWeekAsync(now, CancellationToken.None);

        var group = LeagueGroup.Create(week.Id, league, division, now);
        db.LeagueGroups.Add(group);

        var ids = new List<Guid>();
        for (var i = 0; i < bits.Count; i++)
        {
            var id = AddUser(db, league, division);
            var member = LeagueGroupMember.Start(week.Id, id, league, division, now);
            member.RecordMatch(bits[i]);
            for (var m = 1; m < 5; m++) member.RecordMatch(0m);
            member.JoinGroup(group, now.AddSeconds(i));
            db.LeagueGroupMembers.Add(member);
            ids.Add(id);
        }

        await db.SaveChangesAsync();
        return (week.Id, ids);
    }

    private async Task<Guid> SeedUngroupedAsync(League league, int division, int matches)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DevManiaDbContext>();
        var now = scope.ServiceProvider.GetRequiredService<GameCalendar>().UtcNow;
        var week = await scope.ServiceProvider.GetRequiredService<LeagueService>().EnsureCurrentWeekAsync(now, CancellationToken.None);

        var id = AddUser(db, league, division);
        var member = LeagueGroupMember.Start(week.Id, id, league, division, now);
        for (var m = 0; m < matches; m++) member.RecordMatch(100m);
        db.LeagueGroupMembers.Add(member);

        await db.SaveChangesAsync();
        return id;
    }

    private static Guid AddUser(DevManiaDbContext db, League league, int division)
    {
        var id = Guid.NewGuid();
        var name = $"liga{id:N}"[..20];
        db.Users.Add(new ApplicationUser
        {
            Id = id,
            UserName = name,
            NormalizedUserName = name.ToUpperInvariant(),
            Email = $"{name}@exemplo.com",
            NormalizedEmail = $"{name}@EXEMPLO.COM",
            SecurityStamp = Guid.NewGuid().ToString("N"),
            CreatedAt = DateTime.UtcNow
        });

        var playerLeague = PlayerLeague.CreateUnplaced(id);
        playerLeague.CompletePlacement(0); // Madeira 4
        while (playerLeague.League != league || playerLeague.Division != division)
        {
            playerLeague.ApplyWeeklyOutcome(WeeklyOutcome.Promoted);
        }

        db.PlayerLeagues.Add(playerLeague);
        return id;
    }

    private async Task<HttpClient> NewPlayerClientAsync()
    {
        var client = factory.CreateClient();
        var email = $"loja-{Guid.NewGuid():N}@exemplo.com";
        await client.PostAsJsonAsync("/api/v1/auth/email-code", new { email });
        var register = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email,
            code = DevManiaApiFactory.FixedEmailCode,
            password = "excalibur1",
            userName = $"l{Guid.NewGuid():N}"[..16],
            displayName = "Mercador"
        });

        register.EnsureSuccessStatusCode();
        var auth = (await register.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return client;
    }
}
