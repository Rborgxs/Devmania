using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Features.Auth;
using DevMania.Application.Features.Players;
using DevMania.Application.Tests.Fakes;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;

namespace DevMania.Application.Tests.Features;

// Seed de contas de teste: cadastro completo, liga, saldo e amizades aceitas.
public class DevSeedTests
{
    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 22, 15, 0, 0, TimeSpan.Zero));
    private readonly FakeIdentityService identity = new();
    private readonly InMemoryPlayers players = new();
    private readonly InMemoryLedger ledger = new();
    private readonly InMemorySocial social = new();
    private readonly InMemoryShop shop = new();
    private readonly InMemoryMasters masters = new();
    private readonly FakeUnitOfWork unitOfWork = new();
    private readonly DevSeedService seed;
    private readonly CancellationToken ct = CancellationToken.None;

    public DevSeedTests()
    {
        var calendar = new GameCalendar(time);
        var playerService = new PlayerService(identity, players, masters, social, shop, unitOfWork, calendar);
        var auth = new AuthService(identity, new InMemoryEmailCodes(), players, ledger, masters, unitOfWork, new FakeJwtTokenService(),
            new CapturingEmailSender(), new FixedRandom(code: "482915"), calendar, playerService, social, shop, NullLogger<AuthService>.Instance);
        seed = new DevSeedService(auth, identity, players, masters, ledger, social, unitOfWork, calendar);
    }

    [Fact]
    public async Task Seed_CreatesAccountsWithLeagueGoldAndFriendships()
    {
        identity.Seed("teste1@x.dev", "teste1", "senha1234"); // já existe: o seed pula para teste2
        var caller = identity.Seed("eu@x.dev", "eu", "senha1234").Id;

        var result = await seed.SeedAsync(new DevSeedRequest { Count = 3, League = League.Safira, Division = 2, Gold = 300, Jewels = 5 }, caller, ct);

        Assert.Equal(["teste2", "teste3", "teste4"], result.Accounts.Select(a => a.UserName));
        Assert.All(result.Accounts, a => Assert.Equal((DevSeedService.DefaultPassword, $"{a.UserName}@devmania.test"), (a.Password, a.Email)));
        Assert.All(result.Accounts, a =>
        {
            var league = players.Leagues.Single(l => l.UserId == a.UserId);
            Assert.Equal((League.Safira, 2, true), (league.League, league.Division, league.PlacementDone));
            Assert.Equal(50 + 300, players.Profiles.Single(p => p.UserId == a.UserId).GoldBalance);
            Assert.Equal(5, players.Profiles.Single(p => p.UserId == a.UserId).JewelBalance);
        });

        // 3 contas + quem chamou = 4 pessoas, todas amigas: 6 amizades aceitas.
        Assert.Equal(6, result.Friendships);
        Assert.All(social.Friendships, f => Assert.Equal(FriendshipStatus.Accepted, f.Status));
        Assert.Equal(3, social.Friendships.Count(f => f.Involves(caller)));
        Assert.Equal(CredentialCheckStatus.Success, (await identity.CheckCredentialsAsync("teste2", DevSeedService.DefaultPassword, ct)).Status);
    }

    [Fact]
    public async Task Seed_WithoutFriends_AndValidatesTheRequest()
    {
        var result = await seed.SeedAsync(new DevSeedRequest { Count = 2, Friends = false }, null, ct);
        Assert.Equal(0, result.Friendships);
        Assert.Empty(social.Friendships);

        Assert.Equal("invalid_count", (await Assert.ThrowsAsync<AppException>(() => seed.SeedAsync(new DevSeedRequest { Count = 21 }, null, ct))).Code);
        Assert.Equal("invalid_prefix", (await Assert.ThrowsAsync<AppException>(() => seed.SeedAsync(new DevSeedRequest { Prefix = "A b" }, null, ct))).Code);
        Assert.Equal("invalid_division", (await Assert.ThrowsAsync<AppException>(() =>
            seed.SeedAsync(new DevSeedRequest { League = League.Pedra, Division = 9 }, null, ct))).Code);
    }
}
