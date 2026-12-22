using DevMania.Application.Features.Solutions;
using DevMania.Application.Features.Guilds;
using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Practice;
using DevMania.Application.Features.Social;
using DevMania.Application.Tests.Fakes;
using DevMania.Domain.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;

namespace DevMania.Application.Tests.Features;

public class PracticeServiceTests
{
    // Quarta-feira, 12:00 em São Paulo: nível semanal 4.
    private static readonly DateTimeOffset Wednesday = new(2026, 12, 16, 15, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 16);

    private readonly FakeTimeProvider time = new(Wednesday);
    private readonly InMemoryQuests quests = new();
    private readonly InMemoryProgress progress = new();
    private readonly InMemorySubmissions submissions = new();
    private readonly InMemoryPlayers players = new();
    private readonly InMemoryLedger ledger = new();
    private readonly ScriptedSandbox sandbox = new();
    private readonly InMemorySocial social = new();
    private readonly InMemoryMentor mentor = new();
    private readonly InMemoryGuilds guilds = new();
    private readonly InMemorySolutions solutions = new();
    private readonly FakeUnitOfWork unitOfWork = new();
    private readonly FixedRandom random = new(value: 0.0);
    private readonly PracticeService practice;
    private readonly Guid userId = Guid.NewGuid();

    public PracticeServiceTests()
    {
        var calendar = new GameCalendar(time);
        var scheduler = new QuestScheduler(quests, unitOfWork, NullLogger<QuestScheduler>.Instance);
        practice = new PracticeService(scheduler, quests, progress, submissions, players, ledger, sandbox, unitOfWork,
            random, calendar, new StreakService(social, players, ledger, calendar), mentor, new GuildActivityRecorder(guilds),
            new SolutionRecorder(solutions, unitOfWork, calendar), NullLogger<PracticeService>.Instance);

        quests.Problems.AddRange(
        [
            Problem(1, QuestKind.Daily, Difficulty.Easy, null),
            Problem(2, QuestKind.Daily, Difficulty.Easy, null),
            Problem(3, QuestKind.Daily, Difficulty.Medium, null),
            Problem(5, QuestKind.Daily, Difficulty.Hard, null),
            Problem(104, QuestKind.Weekly, null, 4),
            Problem(105, QuestKind.Weekly, null, 5)
        ]);

        var profile = PlayerProfile.Create(userId, "Percival", null, Wednesday.UtcDateTime);
        profile.GrantSignupBonus(Wednesday.UtcDateTime);
        players.Add(profile);
    }

    private static QuestProblem Problem(int id, QuestKind kind, Difficulty? difficulty, int? level)
    {
        var problem = new QuestProblem(id, $"Problema {id}", "Descrição", kind, difficulty, level,
            ["regra"], ["restrição"], [new QuestExample("f(1)", "1")], ReviewStatus.Approved);

        for (var order = 1; order <= 4; order++)
        {
            problem.Tests.Add(new QuestProblemTest(id * 100 + order, id, order, $"[{order}]", $"{order}", hidden: order > 2));
        }

        problem.Starters.Add(new QuestProblemStarter(id, ProgrammingLanguage.JavaScript, "f", "function f(x) {}"));
        problem.Starters.Add(new QuestProblemStarter(id, ProgrammingLanguage.Python, "f", "def f(x):\n    pass"));
        for (var order = 1; order <= 3; order++)
        {
            problem.Hints.Add(new QuestProblemHint(id, order, $"Dica {order} do problema {id}"));
        }

        return problem;
    }

    private static CodeRequest Code(ProgrammingLanguage language = ProgrammingLanguage.JavaScript) =>
        new() { Code = "function f(x) { return x; }", Language = language };

    private async Task<QuestSummaryDto> EasyQuestAsync() =>
        (await practice.GetTodayAsync(userId, CancellationToken.None)).Daily.Single(q => q.Difficulty == Difficulty.Easy);

    private int Gold => players.Profiles.Single().GoldBalance;

    [Fact]
    public async Task Today_CreatesThreeDailiesAndTheWeeklyOfTheDay()
    {
        var today = await practice.GetTodayAsync(userId, CancellationToken.None);

        Assert.Equal(Today, today.Date);
        Assert.Equal([Difficulty.Easy, Difficulty.Medium, Difficulty.Hard], today.Daily.Select(q => q.Difficulty!.Value));
        Assert.Equal([10, 20, 40], today.Daily.Select(q => q.GoldReward));
        Assert.Equal([3, 5, 10], today.Daily.Select(q => q.HintPrice));

        Assert.NotNull(today.Weekly);
        Assert.Equal(4, today.Weekly!.DayLevel);
        Assert.Equal(40, today.Weekly.GoldReward);
        Assert.Equal(4, quests.Quests.Count);
    }

    [Fact]
    public async Task Today_IsIdempotent()
    {
        await practice.GetTodayAsync(userId, CancellationToken.None);
        await practice.GetTodayAsync(userId, CancellationToken.None);
        Assert.Equal(4, quests.Quests.Count);
    }

    [Fact]
    public async Task Today_WeekBoardRunsSundayToSaturday()
    {
        var week = (await practice.GetTodayAsync(userId, CancellationToken.None)).Week;

        Assert.Equal(7, week.Count);
        Assert.Equal(new DateOnly(2026, 12, 13), week[0].Date);
        Assert.Equal(DayOfWeek.Sunday, week[0].DayOfWeek);
        Assert.Equal([1, 2, 3, 4, 5, 6, 7], week.Select(d => d.Level));
        Assert.Equal([10, 20, 30, 40, 50, 60, 70], week.Select(d => d.GoldReward));

        Assert.Equal(WeekDayStatus.Missed, week[0].Status);
        Assert.Equal(WeekDayStatus.Available, week[3].Status);
        Assert.Equal("Problema 104", week[3].Title);
        Assert.Equal(WeekDayStatus.Upcoming, week[4].Status);
        Assert.Null(week[4].Title); // dia futuro não revela o problema
    }

    [Fact]
    public async Task Rotation_PicksTheOtherEasyProblemTheNextDay()
    {
        var first = await EasyQuestAsync();
        time.Advance(TimeSpan.FromDays(1));
        var second = await EasyQuestAsync();

        Assert.Equal("Problema 1", first.Title);
        Assert.Equal("Problema 2", second.Title);
    }

    [Fact]
    public async Task Detail_HidesHiddenTestsAndLockedHints()
    {
        var quest = await EasyQuestAsync();
        var detail = await practice.GetQuestAsync(userId, quest.Id, CancellationToken.None);

        Assert.Equal([1, 2], detail.PublicTests.Select(t => t.Order));
        Assert.Equal(2, detail.HiddenTestCount);
        Assert.Equal(2, detail.Starters.Count);
        Assert.All(detail.Hints, h => Assert.Null(h.Text));
        Assert.All(detail.Hints, h => Assert.Equal(3, h.Price));
        Assert.True(detail.Playable);
        Assert.Null(detail.StartedAt);
    }

    [Fact]
    public async Task Start_DoesNotRestartTheClock()
    {
        var quest = await EasyQuestAsync();
        var first = await practice.StartAsync(userId, quest.Id, CancellationToken.None);
        time.Advance(TimeSpan.FromMinutes(3));
        var second = await practice.StartAsync(userId, quest.Id, CancellationToken.None);

        Assert.Equal(first.StartedAt, second.StartedAt);
        Assert.Single(progress.Sessions);
    }

    [Fact]
    public async Task Run_SendsOnlyPublicTestsWithDebug_AndRecordsTheAttempt()
    {
        var quest = await EasyQuestAsync();
        var run = await practice.RunAsync(userId, quest.Id, Code(), CancellationToken.None);

        var request = Assert.Single(sandbox.Requests);
        Assert.Equal([101, 102], request.Tests.Select(t => t.Id));
        Assert.All(request.Tests, t => Assert.True(t.Debug));

        Assert.Equal(2, run.TotalTests);
        Assert.Equal(2, run.PassedTests);
        Assert.Equal("1", run.Tests[0].ActualJson);
        Assert.Equal(["log do teste"], run.Tests[0].Logs);

        var attempt = Assert.Single(submissions.All);
        Assert.Equal(SubmissionKind.Run, attempt.Kind);
        Assert.Equal(50, Gold); // rodar não paga nada
    }

    [Fact]
    public async Task Submit_AllPass_PaysGoldOnce()
    {
        var quest = await EasyQuestAsync();
        await practice.StartAsync(userId, quest.Id, CancellationToken.None);

        var first = await practice.SubmitAsync(userId, quest.Id, Code(), CancellationToken.None);
        Assert.True(first.Passed);
        Assert.False(first.AlreadyCompleted);
        Assert.Equal(10, first.Reward!.Gold);
        Assert.Equal(60, first.Reward.GoldBalance);
        Assert.Equal(60, Gold);

        var entry = ledger.Entries.Single();
        Assert.Equal((LedgerReason.QuestReward, 10, "Quest"), (entry.Reason, entry.Amount, entry.RefType));

        var again = await practice.SubmitAsync(userId, quest.Id, Code(), CancellationToken.None);
        Assert.True(again.Passed);
        Assert.True(again.AlreadyCompleted);
        Assert.Null(again.Reward);
        Assert.Equal(60, Gold);
        Assert.Single(progress.Completions);
        Assert.Equal(2, submissions.All.Count(s => s.Kind == SubmissionKind.Submit));
    }

    [Fact]
    public async Task Submit_FirstSolve_CountsForTheStreak_OncePerDay()
    {
        var quest = await EasyQuestAsync();
        await practice.StartAsync(userId, quest.Id, CancellationToken.None);
        await practice.SubmitAsync(userId, quest.Id, Code(), CancellationToken.None);
        await practice.SubmitAsync(userId, quest.Id, Code(), CancellationToken.None);

        var streak = Assert.Single(social.Streaks);
        Assert.Equal((userId, 1, (DateOnly?)Today), (streak.UserId, streak.Current, streak.LastActiveDate));
    }

    [Fact]
    public async Task Submit_SendsHiddenTestsWithoutDebug()
    {
        var quest = await EasyQuestAsync();
        await practice.SubmitAsync(userId, quest.Id, Code(), CancellationToken.None);

        var request = sandbox.Requests.Single();
        Assert.Equal([true, true, false, false], request.Tests.Select(t => t.Debug));
    }

    [Fact]
    public async Task Submit_FailingHiddenTest_IsMaskedAndPaysNothing()
    {
        var quest = await EasyQuestAsync();
        sandbox.Behavior = ScriptedSandbox.FailIds(103);

        var result = await practice.SubmitAsync(userId, quest.Id, Code(), CancellationToken.None);

        Assert.False(result.Passed);
        Assert.Equal(3, result.PassedTests);
        var hidden = result.Tests.Single(t => t.Order == 3);
        Assert.True(hidden.Hidden);
        Assert.False(hidden.Passed);
        Assert.Null(hidden.InputJson);
        Assert.Null(hidden.ExpectedJson);
        Assert.Null(hidden.ActualJson);
        Assert.Equal("Falhou no teste 3: resposta errada.", hidden.Message);
        Assert.Equal(50, Gold);
        Assert.Empty(progress.Completions);
        Assert.Equal(ErrorType.WrongAnswer, submissions.All.Single().ErrorType);
    }

    [Fact]
    public async Task Submit_CompileError_MarksEveryTestAsSyntax()
    {
        var quest = await EasyQuestAsync();
        sandbox.Behavior = _ => new SandboxResult(SandboxStatus.CompileError, [], "SyntaxError: Unexpected token (linha 2)");

        var result = await practice.SubmitAsync(userId, quest.Id, Code(), CancellationToken.None);

        Assert.True(result.CompileError);
        Assert.Equal("Erro de sintaxe: SyntaxError: Unexpected token (linha 2)", result.Message);
        Assert.All(result.Tests, t => Assert.Equal(ErrorType.Syntax, t.Error));
        Assert.Equal(ErrorType.Syntax, submissions.All.Single().ErrorType);
    }

    [Fact]
    public async Task SandboxDown_IsUnavailable()
    {
        var quest = await EasyQuestAsync();
        sandbox.Behavior = _ => SandboxResult.Unavailable("Piston não respondeu.");

        var ex = await Assert.ThrowsAsync<AppException>(() => practice.RunAsync(userId, quest.Id, Code(), CancellationToken.None));
        Assert.Equal(AppErrorKind.Unavailable, ex.Kind);
        Assert.Equal("sandbox_unavailable", ex.Code);
    }

    [Fact]
    public async Task LanguageWithoutStarter_IsRejected()
    {
        var quest = await EasyQuestAsync();
        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            practice.RunAsync(userId, quest.Id, Code(ProgrammingLanguage.CSharp), CancellationToken.None));
        Assert.Equal("language_not_available", ex.Code);
    }

    [Fact]
    public async Task LocalSandbox_OffersAndAcceptsOnlyJavaScript()
    {
        sandbox.Languages.RemoveAll(l => l != ProgrammingLanguage.JavaScript);
        var quest = await EasyQuestAsync();

        var detail = await practice.GetQuestAsync(userId, quest.Id, CancellationToken.None);
        Assert.Equal([ProgrammingLanguage.JavaScript], detail.Starters.Select(s => s.Language));

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            practice.RunAsync(userId, quest.Id, Code(ProgrammingLanguage.Python), CancellationToken.None));
        Assert.Equal("language_not_available", ex.Code);
        Assert.Empty(sandbox.Requests);
    }

    [Theory]
    [InlineData(4, 0.0, true)]   // fácil em até 5 min, sorteio favorável
    [InlineData(5, 0.49, true)]
    [InlineData(5, 0.5, false)]  // sorteio desfavorável
    [InlineData(6, 0.0, false)]  // passou de 5 min
    public async Task FreeTraining_DependsOnSpeedAndDraw(int minutes, double draw, bool granted)
    {
        var quest = await EasyQuestAsync();
        await practice.StartAsync(userId, quest.Id, CancellationToken.None);
        time.Advance(TimeSpan.FromMinutes(minutes));
        random.Value = draw;

        var result = await practice.SubmitAsync(userId, quest.Id, Code(), CancellationToken.None);

        Assert.Equal(granted, result.Reward!.FreeTrainingGranted);
        Assert.Equal(granted, progress.Completions.Single().FreeTrainingGranted);
    }

    [Fact]
    public async Task FreeTraining_NeedsAStartedSession()
    {
        var quest = await EasyQuestAsync();
        var result = await practice.SubmitAsync(userId, quest.Id, Code(), CancellationToken.None);
        Assert.False(result.Reward!.FreeTrainingGranted);
    }

    [Fact]
    public async Task FreeTraining_NeverOnWeekly()
    {
        var weekly = (await practice.GetTodayAsync(userId, CancellationToken.None)).Weekly!;
        await practice.StartAsync(userId, weekly.Id, CancellationToken.None);

        var result = await practice.SubmitAsync(userId, weekly.Id, Code(), CancellationToken.None);

        Assert.Equal(40, result.Reward!.Gold);
        Assert.False(result.Reward.FreeTrainingGranted);
    }

    [Fact]
    public async Task Hints_CostGoldInOrder_AndAreNotChargedTwice()
    {
        var quest = await EasyQuestAsync();

        var outOfOrder = await Assert.ThrowsAsync<AppException>(() => practice.UnlockHintAsync(userId, quest.Id, 2, CancellationToken.None));
        Assert.Equal("hint_out_of_order", outOfOrder.Code);

        var first = await practice.UnlockHintAsync(userId, quest.Id, 1, CancellationToken.None);
        Assert.Equal((3, 47, "Dica 1 do problema 1"), (first.Price, first.GoldBalance, first.Text));

        var repeat = await practice.UnlockHintAsync(userId, quest.Id, 1, CancellationToken.None);
        Assert.Equal((0, 47), (repeat.Price, repeat.GoldBalance));

        await practice.UnlockHintAsync(userId, quest.Id, 2, CancellationToken.None);
        await practice.UnlockHintAsync(userId, quest.Id, 3, CancellationToken.None);
        Assert.Equal(41, Gold);
        Assert.Equal(3, ledger.Entries.Count(e => e.Reason == LedgerReason.HintPurchase));

        var fourth = await Assert.ThrowsAsync<AppException>(() => practice.UnlockHintAsync(userId, quest.Id, 4, CancellationToken.None));
        Assert.Equal("hint_not_found", fourth.Code);

        var detail = await practice.GetQuestAsync(userId, quest.Id, CancellationToken.None);
        Assert.All(detail.Hints, h => Assert.NotNull(h.Text));

        var result = await practice.SubmitAsync(userId, quest.Id, Code(), CancellationToken.None);
        Assert.Equal((3, 9), (result.Reward!.HintsUsed, result.Reward.GoldSpentOnHints));
    }

    [Fact]
    public async Task Hints_WithoutEnoughGold_AreRefused()
    {
        var profile = players.Profiles.Single();
        profile.Post(Currency.Gold, -49, LedgerReason.HintPurchase, null, null, Wednesday.UtcDateTime); // sobra 1

        var quest = await EasyQuestAsync();
        await Assert.ThrowsAsync<InsufficientFundsException>(() => practice.UnlockHintAsync(userId, quest.Id, 1, CancellationToken.None));
        Assert.Empty(progress.Unlocks);
        Assert.Equal(1, Gold);
    }

    [Fact]
    public async Task Hints_AfterCompletion_AreClosed()
    {
        var quest = await EasyQuestAsync();
        await practice.SubmitAsync(userId, quest.Id, Code(), CancellationToken.None);

        var ex = await Assert.ThrowsAsync<AppException>(() => practice.UnlockHintAsync(userId, quest.Id, 1, CancellationToken.None));
        Assert.Equal("quest_completed", ex.Code);
    }

    [Fact]
    public async Task YesterdaysQuests_CannotBePlayed()
    {
        var yesterdayEasy = await EasyQuestAsync();
        var yesterdayWeekly = (await practice.GetTodayAsync(userId, CancellationToken.None)).Weekly!;
        time.Advance(TimeSpan.FromDays(1));

        var daily = await Assert.ThrowsAsync<AppException>(() => practice.SubmitAsync(userId, yesterdayEasy.Id, Code(), CancellationToken.None));
        Assert.Equal("quest_not_available", daily.Code);

        var weekly = await Assert.ThrowsAsync<AppException>(() => practice.StartAsync(userId, yesterdayWeekly.Id, CancellationToken.None));
        Assert.Equal("O desafio semanal só pode ser resolvido no dia dele.", weekly.Message);

        var detail = await practice.GetQuestAsync(userId, yesterdayEasy.Id, CancellationToken.None);
        Assert.False(detail.Playable);
    }

    [Fact]
    public async Task CompletedWeekly_ShowsOnTheBoard()
    {
        var weekly = (await practice.GetTodayAsync(userId, CancellationToken.None)).Weekly!;
        await practice.SubmitAsync(userId, weekly.Id, Code(), CancellationToken.None);

        var today = await practice.GetTodayAsync(userId, CancellationToken.None);
        Assert.True(today.Weekly!.Completed);
        Assert.Equal(WeekDayStatus.Completed, today.Week[3].Status);
    }

    [Fact]
    public async Task UnknownQuest_IsNotFound()
    {
        var ex = await Assert.ThrowsAsync<AppException>(() => practice.GetQuestAsync(userId, 999, CancellationToken.None));
        Assert.Equal(AppErrorKind.NotFound, ex.Kind);
    }

    // ---------- Nova tela da Prática: cronômetro, curtida, projeto e pop-up ----------

    [Fact]
    public async Task Start_FreezesTheOtherQuest_AndComingBackContinuesWhereItStopped()
    {
        var today = await practice.GetTodayAsync(userId, CancellationToken.None);
        var easy = today.Daily.Single(q => q.Difficulty == Difficulty.Easy).Id;
        var medium = today.Daily.Single(q => q.Difficulty == Difficulty.Medium).Id;

        await practice.StartAsync(userId, easy, CancellationToken.None);
        time.Advance(TimeSpan.FromMinutes(2));
        var started = await practice.StartAsync(userId, medium, CancellationToken.None);
        Assert.True(started.Running);

        time.Advance(TimeSpan.FromMinutes(10));
        var back = await practice.StartAsync(userId, easy, CancellationToken.None);
        Assert.Equal(120_000, back.ElapsedMs);

        time.Advance(TimeSpan.FromMinutes(1));
        var detail = await practice.GetQuestAsync(userId, easy, CancellationToken.None);
        Assert.Equal(180_000, detail.ElapsedMs);
        Assert.False(progress.Sessions.Single(s => s.QuestId == medium).Running);
    }

    [Fact]
    public async Task Pause_FreezesTheClock()
    {
        var easy = (await EasyQuestAsync()).Id;
        await practice.StartAsync(userId, easy, CancellationToken.None);
        time.Advance(TimeSpan.FromMinutes(3));
        await practice.PauseAsync(userId, easy, CancellationToken.None);
        time.Advance(TimeSpan.FromHours(1));

        var detail = await practice.GetQuestAsync(userId, easy, CancellationToken.None);
        Assert.Equal(180_000, detail.ElapsedMs);
        Assert.False(detail.Running);
    }

    [Fact]
    public async Task SecondSubmit_HasNoGold_ButReturnsTheFinalTime()
    {
        var easy = (await EasyQuestAsync()).Id;
        await practice.StartAsync(userId, easy, CancellationToken.None);
        time.Advance(TimeSpan.FromSeconds(272));

        var first = await practice.SubmitAsync(userId, easy, Code(), CancellationToken.None);
        Assert.True(first.FirstCompletion);
        Assert.Equal(272, first.FinalDurationSeconds);

        time.Advance(TimeSpan.FromMinutes(5));
        var second = await practice.SubmitAsync(userId, easy, Code(), CancellationToken.None);
        Assert.Null(second.Reward);
        Assert.False(second.FirstCompletion);
        Assert.Equal(272, second.FinalDurationSeconds);

        // Resolvida, o cronômetro para no tempo final.
        Assert.Equal(272_000, (await practice.GetQuestAsync(userId, easy, CancellationToken.None)).ElapsedMs);
    }

    [Fact]
    public async Task PassingSubmit_RecordsOnePublicSolutionPerLanguage()
    {
        var easy = (await EasyQuestAsync()).Id;
        await practice.SubmitAsync(userId, easy, Code(), CancellationToken.None);
        await practice.SubmitAsync(userId, easy, new CodeRequest { Code = "function f(y) { return y; }", Language = ProgrammingLanguage.JavaScript }, CancellationToken.None);
        await practice.SubmitAsync(userId, easy, Code(ProgrammingLanguage.Python), CancellationToken.None);

        Assert.Equal(2, solutions.Solutions.Count);
        Assert.Equal("function f(y) { return y; }", solutions.Solutions.Single(s => s.Language == ProgrammingLanguage.JavaScript).Code);

        sandbox.Behavior = ScriptedSandbox.FailIds(303);
        var other = (await practice.GetTodayAsync(userId, CancellationToken.None)).Daily.Single(q => q.Difficulty == Difficulty.Medium).Id;
        await practice.SubmitAsync(userId, other, Code(), CancellationToken.None);
        Assert.Equal(2, solutions.Solutions.Count);
    }

    [Fact]
    public async Task ToggleLike_LikesAndUnlikesTheProblem()
    {
        var easy = (await EasyQuestAsync()).Id;
        Assert.Equal(new QuestLikeResponse(1, true), await practice.ToggleLikeAsync(userId, easy, CancellationToken.None));
        Assert.Equal(new QuestLikeResponse(0, false), await practice.ToggleLikeAsync(userId, easy, CancellationToken.None));
    }

    [Fact]
    public async Task WeeklyProject_SendsTheFiles_AndReadOnlyFilesComeFromTheServer()
    {
        var problem = quests.Problems.Single(p => p.Id == 104);
        problem.Files.Add(new QuestProblemFile(104, "src/selos.js", "module.exports = {};", editable: true));
        problem.Files.Add(new QuestProblemFile(104, "src/pilha.js", "class Pilha {}", editable: false));
        var weekly = (await practice.GetTodayAsync(userId, CancellationToken.None)).Weekly!.Id;

        var detail = await practice.GetQuestAsync(userId, weekly, CancellationToken.None);
        Assert.Equal(["src/selos.js", "src/pilha.js"], detail.Files.Select(f => f.Path));

        await practice.RunAsync(userId, weekly, new CodeRequest
        {
            Language = ProgrammingLanguage.JavaScript,
            Files = new() { ["src/selos.js"] = "module.exports = { f: x => x };", ["src/pilha.js"] = "hackeado" }
        }, CancellationToken.None);

        var files = sandbox.Requests.Last().Files!;
        Assert.Equal("module.exports = { f: x => x };", files["src/selos.js"]);
        Assert.Equal("class Pilha {}", files["src/pilha.js"]);

        var python = await Assert.ThrowsAsync<AppException>(() =>
            practice.RunAsync(userId, weekly, new CodeRequest { Language = ProgrammingLanguage.Python, Files = [] }, CancellationToken.None));
        Assert.Equal("language_not_available", python.Code);
    }
}

public class TerminalServiceTests
{
    private readonly TerminalService terminal = new(new InMemoryTerminal(), new InMemoryQuests());

    [Theory]
    [InlineData("git status", true, "nothing to commit")]
    [InlineData("  git   status ", true, "nothing to commit")]
    [InlineData("git commit -m \"feat: runas\"", true, "commit registrado")]
    [InlineData("rm -rf /", false, null)]
    [InlineData("git add solucao.js", true, "")]
    public async Task OnlyKnownCommandsAreAccepted(string command, bool accepted, string? output)
    {
        var response = await terminal.RunAsync(Guid.NewGuid(), new TerminalCommandRequest { Command = command }, CancellationToken.None);

        Assert.Equal(accepted, response.Accepted);
        if (accepted)
        {
            Assert.Equal(output, response.Output);
        }
        else
        {
            Assert.Equal(TerminalService.NotAllowed, response.Output);
        }
    }

    [Fact]
    public async Task LsAndCat_ShowTheQuestFiles()
    {
        var quests = new InMemoryQuests();
        var problem = new QuestProblem(1, "P", "D", QuestKind.Daily, Difficulty.Easy, null, [], [], [], ReviewStatus.Approved);
        problem.Starters.Add(new QuestProblemStarter(1, ProgrammingLanguage.JavaScript, "f", "function f() {}"));
        quests.Problems.Add(problem);
        quests.Add(Quest.CreateDaily(new DateOnly(2026, 12, 16), problem));
        var questId = quests.Quests.Single().Id;
        var withQuest = new TerminalService(new InMemoryTerminal(), quests);

        var ls = await withQuest.RunAsync(Guid.NewGuid(), new TerminalCommandRequest { Command = "ls", QuestId = questId }, CancellationToken.None);
        Assert.Equal("solucao.js", ls.Output);

        var cat = await withQuest.RunAsync(Guid.NewGuid(), new TerminalCommandRequest { Command = "cat solucao.js", QuestId = questId }, CancellationToken.None);
        Assert.Equal("function f() {}", cat.Output);

        var missing = await withQuest.RunAsync(Guid.NewGuid(), new TerminalCommandRequest { Command = "cat segredo.txt", QuestId = questId }, CancellationToken.None);
        Assert.False(missing.Accepted);
    }
}
