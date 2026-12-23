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
    private readonly InMemoryLeagues leagues = new();
    private readonly InMemoryAcademy academy = new();
    private readonly InMemorySubmissions submissions = new();
    private readonly InMemoryMentor mentor = new();
    private readonly DevSeedService seed;
    private readonly CancellationToken ct = CancellationToken.None;

    public DevSeedTests()
    {
        var calendar = new GameCalendar(time);
        var playerService = new PlayerService(identity, players, masters, social, shop, unitOfWork, calendar);
        var auth = new AuthService(identity, new InMemoryEmailCodes(), players, ledger, masters, unitOfWork, new FakeJwtTokenService(),
            new CapturingEmailSender(), new FixedRandom(code: "482915"), calendar, playerService, social, shop, NullLogger<AuthService>.Instance);
        seed = new DevSeedService(auth, identity, players, masters, ledger, social, leagues,
            new DevMania.Application.Features.Leagues.LeagueService(leagues, players, unitOfWork), unitOfWork, calendar,
            academy, submissions, new DevMania.Application.Features.Academy.TopicStatsRecomputer(mentor));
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
    public async Task Seed_SpreadsTheRating_AndPutsTheAccountsInTheLeagueGroup()
    {
        var result = await seed.SeedAsync(new DevSeedRequest
        {
            Count = 4, League = League.Safira, Division = 3, RatingMin = 600, RatingMax = 900, RankedWeek = 5, Friends = false
        }, null, ct);

        Assert.Equal([600, 700, 800, 900], result.Accounts.Select(a => a.Rating));
        var last = result.Accounts[^1].UserId;
        Assert.All(players.Ratings.Where(r => r.UserId == last), r => Assert.Equal(900, r.Rating));

        Assert.All(result.Accounts, a => Assert.Equal((5, true), (a.WeekMatches, a.InGroup)));
        // Quem tem rating maior ganhou mais: os bits sobem junto.
        var bits = result.Accounts.Select(a => a.WeekBits).ToList();
        Assert.Equal(bits.Order(), bits);
        Assert.True(bits[^1] > bits[0]);
        Assert.Single(leagues.Groups);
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
        Assert.Equal("invalid_rating", (await Assert.ThrowsAsync<AppException>(() =>
            seed.SeedAsync(new DevSeedRequest { RatingMin = 900, RatingMax = 600 }, null, ct))).Code);
        Assert.Equal("invalid_ranked_week", (await Assert.ThrowsAsync<AppException>(() =>
            seed.SeedAsync(new DevSeedRequest { RankedWeek = 21 }, null, ct))).Code);
    }

    [Fact]
    public async Task ByDefault_AccountsAreReadyToTestEverything_RubiRichCompetingAndWithTrainingHistory()
    {
        var id = 1;
        foreach (var topic in Enum.GetValues<Topic>())
        {
            foreach (var difficulty in Enum.GetValues<Difficulty>())
            {
                academy.Problems.Add(new DevMania.Domain.Academy.TrainingProblem(id++, topic, difficulty, "Problema", "Resolva.", "f", "function f() {}", []));
            }
        }

        var result = await seed.SeedAsync(new DevSeedRequest { Count = 2, Friends = false }, null, ct);

        Assert.All(result.Accounts, a =>
        {
            var league = players.Leagues.Single(l => l.UserId == a.UserId);
            Assert.Equal((League.Rubi, 2), (league.League, league.Division));
            var profile = players.Profiles.Single(p => p.UserId == a.UserId);
            Assert.Equal((50 + 50_000, 1_000), (profile.GoldBalance, profile.JewelBalance));
            Assert.Equal(8, a.WeekMatches);
            Assert.True(a.InGroup);

            var sessions = academy.Sessions.Where(s => s.UserId == a.UserId).ToList();
            Assert.Equal(6, sessions.Count);
            Assert.All(sessions, s => Assert.True(s.IsFinished));
            Assert.All(sessions, s => Assert.InRange(s.StartedAt, time.GetUtcNow().UtcDateTime.AddDays(-11), time.GetUtcNow().UtcDateTime));
            // Pelo menos uma tentativa certa por treino, algumas erradas antes.
            var mine = submissions.All.Where(s => s.UserId == a.UserId).ToList();
            Assert.True(mine.Count > 6);
            Assert.Contains(mine, s => s.ErrorType == ErrorType.WrongAnswer);
        });
        Assert.Empty(social.Friendships);
    }
}
