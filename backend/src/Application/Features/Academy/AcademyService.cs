using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Guilds;
using DevMania.Domain.Academy;
using DevMania.Domain.Guilds;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Mentor;
using Microsoft.Extensions.Logging;

namespace DevMania.Application.Features.Academy;

// Academia: sessões de treino pagas em ouro (ou pela conta do mestre), com o mesmo sandbox da Prática.
public sealed class AcademyService(
    IAcademyRepository academy,
    IMentorRepository mentor,
    IPlayerRepository players,
    ILedgerRepository ledger,
    ISubmissionRepository submissions,
    ISandboxClient sandbox,
    IUnitOfWork unitOfWork,
    IRandomSource random,
    GuildActivityRecorder guildActivity,
    GameCalendar calendar,
    ILogger<AcademyService> logger)
{
    private const int RecentSessions = 10;
    private const int ChartDays = 30;

    public async Task<AcademyOverviewDto> GetOverviewAsync(Guid userId, CancellationToken cancellationToken)
    {
        var counts = await academy.GetProblemCountsAsync(cancellationToken);
        var topics = Enum.GetValues<Topic>()
            .Select(t => new AcademyTopicDto(t, TopicNames.Label(t),
                Count(counts, t, Difficulty.Easy), Count(counts, t, Difficulty.Medium), Count(counts, t, Difficulty.Hard)))
            .ToList();

        var prices = Enum.GetValues<Difficulty>().Select(d => new DifficultyPriceDto(d, TrainingRules.PricePerQuestion(d))).ToList();
        var credits = await mentor.GetUnusedCreditsAsync(userId, cancellationToken);
        var sessions = await academy.GetRecentSessionsAsync(userId, RecentSessions, cancellationToken);

        return new AcademyOverviewDto(topics, prices, TrainingRules.AllowedCounts,
            credits.Select(c => new FreeCreditDto(c.Id, c.Difficulty, c.CreatedAt)).ToList(),
            sessions.Select(Summary).ToList());
    }

    public async Task<PlayerStatsDto> GetStatsAsync(Guid userId, CancellationToken cancellationToken)
    {
        // Estatísticas sempre frescas na tela de desempenho.
        var now = calendar.UtcNow;
        var attempts = await mentor.GetAttemptsAsync(userId, now.AddDays(-MentorRules.RecentDays * 3), cancellationToken);
        var stats = await mentor.GetStatsAsync(userId, cancellationToken);

        var today = calendar.Today;
        var byDay = attempts.GroupBy(a => calendar.GameDate(a.At)).ToDictionary(g => g.Key, g => g.ToList());
        var daily = Enumerable.Range(0, ChartDays)
            .Select(offset => today.AddDays(offset - ChartDays + 1))
            .Select(date => byDay.TryGetValue(date, out var list)
                ? new DailyAttemptsDto(date, list.Count, list.Count(a => a.Passed))
                : new DailyAttemptsDto(date, 0, 0))
            .ToList();

        return new PlayerStatsDto(stats.Select(TopicStatDto.From).ToList(), daily);
    }

    public async Task<TrainingSessionDto> StartAsync(Guid userId, StartTrainingRequest request, CancellationToken cancellationToken)
    {
        var topic = request.Topic!.Value;
        if (!Enum.IsDefined(topic))
        {
            throw AppException.Validation("invalid_topic", "Assunto desconhecido.");
        }

        FreeTrainingCredit? credit = null;
        Difficulty difficulty;
        int count;
        if (request.FreeCreditId is { } creditId)
        {
            credit = (await mentor.GetUnusedCreditsAsync(userId, cancellationToken)).SingleOrDefault(c => c.Id == creditId)
                ?? throw AppException.NotFound("free_training_not_found", "Este treino grátis não existe ou já foi usado.");
            difficulty = credit.Difficulty;
            count = TrainingRules.FreeSessionCount;
        }
        else
        {
            difficulty = request.Difficulty ?? throw AppException.Validation("invalid_difficulty", "Escolha a dificuldade.");
            count = request.Count ?? throw AppException.Validation("invalid_count", "Escolha quantas questões.");
            if (!Enum.IsDefined(difficulty))
            {
                throw AppException.Validation("invalid_difficulty", "Dificuldade desconhecida.");
            }
        }

        var now = calendar.UtcNow;
        var available = await academy.GetProblemIdsAsync(topic, difficulty, cancellationToken);
        var recent = await academy.GetSolvedSinceAsync(userId, now.AddDays(-TrainingRules.RecentDays), cancellationToken);
        var picked = TrainingRules.Pick(available, recent, count, random.NextDouble);
        var price = credit is null ? TrainingRules.Price(difficulty, count) : 0;

        var session = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var created = TrainingSession.Start(userId, topic, difficulty, picked, price, credit is not null, now);
            if (credit is not null)
            {
                // Relido na transação: numa nova tentativa, o rastreamento foi limpo.
                var current = (await mentor.GetUnusedCreditsAsync(userId, ct)).SingleOrDefault(c => c.Id == credit.Id)
                    ?? throw AppException.Conflict("free_training_used", "Este treino grátis já foi usado.");
                current.Use(created.Id, now);
            }
            else
            {
                var profile = await players.GetProfileAsync(userId, ct)
                    ?? throw AppException.NotFound("player_not_found", "Jogador não encontrado.");
                ledger.Add(profile.Post(Currency.Gold, -price, LedgerReason.TrainingPurchase, "TrainingSession", created.Id.ToString(), now));
            }

            academy.Add(created);
            await unitOfWork.SaveChangesAsync(ct);
            return created;
        }, cancellationToken);

        logger.LogInformation("Treino {SessionId} de {UserId}: {Topic} {Difficulty} × {Count}, {Price} de ouro",
            session.Id, userId, topic, difficulty, count, price);
        return await ToDtoAsync(session, cancellationToken);
    }

    public async Task<TrainingSessionDto> GetSessionAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken) =>
        await ToDtoAsync(await LoadAsync(userId, sessionId, cancellationToken), cancellationToken);

    // Voltar no meio do treino: a sessão é abandonada e não conta. Some do histórico, os problemas podem voltar a
    // ser sorteados e as submissões dela saem do desempenho. O ouro pago não volta.
    public async Task AbandonAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken)
    {
        var now = calendar.UtcNow;
        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var session = await LoadAsync(userId, sessionId, ct);
            if (session.IsAbandoned)
            {
                return 0;
            }

            session.Abandon(now);
            var problemIds = session.Items.Select(i => i.TrainingProblemId).ToList();
            await submissions.RemoveTrainingAsync(userId, problemIds, session.StartedAt, ct);
            await RecomputeTopicStatsAsync(userId, now, ct);
            await unitOfWork.SaveChangesAsync(ct);
            return 0;
        }, cancellationToken);

        logger.LogInformation("Treino {SessionId} de {UserId} abandonado", sessionId, userId);
    }

    // As estatísticas por assunto saem das submissões: refeitas sem as do treino abandonado.
    private async Task RecomputeTopicStatsAsync(Guid userId, DateTime now, CancellationToken cancellationToken)
    {
        var samples = await mentor.GetAttemptsAsync(userId, now.AddDays(-MentorRules.RecentDays * 3), cancellationToken);
        var aggregates = MentorRules.Aggregate(samples, now);
        var stats = (await mentor.GetStatsAsync(userId, cancellationToken)).ToDictionary(s => s.Topic);
        foreach (var aggregate in aggregates)
        {
            if (!stats.TryGetValue(aggregate.Topic, out var stat))
            {
                stat = new PlayerTopicStat(userId, aggregate.Topic);
                mentor.Add(stat);
            }

            stat.Apply(aggregate, now);
        }
    }

    public async Task<RunResponse> RunAsync(Guid userId, Guid sessionId, int order, CodeRequest request, CancellationToken cancellationToken)
    {
        var (session, item, problem) = await LoadItemAsync(userId, sessionId, order, request, cancellationToken);
        var now = calendar.UtcNow;
        var startedAt = item.Begin(now);

        var publicTests = problem.Tests.Where(t => !t.Hidden).OrderBy(t => t.Order).ToList();
        var result = await ExecuteAsync(request.Code, problem.FunctionName, publicTests, cancellationToken);
        var tests = Map(publicTests, result);

        submissions.Add(BuildSubmission(userId, problem, SubmissionKind.Run, request.Code, result, tests, now - startedAt, now));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new RunResponse(result.Status == SandboxStatus.CompileError, TestResultMapper.CompileMessage(result),
            tests.Count(t => t.Passed), tests.Count, tests);
    }

    public async Task<TrainingSubmitResponse> SubmitAsync(Guid userId, Guid sessionId, int order, CodeRequest request,
        CancellationToken cancellationToken)
    {
        var (session, item, problem) = await LoadItemAsync(userId, sessionId, order, request, cancellationToken);
        var now = calendar.UtcNow;
        var startedAt = item.Begin(now);

        var allTests = problem.Tests.OrderBy(t => t.Order).ToList();
        var result = await ExecuteAsync(request.Code, problem.FunctionName, allTests, cancellationToken);
        var tests = Map(allTests, result);
        var passed = result.Status == SandboxStatus.Completed && tests.Count > 0 && tests.All(t => t.Passed);

        item.CountAttempt();
        if (passed && session.Solve(order, now))
        {
            await guildActivity.RecordAsync(userId, GuildActivityRecorder.TrainingKey(session.Id, order),
                GuildRules.DifficultyDamage(session.Difficulty), now, cancellationToken);
        }

        submissions.Add(BuildSubmission(userId, problem, SubmissionKind.Submit, request.Code, result, tests, now - startedAt, now));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await guildActivity.NotifyAsync();

        var next = session.Items.Where(i => i.SolvedAt is null).OrderBy(i => i.Order).FirstOrDefault()?.Order;
        var message = result.Status == SandboxStatus.CompileError
            ? TestResultMapper.CompileMessage(result)
            : passed ? "Todos os testes passaram!" : $"{tests.Count(t => !t.Passed)} teste(s) falharam.";

        return new TrainingSubmitResponse(passed, result.Status == SandboxStatus.CompileError, message,
            tests.Count(t => t.Passed), tests.Count, tests, session.IsFinished, next);
    }

    private async Task<(TrainingSession, TrainingSessionItem, TrainingProblem)> LoadItemAsync(Guid userId, Guid sessionId, int order,
        CodeRequest request, CancellationToken cancellationToken)
    {
        if (request.Language != ProgrammingLanguage.JavaScript || !sandbox.SupportedLanguages.Contains(ProgrammingLanguage.JavaScript))
        {
            throw AppException.Validation("language_not_available", "Os treinos da Academia são em JavaScript.");
        }

        var session = await LoadAsync(userId, sessionId, cancellationToken);
        session.EnsureOpen();
        var item = session.Item(order);
        var problem = (await academy.GetProblemsAsync([item.TrainingProblemId], cancellationToken)).Single();
        return (session, item, problem);
    }

    private async Task<TrainingSession> LoadAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken) =>
        await academy.GetSessionAsync(userId, sessionId, cancellationToken)
        ?? throw AppException.NotFound("training_not_found", "Sessão de treino não encontrada.");

    private async Task<TrainingSessionDto> ToDtoAsync(TrainingSession session, CancellationToken cancellationToken)
    {
        var problems = (await academy.GetProblemsAsync(session.Items.Select(i => i.TrainingProblemId), cancellationToken))
            .ToDictionary(p => p.Id);

        var items = session.Items.OrderBy(i => i.Order).Select(i =>
        {
            var p = problems[i.TrainingProblemId];
            return new TrainingItemDto(i.Order, p.Id, p.Title, p.Description,
                p.Examples.Select(ExampleDto.From).ToList(),
                p.Tests.Where(t => !t.Hidden).OrderBy(t => t.Order).Select(t => new PublicTestDto(t.Order, t.InputJson, t.ExpectedJson)).ToList(),
                p.Tests.Count(t => t.Hidden), p.FunctionName, p.StarterCode, i.SolvedAt is not null, i.Attempts, i.StartedAt, p.Hints);
        }).ToList();

        return new TrainingSessionDto(session.Id, session.Topic, TopicNames.Label(session.Topic), session.Difficulty, session.QuestionCount,
            session.FromMentor, session.StartedAt, session.FinishedAt, items, session.AbandonedAt);
    }

    private async Task<SandboxResult> ExecuteAsync(string code, string functionName, IReadOnlyList<TrainingProblemTest> tests,
        CancellationToken cancellationToken)
    {
        var request = new SandboxRequest(ProgrammingLanguage.JavaScript, code, functionName,
            tests.Select(t => new SandboxTest(t.Id, t.InputJson, t.ExpectedJson, Debug: !t.Hidden)).ToList());

        var result = await sandbox.RunAsync(request, cancellationToken);
        if (result.Status == SandboxStatus.Unavailable)
        {
            logger.LogWarning("Sandbox indisponível: {Message}", result.Message);
            throw new AppException(AppErrorKind.Unavailable, "sandbox_unavailable",
                "O avaliador de código está fora do ar no momento. Tente de novo em instantes.");
        }

        return result;
    }

    private static List<TestResultDto> Map(IReadOnlyList<TrainingProblemTest> tests, SandboxResult result) =>
        TestResultMapper.Map(tests.Select(t => new TestCaseInfo(t.Id, t.Order, t.Hidden, t.InputJson, t.ExpectedJson)).ToList(), result);

    private static Submission BuildSubmission(Guid userId, TrainingProblem problem, SubmissionKind kind, string code, SandboxResult result,
        IReadOnlyList<TestResultDto> tests, TimeSpan elapsed, DateTime now) =>
        new(Guid.NewGuid(), userId, null, kind, code, ProgrammingLanguage.JavaScript, tests.Count(t => t.Passed), tests.Count,
            TestResultMapper.FirstError(result, tests), (long)elapsed.TotalMilliseconds, now, topic: problem.Topic, trainingProblemId: problem.Id);

    private static TrainingSessionSummaryDto Summary(TrainingSession s) =>
        new(s.Id, s.Topic, s.Difficulty, s.QuestionCount, s.Items.Count(i => i.SolvedAt is not null), s.FromMentor, s.StartedAt, s.FinishedAt);

    private static int Count(IReadOnlyList<ProblemCount> counts, Topic topic, Difficulty difficulty) =>
        counts.SingleOrDefault(c => c.Topic == topic && c.Difficulty == difficulty)?.Count ?? 0;

}
