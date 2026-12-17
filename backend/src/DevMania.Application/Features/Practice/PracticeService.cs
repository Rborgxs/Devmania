using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;
using Microsoft.Extensions.Logging;

namespace DevMania.Application.Features.Practice;

/// <summary>
/// Casos de uso da Prática (seção 3 e Apêndice A.1): quests do dia, detalhe, início do
/// cronômetro, Rodar/Debug, Verificar (entrega) e dicas pagas. O servidor decide tudo: tempo,
/// resultado dos testes e ouro.
/// </summary>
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
            session?.StartedAt);
    }

    /// <summary>Marca o início da quest (abre o cronômetro do servidor). Chamar de novo não reinicia o tempo.</summary>
    public async Task<StartQuestResponse> StartAsync(Guid userId, int questId, CancellationToken cancellationToken)
    {
        var quest = await LoadQuestAsync(questId, cancellationToken);
        EnsurePlayable(quest);

        var session = await GetOrStartSessionAsync(userId, questId, cancellationToken);
        return new StartQuestResponse(questId, session.StartedAt, calendar.UtcNow);
    }

    /// <summary>Rodar/Debug: só os testes públicos, com logs e valor retornado.</summary>
    public async Task<RunResponse> RunAsync(Guid userId, int questId, CodeRequest request, CancellationToken cancellationToken)
    {
        var quest = await LoadQuestAsync(questId, cancellationToken);
        EnsurePlayable(quest);

        var language = request.Language!.Value;
        var starter = StarterFor(quest, language);
        var session = await GetOrStartSessionAsync(userId, questId, cancellationToken);

        var publicTests = quest.Problem!.Tests.Where(t => !t.Hidden).OrderBy(t => t.Order).ToList();
        var result = await ExecuteAsync(language, request.Code, starter.FunctionName, publicTests, cancellationToken);
        var tests = MapResults(publicTests, result);

        submissions.Add(BuildSubmission(userId, questId, SubmissionKind.Run, request.Code, language, result, tests, session));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new RunResponse(result.Status == SandboxStatus.CompileError, CompileMessage(result),
            tests.Count(t => t.Passed), tests.Count, tests);
    }

    /// <summary>
    /// Verificar: roda todos os testes. Se todos passarem na primeira vez, entrega a quest, paga o
    /// ouro e sorteia o treino grátis (só nas diárias resolvidas rápido), tudo numa transação.
    /// </summary>
    public async Task<SubmitResponse> SubmitAsync(Guid userId, int questId, CodeRequest request, CancellationToken cancellationToken)
    {
        var quest = await LoadQuestAsync(questId, cancellationToken);
        EnsurePlayable(quest);

        var language = request.Language!.Value;
        var starter = StarterFor(quest, language);

        // Sem sessão aberta (o jogador não passou por /start), o tempo não conta como "rápido".
        var existingSession = await progress.GetSessionAsync(userId, questId, cancellationToken);
        var session = existingSession ?? await GetOrStartSessionAsync(userId, questId, cancellationToken);

        var allTests = quest.Problem!.Tests.OrderBy(t => t.Order).ToList();
        var result = await ExecuteAsync(language, request.Code, starter.FunctionName, allTests, cancellationToken);
        var tests = MapResults(allTests, result);
        var passed = result.Status == SandboxStatus.Completed && tests.Count > 0 && tests.All(t => t.Passed);

        var submission = BuildSubmission(userId, questId, SubmissionKind.Submit, request.Code, language, result, tests, session);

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
            logger.LogInformation("Quest {QuestId} concluída por {UserId}: +{Gold} de ouro", questId, userId, reward.Gold);
        }

        return new SubmitResponse(true, false, "Todos os testes passaram!", tests.Count, tests.Count, tests, reward, AlreadyCompleted: reward is null);
    }

    /// <summary>Compra a próxima dica (até 3, na ordem), debitando o ouro no livro-razão.</summary>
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

    /// <summary>Código inicial da linguagem, se o sandbox atual a roda (o local só roda JavaScript).</summary>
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
        IReadOnlyList<QuestProblemTest> tests, CancellationToken cancellationToken)
    {
        var request = new SandboxRequest(language, code, functionName,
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

    /// <summary>Converte o resultado do sandbox, escondendo entrada, esperado e saída dos testes ocultos.</summary>
    private static List<TestResultDto> MapResults(IReadOnlyList<QuestProblemTest> tests, SandboxResult result)
    {
        var byId = result.Tests.ToDictionary(t => t.Id);

        return tests.Select(test =>
        {
            if (result.Status == SandboxStatus.CompileError)
            {
                return new TestResultDto(test.Order, test.Hidden, false, ErrorType.Syntax, "Não rodou: o código tem erro de sintaxe.",
                    0, test.Hidden ? null : test.InputJson, test.Hidden ? null : test.ExpectedJson, null, []);
            }

            var outcome = byId.TryGetValue(test.Id, out var found)
                ? found
                : new SandboxTestResult(test.Id, false, 0, ErrorType.Runtime, "O teste não terminou.", null, []);

            if (test.Hidden)
            {
                var hiddenMessage = outcome.Passed ? null : $"Falhou no teste {test.Order}: {ErrorLabel(outcome.Error)}";
                return new TestResultDto(test.Order, true, outcome.Passed, outcome.Error, hiddenMessage, outcome.TimeMs, null, null, null, []);
            }

            var message = outcome.Passed ? null : $"{ErrorLabel(outcome.Error)}{(outcome.Message is null ? string.Empty : $" {outcome.Message}")}";
            return new TestResultDto(test.Order, false, outcome.Passed, outcome.Error, message, outcome.TimeMs,
                test.InputJson, test.ExpectedJson, outcome.ActualJson, outcome.Logs);
        }).ToList();
    }

    private Submission BuildSubmission(Guid userId, int questId, SubmissionKind kind, string code, ProgrammingLanguage language,
        SandboxResult result, IReadOnlyList<TestResultDto> tests, QuestSession session)
    {
        var error = result.Status == SandboxStatus.CompileError
            ? ErrorType.Syntax
            : tests.FirstOrDefault(t => !t.Passed)?.Error ?? ErrorType.None;

        var now = calendar.UtcNow;
        return new Submission(Guid.NewGuid(), userId, questId, kind, code, language,
            tests.Count(t => t.Passed), tests.Count, error, (long)session.Elapsed(now).TotalMilliseconds, now);
    }

    private static string? CompileMessage(SandboxResult result) =>
        result.Status == SandboxStatus.CompileError ? $"Erro de sintaxe: {result.Message}" : null;

    private static string FailureMessage(IReadOnlyList<TestResultDto> tests)
    {
        var failed = tests.Count(t => !t.Passed);
        return failed == 1 ? "1 teste falhou." : $"{failed} testes falharam.";
    }

    private static string ErrorLabel(ErrorType error) => error switch
    {
        ErrorType.WrongAnswer => "resposta errada.",
        ErrorType.Runtime => "erro durante a execução.",
        ErrorType.Timeout => "tempo esgotado.",
        ErrorType.Syntax => "erro de sintaxe.",
        _ => "falhou."
    };
}
