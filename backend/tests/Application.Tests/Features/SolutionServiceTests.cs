using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Features.Guilds;
using DevMania.Application.Features.Practice;
using DevMania.Application.Features.Social;
using DevMania.Application.Features.Solutions;
using DevMania.Application.Tests.Fakes;
using DevMania.Domain.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Solutions;
using Microsoft.Extensions.Logging.Abstractions;

namespace DevMania.Application.Tests.Features;

public class SolutionServiceTests
{
    private static readonly DateTimeOffset Wednesday = new(2026, 12, 16, 15, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider time = new(Wednesday);
    private readonly InMemoryQuests quests = new();
    private readonly InMemoryPlayers players = new();
    private readonly InMemorySolutions solutions = new();
    private readonly FakeUnitOfWork unitOfWork = new();
    private readonly SolutionService service;
    private readonly Guid me = Guid.NewGuid();
    private readonly Guid other = Guid.NewGuid();
    private readonly int questId;
    private readonly int problemId;

    public SolutionServiceTests()
    {
        var calendar = new GameCalendar(time);
        var ledger = new InMemoryLedger();
        var social = new InMemorySocial();
        var practice = new PracticeService(new QuestScheduler(quests, unitOfWork, NullLogger<QuestScheduler>.Instance), quests,
            new InMemoryProgress(), new InMemorySubmissions(), players, ledger, new ScriptedSandbox(), unitOfWork, new FixedRandom(0.9),
            calendar, new StreakService(social, players, ledger, calendar), new InMemoryMentor(), new GuildActivityRecorder(new InMemoryGuilds()),
            new SolutionRecorder(solutions, unitOfWork, calendar), NullLogger<PracticeService>.Instance);
        service = new SolutionService(solutions, quests, players, new InMemoryMasters(), practice, unitOfWork, new CommentThrottle(calendar), calendar);

        foreach (var (id, difficulty) in new[] { (1, Difficulty.Easy), (3, Difficulty.Medium), (5, Difficulty.Hard) })
        {
            var problem = new QuestProblem(id, $"Problema {id}", "D", QuestKind.Daily, difficulty, null, [], [], [], ReviewStatus.Approved);
            problem.Starters.Add(new QuestProblemStarter(id, ProgrammingLanguage.JavaScript, "somaPares", "function somaPares(l) {}"));
            quests.Problems.Add(problem);
        }

        var today = practice.GetTodayAsync(me, CancellationToken.None).GetAwaiter().GetResult();
        questId = today.Daily.Single(q => q.Difficulty == Difficulty.Easy).Id;
        problemId = 1;

        players.Add(PlayerProfile.Create(me, "Percival", 1, Wednesday.UtcDateTime));
        players.Add(PlayerProfile.Create(other, "Morgana", 7, Wednesday.UtcDateTime));
    }

    private QuestSolution Solution(Guid user, string code)
    {
        var shape = SolutionNormalizer.Analyze(code, ProgrammingLanguage.JavaScript, "somaPares");
        var solution = new QuestSolution(user, problemId, ProgrammingLanguage.JavaScript, code, shape.Hash, 1, 60_000, Wednesday.UtcDateTime);
        solutions.Add(solution);
        return solution;
    }

    [Fact]
    public async Task OnlyWhoSolved_SeesTheSolutions()
    {
        var error = await Assert.ThrowsAsync<AppException>(() =>
            service.ListAsync(me, questId, SolutionFilter.Likes, null, 1, 10, CancellationToken.None));
        Assert.Equal((AppErrorKind.Forbidden, "solutions_locked"), (error.Kind, error.Code));
    }

    [Fact]
    public async Task SimilarSolutions_AreCountedTogether_AndTheMentorComments()
    {
        solutions.Solved.Add((me, problemId));
        Solution(me, "function somaPares(lista) { let t = 0; for (const n of lista) if (n % 2 === 0) t += n; return t; }");
        Solution(other, "function somaPares(xs) {\n  let acc = 0; // soma\n  for (const x of xs) if (x % 2 === 0) acc += x;\n  return acc;\n}");
        Solution(Guid.NewGuid(), "const somaPares = l => l.filter(n => n % 2 === 0).reduce((s, n) => s + n, 0);");

        var page = await service.ListAsync(me, questId, SolutionFilter.Used, ProgrammingLanguage.JavaScript, 1, 10, CancellationToken.None);

        Assert.Equal(3, page.Total);
        Assert.Equal([2, 2, 1], page.Items.Select(i => i.Similar));
        Assert.NotNull(page.Mine);
        Assert.True(page.Mine!.Mine);
        Assert.Equal("Cauã", page.Mentor!.Name);
        Assert.Contains("caminho mais comum", page.Mentor.Comment);
        Assert.Equal(["Problema 3", "Problema 5"], page.NextQuests.Select(q => q.Title));
    }

    [Fact]
    public async Task MineFilter_ShowsOnlyMySolutions()
    {
        solutions.Solved.Add((me, problemId));
        Solution(me, "function somaPares() { return 1; }");
        Solution(other, "function somaPares() { return 2; }");

        var page = await service.ListAsync(me, questId, SolutionFilter.Mine, null, 1, 10, CancellationToken.None);
        Assert.Equal(1, page.Total);
        Assert.Equal(me, page.Items.Single().UserId);
    }

    [Fact]
    public async Task Like_IsOnePerPlayer_AndToggles()
    {
        solutions.Solved.Add((me, problemId));
        var solution = Solution(other, "function somaPares() {}");

        var liked = await service.ToggleLikeAsync(me, solution.Id, CancellationToken.None);
        Assert.Equal((1, true), (liked.Likes, liked.Liked));
        Assert.Single(solutions.Likes);
        var undone = await service.ToggleLikeAsync(me, solution.Id, CancellationToken.None);
        Assert.Equal((0, false), (undone.Likes, undone.Liked));
    }

    [Fact]
    public async Task Comments_HaveSizeLimit_AndOnePerTenSeconds()
    {
        solutions.Solved.Add((me, problemId));
        var solution = Solution(other, "function somaPares() {}");

        var tooLong = await Assert.ThrowsAsync<DomainException>(() =>
            service.CommentAsync(me, solution.Id, new string('a', 501), CancellationToken.None));
        Assert.Equal("comment_too_long", tooLong.Code);

        var first = await service.CommentAsync(me, solution.Id, "Bonito!", CancellationToken.None);
        Assert.Equal(("Percival", "Bonito!"), (first.DisplayName, first.Text));

        var tooFast = await Assert.ThrowsAsync<AppException>(() => service.CommentAsync(me, solution.Id, "De novo", CancellationToken.None));
        Assert.Equal(AppErrorKind.TooManyRequests, tooFast.Kind);

        time.Advance(TimeSpan.FromSeconds(11));
        await service.CommentAsync(me, solution.Id, "De novo", CancellationToken.None);
        Assert.Equal(["Bonito!", "De novo"], (await service.CommentsAsync(me, solution.Id, CancellationToken.None)).Select(c => c.Text));
    }

    [Fact]
    public async Task Comments_AreLocked_ForWhoDidNotSolve()
    {
        var solution = Solution(other, "function somaPares() {}");
        var error = await Assert.ThrowsAsync<AppException>(() => service.CommentsAsync(me, solution.Id, CancellationToken.None));
        Assert.Equal("solutions_locked", error.Code);
    }
}
