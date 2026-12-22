using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Guilds;
using DevMania.Application.Features.Social;
using DevMania.Application.Features.Solutions;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Guilds;
using DevMania.Domain.Mentor;
using DevMania.Domain.Rules;
using Microsoft.Extensions.Logging;

namespace DevMania.Application.Features.Practice;

public sealed class PracticeService(
    QuestScheduler scheduler,
    IQuestRepository quests,
    IQuestProgressRepository progress,
    ISubmissionRepository submissions,
    IPlayerRepository players,
    ILedgerRepository ledger,
    ISandboxClient sandbox,
    IUnitOfWork unitOfWork,
    IRandomSource random,
    GameCalendar calendar,
    StreakService streaks,
    IMentorRepository mentor,
    GuildActivityRecorder guildActivity,
    SolutionRecorder solutionRecorder,
    ILogger<PracticeService> logger)
{
    public async Task<TodayResponse> GetTodayAsync(Guid userId, CancellationToken cancellationToken)
    {
        var today = calendar.Today;
        var todays = await scheduler.EnsureQuestsForAsync(today, cancellationToken);

        var weekStart = GameCalendar.WeekStart(today);
        var weeklies = await quests.GetWeeklyBetweenAsync(weekStart, today, cancellationToken);

        var questIds = todays.Select(q => q.Id).Concat(weeklies.Select(q => q.Id)).Distinct().ToList();
        var completed = (await progress.GetCompletionsAsync(userId, questIds, cancellationToken))
            .Select(c => c.QuestId)
            .ToHashSet();

        var daily = todays
            .Where(q => q.Kind == QuestKind.Daily)
            .OrderBy(q => q.Slot)
            .Select(q => Summary(q, completed.Contains(q.Id)))
            .ToList();

        var weeklyToday = todays.FirstOrDefault(q => q.Kind == QuestKind.Weekly);

        var week = Enumerable.Range(0, 7).Select(offset =>
        {
            var date = weekStart.AddDays(offset);
            var level = PracticeRewards.WeeklyLevel(date.DayOfWeek);
            var quest = weeklies.FirstOrDefault(q => q.Date == date);
            var status = quest is not null && completed.Contains(quest.Id) ? WeekDayStatus.Completed
                : date == today && quest is not null ? WeekDayStatus.Available
                : date < today ? WeekDayStatus.Missed
                : WeekDayStatus.Upcoming;

            // Dias futuros não revelam o problema.
            return new WeekDayDto(date, date.DayOfWeek, level, PracticeRewards.WeeklyGold(level),
                date <= today ? quest?.Id : null, date <= today ? quest?.Problem?.Title : null, status);
        }).ToList();

        return new TodayResponse(today, daily,
            weeklyToday is null ? null : Summary(weeklyToday, completed.Contains(weeklyToday.Id)), week);
    }

    public async Task<QuestDetailResponse> GetQuestAsync(Guid userId, int questId, CancellationToken cancellationToken)
    {
        var quest = await LoadQuestAsync(questId, cancellationToken);
        var problem = quest.Problem!;

        var unlocked = (await progress.GetHintUnlocksAsync(userId, questId, cancellationToken)).Select(u => u.HintOrder).ToHashSet();
        var completion = await progress.GetCompletionAsync(userId, questId, cancellationToken);
        var session = await progress.GetSessionAsync(userId, questId, cancellationToken);
        var price = quest.HintPrice();
        var (likes, likedByMe) = await progress.GetLikesAsync(userId, problem.Id, cancellationToken);
        var now = calendar.UtcNow;

        // Resolvida, o cronômetro mostra o tempo final salvo.
        var elapsedMs = completion?.DurationMs ?? (long)(session?.Elapsed(now).TotalMilliseconds ?? 0);

        return new QuestDetailResponse(
            quest.Id,
            quest.Kind,
            quest.Date,
            quest.Difficulty,
            quest.DayLevel,
            problem.Title,
            problem.Description,
            problem.Rules,
            problem.Restrictions,
            problem.Examples.Select(ExampleDto.From).ToList(),
            problem.Tests.Where(t => !t.Hidden).OrderBy(t => t.Order).Select(t => new PublicTestDto(t.Order, t.InputJson, t.ExpectedJson)).ToList(),
            problem.Tests.Count(t => t.Hidden),
            problem.Starters
                .Where(s => sandbox.SupportedLanguages.Contains(s.Language))
                .OrderBy(s => s.Language)
                .Select(s => new StarterDto(s.Language, s.FunctionName, s.StarterCode))
                .ToList(),
            problem.Hints.OrderBy(h => h.Order)
                .Select(h => new HintDto(h.Order, price, unlocked.Contains(h.Order), unlocked.Contains(h.Order) ? h.Text : null))
                .ToList(),
            quest.GoldReward(),
            quest.IsPlayableOn(calendar.Today),
            completion is not null,
            session?.StartedAt,
            elapsedMs,
            completion is null && session?.Running == true,
            completion?.DurationMs,
            likes,
            likedByMe,
            problem.Files.OrderBy(f => !f.Editable).ThenBy(f => f.Path, StringComparer.Ordinal)
                .Select(f => new QuestFileDto(f.Path, f.Content, f.Editable)).ToList());
    }

    public async Task<StartQuestResponse> StartAsync(Guid userId, int questId, CancellationToken cancellationToken)
    {
        var quest = await LoadQuestAsync(questId, cancellationToken);
        EnsurePlayable(quest);

        var session = await GetOrStartSessionAsync(userId, questId, cancellationToken);
        var completion = await progress.GetCompletionAsync(userId, questId, cancellationToken);
        var now = calendar.UtcNow;

        // Um cronômetro por vez: abrir esta quest congela as outras, e voltar continua de onde parou.
        foreach (var other in await progress.GetRunningSessionsAsync(userId, cancellationToken))
        {
            if (other.QuestId != questId)
            {
                other.Pause(now);
            }
        }

        if (completion is null)
        {
            session.Resume(now);
        }
        else
        {
            session.Pause(now);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        var elapsed = completion?.DurationMs ?? (long)session.Elapsed(now).TotalMilliseconds;
        return new StartQuestResponse(questId, session.StartedAt, now, elapsed, session.Running);
    }

    // Sair da tela da quest sem resolver congela o cronômetro.
    public async Task PauseAsync(Guid userId, int questId, CancellationToken cancellationToken)
    {
        if (await progress.GetSessionAsync(userId, questId, cancellationToken) is { } session)
        {
            session.Pause(calendar.UtcNow);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<QuestLikeResponse> ToggleLikeAsync(Guid userId, int questId, CancellationToken cancellationToken)
    {
        var quest = await LoadQuestAsync(questId, cancellationToken);
        var problemId = quest.QuestProblemId;
        if (await progress.GetLikeAsync(userId, problemId, cancellationToken) is { } like)
        {
            progress.Remove(like);
        }
        else
        {
            progress.Add(new QuestProblemLike(userId, problemId, calendar.UtcNow));
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            // Dois cliques ao mesmo tempo: vale o que já está gravado.
            unitOfWork.ClearTracking();
        }

        var (likes, liked) = await progress.GetLikesAsync(userId, problemId, cancellationToken);
        return new QuestLikeResponse(likes, liked);
    }

    public async Task<RunResponse> RunAsync(Guid userId, int questId, CodeRequest request, CancellationToken cancellationToken)
    {
        var quest = await LoadQuestAsync(questId, cancellationToken);
        EnsurePlayable(quest);

        var language = request.Language!.Value;
        var starter = StarterFor(quest, language);
        var session = await GetOrStartSessionAsync(userId, questId, cancellationToken);

        var files = ProjectFiles(quest.Problem!, request);
        var publicTests = quest.Problem!.Tests.Where(t => !t.Hidden).OrderBy(t => t.Order).ToList();
        var result = await ExecuteAsync(language, request.Code, starter.FunctionName, publicTests, files, cancellationToken);
        var tests = MapResults(publicTests, result);

        submissions.Add(BuildSubmission(userId, quest, SubmissionKind.Run, SubmittedCode(quest.Problem!, request), language, result, tests, session));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new RunResponse(result.Status == SandboxStatus.CompileError, CompileMessage(result),
            tests.Count(t => t.Passed), tests.Count, tests);
    }

    public async Task<SubmitResponse> SubmitAsync(Guid userId, int questId, CodeRequest request, CancellationToken cancellationToken)
    {
        var quest = await LoadQuestAsync(questId, cancellationToken);
        EnsurePlayable(quest);

        var language = request.Language!.Value;
        var starter = StarterFor(quest, language);

        // Sem sessão aberta (o jogador não passou por /start), o tempo não conta como "rápido".
        var existingSession = await progress.GetSessionAsync(userId, questId, cancellationToken);
        var session = existingSession ?? await GetOrStartSessionAsync(userId, questId, cancellationToken);

        var files = ProjectFiles(quest.Problem!, request);
        var allTests = quest.Problem!.Tests.OrderBy(t => t.Order).ToList();
        var result = await ExecuteAsync(language, request.Code, starter.FunctionName, allTests, files, cancellationToken);
        var tests = MapResults(allTests, result);
        var passed = result.Status == SandboxStatus.Completed && tests.Count > 0 && tests.All(t => t.Passed);

        var submission = BuildSubmission(userId, quest, SubmissionKind.Submit, SubmittedCode(quest.Problem!, request), language, result, tests, session);

        if (!passed)
        {
            submissions.Add(submission);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new SubmitResponse(false, result.Status == SandboxStatus.CompileError, CompileMessage(result) ?? FailureMessage(tests),
                tests.Count(t => t.Passed), tests.Count, tests, null, AlreadyCompleted: false);
        }

        RewardDto? reward;
        try
        {
            reward = await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                submissions.Add(submission);

                if (await progress.GetCompletionAsync(userId, questId, ct) is not null)
                {
                    await unitOfWork.SaveChangesAsync(ct);
                    return null;
                }

                var profile = await players.GetProfileAsync(userId, ct)
                    ?? throw AppException.NotFound("player_not_found", "Jogador não encontrado.");
                var unlocks = await progress.GetHintUnlocksAsync(userId, questId, ct);

                var now = calendar.UtcNow;
                var duration = session.Elapsed(now);
                var gold = quest.GoldReward();
                ledger.Add(profile.Post(Currency.Gold, gold, LedgerReason.QuestReward, "Quest", questId.ToString(), now));

                var freeTraining = existingSession is not null
                    && PracticeRewards.GrantsFreeTraining(quest.Kind, quest.Difficulty, duration, random.NextDouble());

                progress.Add(new QuestCompletion(userId, questId, now, (long)duration.TotalMilliseconds, unlocks.Count, gold, freeTraining));

                // Resolvida: o tempo final fica salvo e o cronômetro para.
                session.Pause(now);
                if (freeTraining)
                {
                    mentor.Add(new FreeTrainingCredit(userId, questId, quest.Difficulty!.Value, now));
                }

                await streaks.RecordActivityAsync(userId, ct);
                await guildActivity.RecordAsync(userId, GuildActivityRecorder.QuestKey(questId),
                    GuildRules.QuestDamage(quest.Kind, quest.Difficulty, quest.DayLevel), now, ct);
                await unitOfWork.SaveChangesAsync(ct);

                return new RewardDto(gold, profile.GoldBalance, (long)duration.TotalSeconds, unlocks.Count,
                    unlocks.Sum(u => u.PricePaid), freeTraining);
            }, cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            // Duas entregas simultâneas: a outra já registrou a conclusão e pagou.
            unitOfWork.ClearTracking();
            reward = null;
        }

        if (reward is not null)
        {
            await guildActivity.NotifyAsync();
            logger.LogInformation("Quest {QuestId} concluída por {UserId}: +{Gold} de ouro", questId, userId, reward.Gold);
        }

        // O pop-up mostra o tempo final mesmo quando a quest já tinha sido resolvida (sem ouro).
        var completion = await progress.GetCompletionAsync(userId, questId, cancellationToken);
        var finalSeconds = reward?.DurationSeconds ?? completion?.DurationMs / 1000;

        // A solução que passou entra na lista pública da quest (a mais recente por linguagem).
        await solutionRecorder.RecordAsync(userId, questId, quest.Problem!, language, SubmittedCode(quest.Problem!, request),
            completion?.DurationMs ?? 0, cancellationToken);
        return new SubmitResponse(true, false, "Todos os testes passaram!", tests.Count, tests.Count, tests, reward,
            AlreadyCompleted: reward is null, FinalDurationSeconds: finalSeconds, FirstCompletion: reward is not null);
    }

    public async Task<UnlockHintResponse> UnlockHintAsync(Guid userId, int questId, int order, CancellationToken cancellationToken)
    {
        var quest = await LoadQuestAsync(questId, cancellationToken);
        EnsurePlayable(quest);

        var hint = quest.Problem!.Hints.SingleOrDefault(h => h.Order == order)
            ?? throw AppException.NotFound("hint_not_found", "Dica não encontrada.");

        if (await progress.GetCompletionAsync(userId, questId, cancellationToken) is not null)
        {
            throw AppException.Conflict("quest_completed", "Esta quest já foi resolvida: as dicas não estão mais disponíveis.");
        }

        var price = quest.HintPrice();

        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var profile = await players.GetProfileAsync(userId, ct)
                ?? throw AppException.NotFound("player_not_found", "Jogador não encontrado.");
            var unlocks = await progress.GetHintUnlocksAsync(userId, questId, ct);

            // Pedir de novo uma dica já comprada não cobra outra vez.
            if (unlocks.Any(u => u.HintOrder == order))
            {
                return new UnlockHintResponse(order, hint.Text, 0, profile.GoldBalance);
            }

            var next = unlocks.Count + 1;
            if (order != next)
            {
                throw AppException.Validation("hint_out_of_order", $"Abra as dicas na ordem: a próxima é a dica {next}.");
            }

            var now = calendar.UtcNow;
            ledger.Add(profile.Post(Currency.Gold, -price, LedgerReason.HintPurchase, "QuestHint", $"{questId}:{order}", now));
            progress.Add(new QuestHintUnlock(userId, questId, order, price, now));
            await unitOfWork.SaveChangesAsync(ct);

            return new UnlockHintResponse(order, hint.Text, price, profile.GoldBalance);
        }, cancellationToken);
    }

    private static QuestSummaryDto Summary(Quest quest, bool completed)
    {
        var example = quest.Problem?.Examples.FirstOrDefault();
        return new QuestSummaryDto(
            quest.Id, quest.Kind, quest.Difficulty, quest.DayLevel,
            quest.Problem?.Title ?? string.Empty, quest.Problem?.Description ?? string.Empty,
            example is null ? null : ExampleDto.From(example),
            quest.GoldReward(), quest.HintPrice(), completed);
    }

    private async Task<Quest> LoadQuestAsync(int questId, CancellationToken cancellationToken) =>
        await quests.GetWithProblemAsync(questId, cancellationToken)
        ?? throw AppException.NotFound("quest_not_found", "Quest não encontrada.");

    private QuestProblemStarter StarterFor(Quest quest, ProgrammingLanguage language)
    {
        if (!sandbox.SupportedLanguages.Contains(language))
        {
            throw AppException.Validation("language_not_available",
                "Esta linguagem ainda não está disponível no avaliador de código. Use uma das linguagens oferecidas na tela.");
        }

        return quest.Problem!.StarterFor(language);
    }

    private void EnsurePlayable(Quest quest)
    {
        if (quest.IsPlayableOn(calendar.Today))
        {
            return;
        }

        var message = quest.Kind == QuestKind.Weekly
            ? "O desafio semanal só pode ser resolvido no dia dele."
            : "Esta quest não está mais disponível: as quests diárias valem só no dia delas.";
        throw AppException.Conflict("quest_not_available", message);
    }

    private async Task<QuestSession> GetOrStartSessionAsync(Guid userId, int questId, CancellationToken cancellationToken)
    {
        var session = await progress.GetSessionAsync(userId, questId, cancellationToken);
        if (session is not null)
        {
            return session;
        }

        session = new QuestSession(userId, questId, calendar.UtcNow);
        progress.Add(session);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return session;
        }
        catch (UniqueConstraintViolationException)
        {
            // Duas aberturas simultâneas: vale a que gravou primeiro.
            unitOfWork.ClearTracking();
            return await progress.GetSessionAsync(userId, questId, cancellationToken)
                ?? throw new InvalidOperationException("Sessão da quest não encontrada após conflito.");
        }
    }

    private async Task<SandboxResult> ExecuteAsync(ProgrammingLanguage language, string code, string functionName,
        IReadOnlyList<QuestProblemTest> tests, IReadOnlyDictionary<string, string>? files, CancellationToken cancellationToken)
    {
        // Desafio em projeto: os arquivos vão juntos e cada teste chama a função do seu módulo (modo projeto do harness).
        var request = files is null
            ? new SandboxRequest(language, code, functionName,
                tests.Select(t => new SandboxTest(t.Id, t.InputJson, t.ExpectedJson, Debug: !t.Hidden)).ToList())
            : new SandboxRequest(ProgrammingLanguage.JavaScript, string.Empty, functionName,
                tests.Select(t => new SandboxTest(t.Id, t.InputJson, t.ExpectedJson, !t.Hidden, t.Module, functionName)).ToList(), files);

        var result = await sandbox.RunAsync(request, cancellationToken);
        if (result.Status == SandboxStatus.Unavailable)
        {
            logger.LogWarning("Sandbox indisponível: {Message}", result.Message);
            throw new AppException(AppErrorKind.Unavailable, "sandbox_unavailable",
                "O avaliador de código está fora do ar no momento. Tente de novo em instantes.");
        }

        return result;
    }

    // Os arquivos do projeto: os editáveis vêm do jogador (ou o original, se não vier); os outros, sempre do servidor.
    private static IReadOnlyDictionary<string, string>? ProjectFiles(QuestProblem problem, CodeRequest request)
    {
        if (!problem.IsProject)
        {
            if (string.IsNullOrWhiteSpace(request.Code))
            {
                throw AppException.Validation("code_required", "Envie o código.");
            }

            return null;
        }

        if (request.Language != ProgrammingLanguage.JavaScript)
        {
            throw AppException.Validation("language_not_available", "Este desafio é um projeto em JavaScript.");
        }

        var sent = request.Files ?? [];
        if (sent.Values.Sum(c => (long)(c?.Length ?? 0)) > Submission.MaxCodeLength)
        {
            throw AppException.Validation("code_too_long", "Os arquivos passaram do tamanho máximo de 50 mil caracteres.");
        }

        return problem.Files.ToDictionary(f => f.Path,
            f => f.Editable && sent.TryGetValue(f.Path, out var content) && content is not null ? content : f.Content);
    }

    private static string SubmittedCode(QuestProblem problem, CodeRequest request) => problem.IsProject
        ? System.Text.Json.JsonSerializer.Serialize(problem.Files.Where(f => f.Editable)
            .ToDictionary(f => f.Path, f => request.Files?.GetValueOrDefault(f.Path) ?? f.Content))
        : request.Code;

    private static List<TestResultDto> MapResults(IReadOnlyList<QuestProblemTest> tests, SandboxResult result) =>
        TestResultMapper.Map(tests.Select(t => new TestCaseInfo(t.Id, t.Order, t.Hidden, t.InputJson, t.ExpectedJson)).ToList(), result);

    private Submission BuildSubmission(Guid userId, Quest quest, SubmissionKind kind, string code, ProgrammingLanguage language,
        SandboxResult result, IReadOnlyList<TestResultDto> tests, QuestSession session)
    {
        var now = calendar.UtcNow;
        return new Submission(Guid.NewGuid(), userId, quest.Id, kind, code, language,
            tests.Count(t => t.Passed), tests.Count, TestResultMapper.FirstError(result, tests), (long)session.Elapsed(now).TotalMilliseconds, now,
            topic: quest.Problem!.Topic);
    }

    private static string? CompileMessage(SandboxResult result) => TestResultMapper.CompileMessage(result);

    private static string FailureMessage(IReadOnlyList<TestResultDto> tests)
    {
        var failed = tests.Count(t => !t.Passed);
        return failed == 1 ? "1 teste falhou." : $"{failed} testes falharam.";
    }
}
