using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Academy;
using DevMania.Application.Features.Guilds;
using DevMania.Application.Tests.Fakes;
using DevMania.Domain.Academy;
using DevMania.Domain.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Guilds;
using DevMania.Domain.Mentor;
using Microsoft.Extensions.Logging.Abstractions;

namespace DevMania.Application.Tests.Features;

public class ChatServiceTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 15, 0, 0, TimeSpan.Zero);
    private readonly FakeTimeProvider time = new(Start);
    private readonly InMemoryChat chat = new();
    private readonly InMemoryGuilds guilds = new();
    private readonly InMemoryPlayers players = new();
    private readonly ChatService service;
    private readonly Guid user = Guid.NewGuid();
    private readonly CancellationToken ct = CancellationToken.None;

    public ChatServiceTests()
    {
        var calendar = new GameCalendar(time);
        service = new ChatService(chat, guilds, players, new FakeUnitOfWork(), new ChatThrottle(calendar), calendar);
        players.Add(PlayerProfile.Create(user, "Arthur", 1, Start.UtcDateTime));
    }

    [Fact]
    public async Task OneMessagePerSecond_PerPlayer()
    {
        var line = await service.SendAsync(user, "taberna:papo", "olá", ct);
        Assert.Equal(("Arthur", "olá"), (line.DisplayName, line.Text));

        var error = await Assert.ThrowsAsync<AppException>(() => service.SendAsync(user, "taberna:javascript", "de novo", ct));
        Assert.Equal((AppErrorKind.TooManyRequests, "chat_too_fast"), (error.Kind, error.Code));

        time.Advance(ChatThrottle.MinInterval);
        await service.SendAsync(user, "taberna:papo", "agora pode", ct);
        Assert.Equal(2, chat.Messages.Count);
    }

    [Fact]
    public async Task LongMessages_AreCut_EmptyOnesRefused()
    {
        await service.SendAsync(user, "taberna:papo", new string('a', 500), ct);
        Assert.Equal(ChatMessage.TextMax, chat.Messages.Single().Text.Length);

        time.Advance(TimeSpan.FromSeconds(2));
        await Assert.ThrowsAsync<DomainException>(() => service.SendAsync(user, "taberna:papo", "   ", ct));
    }

    [Fact]
    public async Task TheClanChat_IsOnlyForMembers()
    {
        var guildId = Guid.NewGuid();
        var channel = ChatService.GuildChannel(guildId);

        Assert.Equal("not_guild_member", (await Assert.ThrowsAsync<AppException>(() => service.HistoryAsync(user, channel, ct))).Code);

        guilds.Members.Add(new GuildMember(guildId, user, GuildRole.Member, Start.UtcDateTime));
        await service.SendAsync(user, channel, "oi, clã", ct);
        Assert.Single(await service.HistoryAsync(user, channel, ct));
    }

    [Theory]
    [InlineData("taberna")]
    [InlineData("taberna:xadrez")]
    [InlineData("guild:abc")]
    [InlineData("mundo")]
    public async Task UnknownChannels_AreRefused(string channel) =>
        Assert.Equal("invalid_channel", (await Assert.ThrowsAsync<AppException>(() => service.SendAsync(user, channel, "oi", ct))).Code);
}

public class AcademyPurchaseTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 15, 0, 0, TimeSpan.Zero);
    private readonly FakeTimeProvider time = new(Start);
    private readonly InMemoryAcademy academy = new();
    private readonly InMemoryMentor mentor = new();
    private readonly InMemoryPlayers players = new();
    private readonly InMemoryLedger ledger = new();
    private readonly InMemorySubmissions submissions = new();
    private readonly AcademyService service;
    private readonly Guid user = Guid.NewGuid();
    private readonly CancellationToken ct = CancellationToken.None;

    public AcademyPurchaseTests()
    {
        service = new AcademyService(academy, mentor, players, ledger, submissions, new ScriptedSandbox(), new FakeUnitOfWork(),
            new FixedRandom(), new GuildActivityRecorder(new InMemoryGuilds()), new GameCalendar(time), NullLogger<AcademyService>.Instance, new TopicStatsRecomputer(mentor));

        var profile = PlayerProfile.Create(user, "Arthur", 1, Start.UtcDateTime);
        profile.Post(Currency.Gold, 100, LedgerReason.DevGrant, null, null, Start.UtcDateTime);
        players.Add(profile);

        var id = 1;
        foreach (var difficulty in Enum.GetValues<Difficulty>())
        {
            for (var i = 0; i < 5; i++)
            {
                academy.Problems.Add(new TrainingProblem(id++, Topic.Arrays, difficulty, $"Problema {id}", "Resolva.", "f", "function f() {}", [],
                    ["Use um laço.", "Um acumulador.", "let s = 0;"]));
            }
        }
    }

    private int Gold => players.Profiles.Single().GoldBalance;

    [Fact]
    public async Task BuyingATraining_DebitsThePriceThroughTheLedger()
    {
        var session = await service.StartAsync(user, new StartTrainingRequest { Topic = Topic.Arrays, Difficulty = Difficulty.Medium, Count = 3 }, ct);

        Assert.Equal(3, session.Items.Count);
        Assert.Equal(100 - 60, Gold);
        var entry = ledger.Entries.Single(e => e.Reason == LedgerReason.TrainingPurchase);
        Assert.Equal((-60, "TrainingSession"), (entry.Amount, entry.RefType));
        Assert.Equal(60, academy.Sessions.Single().PaidGold);
    }

    [Fact]
    public async Task NotEnoughGold_BuysNothing()
    {
        await Assert.ThrowsAsync<InsufficientFundsException>(() =>
            service.StartAsync(user, new StartTrainingRequest { Topic = Topic.Arrays, Difficulty = Difficulty.Hard, Count = 5 }, ct));
        Assert.Empty(academy.Sessions);
        Assert.Equal(100, Gold);
    }

    [Fact]
    public async Task TheMentorsFreeCredit_PaysOneQuestion_OnlyOnce()
    {
        var credit = new FreeTrainingCredit(user, 7, Difficulty.Hard, Start.UtcDateTime);
        mentor.Credits.Add(credit);

        var session = await service.StartAsync(user, new StartTrainingRequest { Topic = Topic.Arrays, FreeCreditId = credit.Id }, ct);

        Assert.Single(session.Items);
        Assert.Equal(100, Gold);
        Assert.DoesNotContain(ledger.Entries, e => e.Reason == LedgerReason.TrainingPurchase);
        Assert.True(credit.IsUsed);
        Assert.True(academy.Sessions.Single().FromMentor);

        var again = await Assert.ThrowsAsync<AppException>(() =>
            service.StartAsync(user, new StartTrainingRequest { Topic = Topic.Arrays, FreeCreditId = credit.Id }, ct));
        Assert.Equal("free_training_not_found", again.Code);
    }

    [Fact]
    public async Task AnotherPlayersCredit_CannotBeUsed()
    {
        var credit = new FreeTrainingCredit(Guid.NewGuid(), 7, Difficulty.Easy, Start.UtcDateTime);
        mentor.Credits.Add(credit);

        await Assert.ThrowsAsync<AppException>(() =>
            service.StartAsync(user, new StartTrainingRequest { Topic = Topic.Arrays, FreeCreditId = credit.Id }, ct));
        Assert.False(credit.IsUsed);
    }

    [Fact]
    public async Task TheSession_CarriesTheThreeHintsOfEachQuestion()
    {
        var session = await service.StartAsync(user, new StartTrainingRequest { Topic = Topic.Arrays, Difficulty = Difficulty.Easy, Count = 1 }, ct);

        Assert.Equal(["Use um laço.", "Um acumulador.", "let s = 0;"], session.Items.Single().Hints);
    }

    [Fact]
    public async Task Abandoning_TheTrainingDoesNotCount_ButTheGoldIsNotReturned()
    {
        var dto = await service.StartAsync(user, new StartTrainingRequest { Topic = Topic.Arrays, Difficulty = Difficulty.Medium, Count = 3 }, ct);
        var problemId = dto.Items[0].ProblemId;
        submissions.Add(new Submission(Guid.NewGuid(), user, null, SubmissionKind.Submit, "x", ProgrammingLanguage.JavaScript, 1, 3,
            ErrorType.WrongAnswer, 1000, Start.UtcDateTime.AddMinutes(1), topic: Topic.Arrays, trainingProblemId: problemId));
        time.Advance(TimeSpan.FromMinutes(5));

        await service.AbandonAsync(user, dto.Id, ct);

        var session = academy.Sessions.Single();
        Assert.True(session.IsAbandoned);
        Assert.Empty(submissions.All);
        Assert.Equal(100 - 60, Gold);
        Assert.DoesNotContain(ledger.Entries, e => e.Amount > 0 && e.Reason == LedgerReason.TrainingPurchase);
        var overview = await service.GetOverviewAsync(user, ct);
        Assert.Empty(overview.Sessions);

        var run = await Assert.ThrowsAsync<DomainException>(() =>
            service.RunAsync(user, dto.Id, 1, new CodeRequest { Code = "function f() {}", Language = ProgrammingLanguage.JavaScript }, ct));
        Assert.Equal("training_abandoned", run.Code);

        // Abandonar de novo não faz nada.
        await service.AbandonAsync(user, dto.Id, ct);
    }

    [Fact]
    public void AFinishedTraining_CannotBeAbandoned()
    {
        var session = TrainingSession.Start(user, Topic.Arrays, Difficulty.Easy, [1], 0, false, Start.UtcDateTime);
        session.Solve(1, Start.UtcDateTime);

        var error = Assert.Throws<DomainException>(() => session.Abandon(Start.UtcDateTime));
        Assert.Equal("training_finished", error.Code);
    }
}
