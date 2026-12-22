using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Fix;
using DevMania.Application.Features.Style;
using DevMania.Domain.Common;
using DevMania.Domain.Duels;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace DevMania.Application.Features.Duels;

public sealed class DuelCoordinator(
    MatchRegistry registry,
    IServiceScopeFactory scopes,
    IDuelNotifier notifier,
    ISandboxClient sandbox,
    IValidationScheduler validationScheduler,
    IRandomSource random,
    GameCalendar calendar,
    ILogger<DuelCoordinator> logger)
{
    // ---------- Criação ----------

    public Task<Guid> CreateRankedMatchAsync(Guid userA, Guid userB, GameMode mode, CancellationToken cancellationToken) =>
        CreateHeadToHeadAsync(userA, userB, mode, MatchKind.Ranked, cancellationToken);

    // Duelo da guilda ou do torneio: mesmas regras, fechamento sem rating.
    public Task<Guid> CreateUnrankedMatchAsync(Guid userA, Guid userB, GameMode mode, MatchKind kind, CancellationToken cancellationToken) =>
        CreateHeadToHeadAsync(userA, userB, mode, kind, cancellationToken);

    private async Task<Guid> CreateHeadToHeadAsync(Guid userA, Guid userB, GameMode mode, MatchKind kind, CancellationToken cancellationToken)
    {
        var now = calendar.UtcNow;
        await using var scope = scopes.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<DuelPersistence>();

        var (a, infoA) = await store.LoadParticipantAsync(userA, mode, cancellationToken);
        var (b, infoB) = await store.LoadParticipantAsync(userB, mode, cancellationToken);
        var match = kind == MatchKind.Ranked
            ? DuelMatch.CreateRanked(Guid.NewGuid(), a, b, mode)
            : DuelMatch.CreateUnranked(Guid.NewGuid(), a, b, mode, kind);
        var recent = await store.GetRecentAsync([userA, userB], mode, cancellationToken);
        var background = match.League.ToString().ToLowerInvariant();

        await store.CreateMatchAsync(match, mode, background, [a, b], now, cancellationToken);

        var live = new LiveMatch(match, mode, background,
            new Dictionary<Guid, DuelPlayerInfo> { [userA] = infoA, [userB] = infoB }, recent.ToHashSet(), null);
        match.AwaitJoin(now);
        registry.Add(live);

        await WithGateAsync(live, () => ProcessAsync(live, match.Begin(), now, cancellationToken));
        logger.LogInformation("Duelo {Kind} {Mode} {MatchId} criado: {UserA} x {UserB} na liga {League}", kind, mode, match.Id, userA, userB, match.League);
        return match.Id;
    }

    public async Task<Guid> CreatePlacementMatchAsync(Guid userId, IReadOnlyList<PlacementChallenge> challenges, CancellationToken cancellationToken)
    {
        var now = calendar.UtcNow;
        await using var scope = scopes.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<DuelPersistence>();

        var (player, info) = await store.LoadParticipantAsync(userId, GameMode.Fit, cancellationToken);
        var (bot, botInfo) = DuelPersistence.Bot();
        var match = DuelMatch.CreatePlacement(Guid.NewGuid(), player, bot);
        var background = League.Madeira.ToString().ToLowerInvariant();

        await store.CreateMatchAsync(match, GameMode.Fit, background, [player, bot], now, cancellationToken);

        var live = new LiveMatch(match, GameMode.Fit, background,
            new Dictionary<Guid, DuelPlayerInfo> { [userId] = info, [bot.UserId] = botInfo },
            new HashSet<int>(), challenges.OrderBy(c => c.Order).Select(c => c.DuelProblemId).ToList());
        match.AwaitJoin(now);
        registry.Add(live);

        await WithGateAsync(live, () => ProcessAsync(live, match.Begin(), now, cancellationToken));
        return match.Id;
    }

    // ---------- Ações dos jogadores ----------

    public async Task<MatchStateDto> JoinAsync(Guid userId, Guid matchId, CancellationToken cancellationToken)
    {
        var live = GetLive(matchId, userId);
        return await WithGateAsync(live, async () =>
        {
            await ProcessAsync(live, live.Match.Reconnect(userId), calendar.UtcNow, cancellationToken);
            return Snapshot(live, userId);
        });
    }

    public async Task SubmitAsync(Guid userId, Guid matchId, string code, CancellationToken cancellationToken)
    {
        var live = GetLive(matchId, userId);
        if (code.Length > Submission.MaxCodeLength)
        {
            throw AppException.Validation("code_too_long", "O código passou do tamanho máximo de 50 mil caracteres.");
        }

        if (live.Mode == GameMode.Fix)
        {
            await SubmitFixAsync(live, userId, code, cancellationToken);
            return;
        }

        if (live.Mode == GameMode.Style)
        {
            await SubmitStyleAsync(live, userId, code, cancellationToken);
            return;
        }

        await WithGateAsync(live, () => ProcessAsync(live, live.Match.Enqueue(userId, code, calendar.UtcNow), calendar.UtcNow, cancellationToken));
        validationScheduler.Schedule(matchId, () => DrainValidationsAsync(matchId, CancellationToken.None));
    }

    public static readonly TimeSpan TestInterval = TimeSpan.FromSeconds(3);

    // Testar: só os testes públicos (no Fix, os do projeto), fora da fila e sem contar para a rodada.
    // O resultado vai só para quem testou; o oponente recebe a contagem (OpponentProgress).
    public async Task<DuelValidationResultDto> TestAsync(Guid userId, Guid matchId, string code, CancellationToken cancellationToken)
    {
        var live = GetLive(matchId, userId);
        if (code.Length > Submission.MaxCodeLength)
        {
            throw AppException.Validation("code_too_long", "O código passou do tamanho máximo de 50 mil caracteres.");
        }

        if (live.Mode == GameMode.Style)
        {
            throw AppException.Validation("test_not_available", "No Style, a prévia ao lado já mostra a sua tela.");
        }

        if (live.Match.IsFinished || live.Match.AwaitingProblem)
        {
            throw AppException.Conflict("round_not_ready", "Espere a rodada começar.");
        }

        var now = calendar.UtcNow;
        var last = live.LastTestAt.GetValueOrDefault(userId);
        if (now - last < TestInterval || !live.LastTestAt.TryUpdate(userId, now, last) && !live.LastTestAt.TryAdd(userId, now))
        {
            throw new AppException(AppErrorKind.TooManyRequests, "test_too_fast", "Calma: um teste a cada 3 segundos.");
        }

        SandboxRequest request;
        List<TestCaseInfo> cases;
        if (live.Mode == GameMode.Fix)
        {
            var challenge = live.CurrentFix ?? throw AppException.Conflict("round_not_ready", "Espere a rodada começar.");
            var files = ParseProjectFiles(code, challenge);
            var tests = challenge.Project.Tests.OrderBy(t => t.Order).ToList();
            request = FixVariantGenerator.BuildRequest(files, tests);
            cases = tests.Select(t => new TestCaseInfo(t.Id, t.Order, true, t.InputJson, t.ExpectedJson)).ToList();
        }
        else
        {
            var problem = live.CurrentProblem ?? throw AppException.Conflict("round_not_ready", "Espere a rodada começar.");
            var tests = problem.Tests.Where(t => !t.Hidden).OrderBy(t => t.Order).ToList();
            request = new SandboxRequest(ProgrammingLanguage.JavaScript, code, problem.FunctionName,
                tests.Select(t => new SandboxTest(t.Id, t.InputJson, t.ExpectedJson, Debug: true)).ToList());
            cases = tests.Select(t => new TestCaseInfo(t.Id, t.Order, false, t.InputJson, t.ExpectedJson)).ToList();
        }

        var result = await sandbox.RunAsync(request, cancellationToken);
        if (result.Status == SandboxStatus.Unavailable)
        {
            throw new AppException(AppErrorKind.Unavailable, "sandbox_unavailable", "O avaliador de código está fora do ar. Tente de novo em instantes.");
        }

        var mapped = TestResultMapper.Map(cases, result);
        var passedCount = mapped.Count(t => t.Passed);
        var allPassed = result.Status == SandboxStatus.Completed && mapped.Count > 0 && passedCount == mapped.Count;
        var message = result.Status == SandboxStatus.CompileError
            ? TestResultMapper.CompileMessage(result)
            : $"{passedCount}/{mapped.Count} testes {(live.Mode == GameMode.Fix ? "do projeto" : "públicos")} passaram. Envie para valer.";

        if (live.Mode == GameMode.Fit)
        {
            await notifier.ToMatchAsync(matchId, DuelEvents.OpponentProgress, new OpponentProgressDto(userId, passedCount, mapped.Count));
        }

        return new DuelValidationResultDto(allPassed, result.Status == SandboxStatus.CompileError, message, passedCount, mapped.Count, mapped);
    }

    public async Task SaveDraftAsync(Guid userId, Guid matchId, string code)
    {
        var live = GetLive(matchId, userId);
        await WithGateAsync(live, async () =>
        {
            live.Match.SaveDraft(userId, code);

            // Style: quem já entregou assiste à tela do adversário enquanto ele termina.
            if (live.Mode == GameMode.Style && live.Match.StyleSubmissionOf(userId) is null)
            {
                var opponent = live.Match.OpponentOf(userId);
                if (live.Match.StyleSubmissionOf(opponent) is not null)
                {
                    await notifier.ToPlayerAsync(opponent, DuelEvents.SpectateSnapshot, new SpectateSnapshotDto(userId, live.Match.Draft(userId)));
                }
            }
        });
    }

    public Task RequestSkipAsync(Guid userId, Guid matchId, CancellationToken cancellationToken) =>
        ActAsync(userId, matchId, m => m.RequestSkip(userId, calendar.UtcNow), cancellationToken);

    public Task AnswerSkipAsync(Guid userId, Guid matchId, bool accept, CancellationToken cancellationToken) =>
        ActAsync(userId, matchId, m => m.AnswerSkip(userId, accept, calendar.UtcNow), cancellationToken);

    public Task ForfeitAsync(Guid userId, Guid matchId, CancellationToken cancellationToken) =>
        ActAsync(userId, matchId, m => m.Forfeit(userId, calendar.UtcNow), cancellationToken);

    public async Task SendChatAsync(Guid userId, Guid matchId, string text, CancellationToken cancellationToken)
    {
        var trimmed = (text ?? string.Empty).Trim();
        if (trimmed.Length == 0 || trimmed.Length > DuelRules.ChatMaxLength)
        {
            throw AppException.Validation("invalid_chat", $"A mensagem deve ter de 1 a {DuelRules.ChatMaxLength} caracteres.");
        }

        var live = GetLive(matchId, userId);
        var message = new ChatMessageDto(userId, live.Info[userId].DisplayName, trimmed, calendar.UtcNow);
        await WithGateAsync(live, async () =>
        {
            live.AddChat(message);
            await notifier.ToMatchAsync(matchId, DuelEvents.ChatMessage, message);
        });
    }

    public async Task ReportAsync(Guid userId, Guid matchId, ReportReason reason, string? comment, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<DuelPersistence>();

        Guid opponent;
        string chatLog;
        if (registry.Get(matchId) is { } live)
        {
            if (!live.Match.IsPlayer(userId))
            {
                throw new AppException(AppErrorKind.Forbidden, "not_in_match", "Você não está nesta partida.");
            }

            opponent = live.Match.OpponentOf(userId);
            if (live.Match.Participant(opponent).IsBot)
            {
                throw AppException.Validation("cannot_report_bot", "Não é possível denunciar o bot de treino.");
            }

            await live.Gate.WaitAsync(cancellationToken);
            try
            {
                chatLog = DuelPersistence.ChatLogJson(live.Chat);
            }
            finally
            {
                live.Gate.Release();
            }
        }
        else
        {
            // Partida encerrada (denúncia pelo pop-up final): o adversário vem do banco.
            var match = await store.GetMatchAsync(matchId, cancellationToken)
                ?? throw AppException.NotFound("match_not_found", "Partida não encontrada.");
            if (match.Players.All(p => p.UserId != userId))
            {
                throw new AppException(AppErrorKind.Forbidden, "not_in_match", "Você não jogou esta partida.");
            }

            opponent = match.Players.FirstOrDefault(p => p.UserId != userId)?.UserId
                ?? throw AppException.Validation("cannot_report_bot", "Não é possível denunciar o bot de treino.");
            chatLog = DuelPersistence.ChatLogJson(registry.FinishedChat(matchId, calendar.UtcNow));
        }

        await store.AddReportAsync(new PlayerReport(Guid.NewGuid(), userId, opponent, matchId, reason, comment, chatLog, calendar.UtcNow), cancellationToken);
        logger.LogInformation("Denúncia de {Reporter} contra {Reported} na partida {MatchId}: {Reason}", userId, opponent, matchId, reason);
    }

    public async Task PlayerDisconnectedAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (registry.ActiveMatchOf(userId) is not { } live)
        {
            return;
        }

        await WithGateAsync(live, () => ProcessAsync(live, live.Match.Disconnect(userId, calendar.UtcNow), calendar.UtcNow, cancellationToken));
    }

    public async Task TickAsync(CancellationToken cancellationToken)
    {
        var now = calendar.UtcNow;
        foreach (var live in registry.All())
        {
            try
            {
                await WithGateAsync(live, () => ProcessAsync(live, live.Match.Tick(now), now, cancellationToken));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Erro no relógio da partida {MatchId}", live.Match.Id);
            }
        }
    }

    // ---------- Validação ----------

    public async Task DrainValidationsAsync(Guid matchId, CancellationToken cancellationToken)
    {
        var live = registry.Get(matchId);
        if (live is null || Interlocked.Exchange(ref live.Draining, 1) == 1)
        {
            return;
        }

        try
        {
            while (true)
            {
                ValidationTicket? ticket = null;
                DuelProblem? problem = null;
                await WithGateAsync(live, async () =>
                {
                    var (next, events) = live.Match.BeginNextValidation();
                    ticket = next;
                    problem = live.CurrentProblem;
                    await ProcessAsync(live, events, calendar.UtcNow, cancellationToken);
                });

                if (ticket is null || problem is null)
                {
                    break;
                }

                await ValidateAsync(live, ticket, problem, cancellationToken);
            }
        }
        finally
        {
            Interlocked.Exchange(ref live.Draining, 0);
        }

        // Um envio que chegou enquanto a rotina terminava é validado agora.
        var waiting = !live.Match.IsFinished && live.Match.Validating is null
                      && live.Match.PlayerOrder.Any(p => live.Match.QueuePosition(p) is > 0);
        if (waiting)
        {
            await DrainValidationsAsync(matchId, cancellationToken);
        }
    }

    private async Task ValidateAsync(LiveMatch live, ValidationTicket ticket, DuelProblem problem, CancellationToken cancellationToken)
    {
        var tests = problem.Tests.OrderBy(t => t.Order).ToList();
        var request = new SandboxRequest(ProgrammingLanguage.JavaScript, ticket.Code, problem.FunctionName,
            tests.Select(t => new SandboxTest(t.Id, t.InputJson, t.ExpectedJson, Debug: !t.Hidden)).ToList());

        SandboxResult result;
        try
        {
            result = await sandbox.RunAsync(request, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Falha no sandbox ao validar a partida {MatchId}", live.Match.Id);
            result = SandboxResult.Unavailable("Falha no sandbox.");
        }

        var mapped = TestResultMapper.Map(tests.Select(t => new TestCaseInfo(t.Id, t.Order, t.Hidden, t.InputJson, t.ExpectedJson)).ToList(), result);
        var passed = result.Status == SandboxStatus.Completed && mapped.Count > 0 && mapped.All(t => t.Passed);
        var message = result.Status switch
        {
            SandboxStatus.Unavailable => "O avaliador de código está fora do ar. Seu envio não contou; tente de novo.",
            SandboxStatus.CompileError => TestResultMapper.CompileMessage(result),
            _ => passed ? "Todos os testes passaram!" : $"{mapped.Count(t => !t.Passed)} de {mapped.Count} testes falharam."
        };

        var now = calendar.UtcNow;
        await notifier.ToPlayerAsync(ticket.PlayerId, DuelEvents.ValidationResult,
            new DuelValidationResultDto(passed, result.Status == SandboxStatus.CompileError, message, mapped.Count(t => t.Passed), mapped.Count, mapped));

        if (result.Status != SandboxStatus.Unavailable)
        {
            // O oponente vê só a contagem dos públicos, como no Testar.
            var publicTests = mapped.Where(t => !t.Hidden).ToList();
            await notifier.ToMatchAsync(live.Match.Id, DuelEvents.OpponentProgress,
                new OpponentProgressDto(ticket.PlayerId, publicTests.Count(t => t.Passed), publicTests.Count));

            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<DuelPersistence>().RecordSubmissionAsync(ticket.PlayerId, live.Match.Id, ticket.Code,
                mapped.Count(t => t.Passed), mapped.Count, TestResultMapper.FirstError(result, mapped),
                (long)(now - live.Match.RoundStartedAt).TotalMilliseconds, now, cancellationToken);
        }

        await WithGateAsync(live, () => ProcessAsync(live, live.Match.CompleteValidation(ticket, passed, now), now, cancellationToken));
    }

    // ---------- Fix ----------

    private async Task SubmitFixAsync(LiveMatch live, Guid userId, string code, CancellationToken cancellationToken)
    {
        ValidationTicket? ticket = null;
        FixChallenge? challenge = null;
        await WithGateAsync(live, async () =>
        {
            challenge = live.CurrentFix ?? throw new DomainException("A rodada ainda está começando.", "round_not_ready");
            ParseProjectFiles(code, challenge);
            var (started, events) = live.Match.StartFixValidation(userId, code, calendar.UtcNow);
            ticket = started;
            await ProcessAsync(live, events, calendar.UtcNow, cancellationToken);
        });

        validationScheduler.Schedule(live.Match.Id, () => ValidateFixAsync(live, ticket!, challenge!, CancellationToken.None));
    }

    private static IReadOnlyDictionary<string, string> ParseProjectFiles(string code, FixChallenge challenge)
    {
        Dictionary<string, string>? files;
        try
        {
            files = JsonSerializer.Deserialize<Dictionary<string, string>>(code);
        }
        catch (JsonException)
        {
            files = null;
        }

        if (files is null || files.Count != challenge.Files.Count || files.Keys.Any(k => !challenge.Files.ContainsKey(k)))
        {
            throw AppException.Validation("invalid_project", "Envie todos os arquivos do projeto, com os mesmos nomes.");
        }

        return files;
    }

    private async Task ValidateFixAsync(LiveMatch live, ValidationTicket ticket, FixChallenge challenge, CancellationToken cancellationToken)
    {
        var files = ParseProjectFiles(ticket.Code, challenge);
        var tests = challenge.Project.Tests.OrderBy(t => t.Order).ToList();

        SandboxResult result;
        try
        {
            result = await sandbox.RunAsync(FixVariantGenerator.BuildRequest(files, tests), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Falha no sandbox ao validar o Fix da partida {MatchId}", live.Match.Id);
            result = SandboxResult.Unavailable("Falha no sandbox.");
        }

        // Os testes do projeto ficam no servidor: o jogador vê só quais passaram, como os ocultos do Fit.
        var completed = result.Status == SandboxStatus.Completed;
        var mapped = TestResultMapper.Map(tests.Select(t => new TestCaseInfo(t.Id, t.Order, true, t.InputJson, t.ExpectedJson)).ToList(), result);
        var passedIds = completed
            ? tests.Where(t => result.Tests.FirstOrDefault(r => r.Id == t.Id) is { Passed: true }).Select(t => t.Id).ToHashSet()
            : [];
        var allPassed = completed && mapped.Count > 0 && mapped.All(t => t.Passed);
        var solved = completed ? FixVariant.CountSolved(challenge.Bugs, passedIds) : 0;
        var total = challenge.Bugs.Count;

        var message = result.Status switch
        {
            SandboxStatus.Unavailable => "O avaliador de código está fora do ar. Seu envio não contou; tente de novo.",
            SandboxStatus.CompileError => TestResultMapper.CompileMessage(result),
            _ when allPassed => "Todos os testes passaram: projeto corrigido!",
            _ => $"{solved} de {total} bugs corrigidos ({passedIds.Count} de {mapped.Count} testes passando)."
        };

        var now = calendar.UtcNow;
        await notifier.ToPlayerAsync(ticket.PlayerId, DuelEvents.ValidationResult,
            new DuelValidationResultDto(allPassed, result.Status == SandboxStatus.CompileError, message, passedIds.Count, mapped.Count, mapped));

        if (result.Status == SandboxStatus.Unavailable)
        {
            // Não conta: devolve a vez sem mudar o progresso.
            await WithGateAsync(live, () => ProcessAsync(live,
                live.Match.CompleteFixValidation(ticket, live.Match.FixSolved(ticket.PlayerId), total, false, now), now, cancellationToken));
            return;
        }

        await using (var scope = scopes.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<DuelPersistence>().RecordSubmissionAsync(ticket.PlayerId, live.Match.Id, ticket.Code,
                passedIds.Count, mapped.Count, TestResultMapper.FirstError(result, mapped),
                (long)(now - live.Match.RoundStartedAt).TotalMilliseconds, now, cancellationToken);
        }

        await WithGateAsync(live, () => ProcessAsync(live, live.Match.CompleteFixValidation(ticket, solved, total, allPassed, now), now, cancellationToken));
    }

    private async Task<FixChallenge> PickFixAsync(LiveMatch live, ProblemNeeded needed, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var fixes = scope.ServiceProvider.GetRequiredService<IFixRepository>();

        var excluded = live.RecentProblemIds.Concat(live.UsedProblemIds).ToHashSet();
        var candidates = await fixes.GetCandidatesAsync(needed.Difficulty, cancellationToken);
        var pick = ProblemPicker.Pick(candidates, live.Match.League, excluded, random)
            ?? throw new AppException(AppErrorKind.Unavailable, "no_fix_projects", "Não há projetos do Fix cadastrados para esta dificuldade.");

        var project = await fixes.GetProjectAsync(pick.ProblemId, cancellationToken)
            ?? throw new InvalidOperationException($"Projeto do Fix {pick.ProblemId} não encontrado.");

        var variantIds = await fixes.GetVariantIdsAsync(project.Id, cancellationToken);
        FixVariant? variant = null;
        if (variantIds.Count > 0)
        {
            var index = Math.Min(variantIds.Count - 1, (int)(random.NextDouble() * variantIds.Count));
            variant = await fixes.GetVariantAsync(variantIds[index], cancellationToken);
        }

        // Estoque vazio (o job ainda não rodou): gera agora, com a partida esperando alguns segundos.
        if (variant is null)
        {
            logger.LogWarning("Sem variante pronta do projeto {ProjectId}; gerando na hora", project.Id);
            variant = await scope.ServiceProvider.GetRequiredService<FixVariantGenerator>().GenerateAsync(project.Id, cancellationToken)
                ?? throw new AppException(AppErrorKind.Unavailable, "fix_variant_failed", "Não foi possível preparar o projeto do Fix. Tente de novo.");
        }

        var bugs = variant.Bugs();
        return new FixChallenge(project, variant, bugs, variant.ApplyTo(project.FileMap()));
    }

    private static FixRoundViewDto FixView(FixChallenge challenge) => new(challenge.Variant.Id, challenge.Project.Title,
        challenge.Project.Description, challenge.Project.Difficulty,
        challenge.Files.Select(f => new FixFileDto(f.Key, f.Value)).ToList(), challenge.Bugs.Count, challenge.Project.Tests.Count);

    // ---------- Style ----------

    private async Task SubmitStyleAsync(LiveMatch live, Guid userId, string html, CancellationToken cancellationToken)
    {
        await WithGateAsync(live, async () =>
        {
            await ProcessAsync(live, live.Match.SubmitStyle(userId, html, calendar.UtcNow), calendar.UtcNow, cancellationToken);

            // A partir de agora o jogador assiste ao adversário: manda já o que ele tem.
            var opponent = live.Match.OpponentOf(userId);
            if (!live.Match.IsFinished && live.Match.StyleSubmissionOf(opponent) is null)
            {
                await notifier.ToPlayerAsync(userId, DuelEvents.SpectateSnapshot, new SpectateSnapshotDto(opponent, live.Match.Draft(opponent)));
            }
        });
    }

    private async Task EvaluateStyleAsync(LiveMatch live, StyleEvaluationNeeded needed, StyleChallenge challenge, CancellationToken cancellationToken)
    {
        var scores = new Dictionary<Guid, int>();
        var template = challenge.Template;
        await using (var scope = scopes.CreateAsyncScope())
        {
            var renderer = scope.ServiceProvider.GetRequiredService<IStyleRenderer>();
            try
            {
                challenge.ReferenceRgba ??= await renderer.DecodePngAsync(template.ReferenceImage!, cancellationToken);
                foreach (var submission in needed.Submissions)
                {
                    var image = await renderer.RenderAsync(submission.Html, template.ViewportWidth, template.ViewportHeight, cancellationToken);
                    scores[submission.PlayerId] = VisualSimilarity.Score(image.Rgba, challenge.ReferenceRgba, template.ViewportWidth, template.ViewportHeight);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Falha ao avaliar o Style da partida {MatchId}", live.Match.Id);
                scores.Clear();
                await notifier.ToMatchAsync(live.Match.Id, DuelEvents.MentorMessage,
                    new { Text = "O avaliador visual falhou. A tela será trocada, com o tempo cheio.", At = calendar.UtcNow });
            }

            // A nota fica registrada como "testes passados" de 100, para as estatísticas.
            var store = scope.ServiceProvider.GetRequiredService<DuelPersistence>();
            var now = calendar.UtcNow;
            foreach (var submission in needed.Submissions.Where(s => scores.ContainsKey(s.PlayerId)))
            {
                await store.RecordSubmissionAsync(submission.PlayerId, live.Match.Id, submission.Html, scores[submission.PlayerId], 100,
                    ErrorType.None, (long)(submission.SubmittedAt - live.Match.RoundStartedAt).TotalMilliseconds, now, cancellationToken);
            }
        }

        var at = calendar.UtcNow;
        await WithGateAsync(live, () => ProcessAsync(live, live.Match.CompleteStyleEvaluation(needed.RoundToken, scores, at), at, cancellationToken));
    }

    private async Task<StyleChallenge> PickStyleAsync(LiveMatch live, ProblemNeeded needed, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var templates = scope.ServiceProvider.GetRequiredService<IStyleTemplateRepository>();

        var excluded = live.RecentProblemIds.Concat(live.UsedProblemIds).ToHashSet();
        var candidates = await templates.GetCandidatesAsync(needed.Difficulty, cancellationToken);
        var pick = ProblemPicker.Pick(candidates, live.Match.League, excluded, random)
            ?? throw new AppException(AppErrorKind.Unavailable, "no_style_templates", "Não há telas do Style cadastradas para esta dificuldade.");

        // Sem imagem ainda (o job não rodou): renderiza agora.
        var template = await scope.ServiceProvider.GetRequiredService<StyleReferenceService>().EnsureRenderedAsync(pick.ProblemId, cancellationToken)
            ?? throw new InvalidOperationException($"Tela do Style {pick.ProblemId} não encontrada.");
        return new StyleChallenge(template);
    }

    private static StyleRoundViewDto StyleView(StyleChallenge challenge) => new(challenge.Template.Id, challenge.Template.Title,
        challenge.Template.Description, challenge.Template.Difficulty, challenge.Template.ViewportWidth, challenge.Template.ViewportHeight,
        $"/api/v1/style-templates/{challenge.Template.Id}/image");

    // ---------- Reinício da API ----------

    public async Task RestoreAsync(CancellationToken cancellationToken)
    {
        var now = calendar.UtcNow;
        await using var scope = scopes.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<DuelPersistence>();
        var pending = await store.GetInProgressAsync(cancellationToken);
        var challenges = await store.GetPlacementChallengesAsync(cancellationToken);

        foreach (var saved in pending)
        {
            try
            {
                var participants = new List<DuelParticipant>();
                var info = new Dictionary<Guid, DuelPlayerInfo>();
                foreach (var player in saved.Players.OrderBy(p => p.Seat))
                {
                    var (participant, playerInfo) = await store.LoadParticipantAsync(player.UserId, saved.Mode, cancellationToken);
                    participants.Add(participant with { Rating = player.RatingBefore });
                    info[player.UserId] = playerInfo;
                }

                IReadOnlyList<int>? placementProblems = null;
                if (saved.Kind == MatchKind.Placement)
                {
                    var (bot, botInfo) = DuelPersistence.Bot();
                    participants.Add(bot);
                    info[bot.UserId] = botInfo;
                    placementProblems = challenges.OrderBy(c => c.Order).Select(c => c.DuelProblemId).ToList();
                }

                var roundsWon = saved.Players.ToDictionary(p => p.UserId, p => p.RoundsWon);
                var match = DuelMatch.Restore(saved.Id, saved.Kind, participants, roundsWon, saved.CurrentRound, now, saved.Mode);
                var recent = await store.GetRecentAsync(saved.Players.Select(p => p.UserId), saved.Mode, cancellationToken);
                var live = new LiveMatch(match, saved.Mode, saved.BackgroundId, info, recent.ToHashSet(), placementProblems);
                live.UsedProblemIds.AddRange(saved.Rounds.Where(r => r.DuelProblemId is not null).Select(r => r.DuelProblemId!.Value));
                registry.Add(live);

                await WithGateAsync(live, () => ProcessAsync(live,
                    [new ProblemNeeded(match.Round, match.DifficultyFor(match.Round), ProblemChangeReason.NewRound)], now, cancellationToken));
                logger.LogInformation("Partida {MatchId} restaurada na rodada {Round}", saved.Id, match.Round);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Não foi possível restaurar a partida {MatchId}", saved.Id);
            }
        }
    }

    // ---------- Eventos ----------

    private async Task ActAsync(Guid userId, Guid matchId, Func<DuelMatch, IReadOnlyList<DuelEvent>> action, CancellationToken cancellationToken)
    {
        var live = GetLive(matchId, userId);
        await WithGateAsync(live, () => ProcessAsync(live, action(live.Match), calendar.UtcNow, cancellationToken));
    }

    private async Task ProcessAsync(LiveMatch live, IEnumerable<DuelEvent> events, DateTime now, CancellationToken cancellationToken)
    {
        var pending = new Queue<DuelEvent>(events);
        var matchId = live.Match.Id;
        var placement = live.Match.Kind == MatchKind.Placement;
        var human = live.Match.PlayerOrder.First(p => !live.Match.Participant(p).IsBot);

        while (pending.TryDequeue(out var e))
        {
            switch (e)
            {
                case ProblemNeeded needed:
                    int challengeId;
                    if (live.Mode == GameMode.Style)
                    {
                        var style = await PickStyleAsync(live, needed, cancellationToken);
                        live.CurrentStyle = style;
                        live.UsedProblemIds.Add(style.Template.Id);
                        challengeId = style.Template.Id;
                    }
                    else if (live.Mode == GameMode.Fix)
                    {
                        var fix = await PickFixAsync(live, needed, cancellationToken);
                        live.CurrentFix = fix;
                        live.UsedProblemIds.Add(fix.Project.Id);
                        challengeId = fix.Variant.Id;
                    }
                    else
                    {
                        var problem = await PickProblemAsync(live, needed, cancellationToken);
                        live.CurrentProblem = problem;
                        live.UsedProblemIds.Add(problem.Id);
                        challengeId = problem.Id;
                    }

                    foreach (var next in live.Match.StartRound(challengeId, now, needed.Reason))
                    {
                        pending.Enqueue(next);
                    }

                    break;

                case RoundStarted started:
                    await WithStoreAsync(s => s.RecordRoundStartedAsync(matchId, live.Mode, started, cancellationToken));
                    await notifier.ToMatchAsync(matchId, DuelEvents.RoundStarted, new RoundStartedDto(started.Round,
                        live.Mode == GameMode.Fit ? ProblemView(live.CurrentProblem!) : null,
                        started.StartedAt, started.Deadline, calendar.UtcNow, started.Reason.ToString(), live.Match.Score(),
                        live.Mode == GameMode.Fix ? FixView(live.CurrentFix!) : null,
                        live.Mode == GameMode.Style ? StyleView(live.CurrentStyle!) : null));
                    if (placement && started.Reason == ProblemChangeReason.NewRound)
                    {
                        await MentorAsync(human, PlacementMentorScript.RoundStarted(started.Round, started.Difficulty));
                    }

                    break;

                case ValidationQueued queued:
                    await notifier.ToMatchAsync(matchId, DuelEvents.ValidationQueued, new { queued.PlayerId, queued.Position });
                    break;

                case ValidationStarted startedValidation:
                    await notifier.ToMatchAsync(matchId, DuelEvents.ValidationStarted, new { startedValidation.PlayerId });
                    break;

                case ValidationFailed failed:
                    await notifier.ToMatchAsync(matchId, DuelEvents.ValidationFinished, new { failed.PlayerId, Passed = false });
                    if (placement)
                    {
                        await MentorAsync(human, PlacementMentorScript.ValidationFailed);
                    }

                    break;

                case StyleSubmitted submitted:
                    await notifier.ToMatchAsync(matchId, DuelEvents.StyleSubmitted, new StyleSubmittedDto(submitted.PlayerId, submitted.At));
                    break;

                case StyleEvaluationNeeded evaluation:
                    var styleChallenge = live.CurrentStyle!;
                    await notifier.ToMatchAsync(matchId, DuelEvents.StyleEvaluating, new { evaluation.Round });
                    // A avaliação volta para a trava ao terminar: só é agendada depois que esta for solta.
                    live.RunAfterGate(() => EvaluateStyleAsync(live, evaluation, styleChallenge, CancellationToken.None));
                    break;

                case StyleScored scored:
                    await notifier.ToMatchAsync(matchId, DuelEvents.StyleScores, new StyleScoresDto(scored.Round, scored.Scores));
                    break;

                case FixProgressChanged progress:
                    await notifier.ToMatchAsync(matchId, DuelEvents.FixProgress, new FixProgressDto(progress.PlayerId, progress.Solved, progress.Total));
                    break;

                case ValidationDiscarded discarded:
                    await notifier.ToPlayerAsync(discarded.PlayerId, DuelEvents.ValidationDiscarded,
                        new { Message = "Seu envio não foi testado: a rodada acabou ou o problema mudou." });
                    break;

                case RoundWon won:
                    await WithStoreAsync(s => s.RecordRoundEndedAsync(live.Match, won.Round, won.WinnerId, now, cancellationToken));
                    await notifier.ToMatchAsync(matchId, DuelEvents.RoundWon, new { won.Round, won.WinnerId, won.Score });
                    if (placement)
                    {
                        await MentorAsync(human, PlacementMentorScript.RoundWon);
                    }

                    break;

                case RoundUnsolved unsolved:
                    await WithStoreAsync(s => s.RecordRoundEndedAsync(live.Match, unsolved.Round, null, now, cancellationToken));
                    await notifier.ToMatchAsync(matchId, DuelEvents.RoundUnsolved, new { unsolved.Round });
                    await MentorAsync(human, PlacementMentorScript.RoundUnsolved);
                    break;

                case BotFinished botFinished:
                    await notifier.ToMatchAsync(matchId, DuelEvents.BotFinished, new { botFinished.Round });
                    await MentorAsync(human, PlacementMentorScript.BotFinished);
                    break;

                case SkipRequested skip:
                    await notifier.ToMatchAsync(matchId, DuelEvents.SkipRequested, new SkipRequestDto(skip.RequestedBy, skip.ExpiresAt));
                    break;

                case SkipAnswered answered:
                    await notifier.ToMatchAsync(matchId, DuelEvents.SkipAnswered, new { answered.RequestedBy, answered.Accepted });
                    break;

                case SkipExpired expired:
                    await notifier.ToMatchAsync(matchId, DuelEvents.SkipExpired, new { expired.RequestedBy });
                    break;

                case PlayerDisconnected disconnected:
                    await notifier.ToMatchAsync(matchId, DuelEvents.OpponentDisconnected, new { disconnected.PlayerId, disconnected.GraceUntil });
                    break;

                case PlayerReconnected reconnected:
                    await notifier.ToMatchAsync(matchId, DuelEvents.OpponentReconnected, new { reconnected.PlayerId });
                    break;

                case MatchFinished finished:
                    await FinishAsync(live, finished.Outcome, now, cancellationToken);
                    break;
            }
        }
    }

    private async Task FinishAsync(LiveMatch live, DuelOutcome outcome, DateTime now, CancellationToken cancellationToken)
    {
        IReadOnlyDictionary<Guid, MatchRewardDto> rewards;
        await using (var scope = scopes.CreateAsyncScope())
        {
            rewards = await scope.ServiceProvider.GetRequiredService<DuelPersistence>().FinalizeAsync(live, outcome, now, cancellationToken);
        }

        foreach (var (userId, reward) in rewards)
        {
            if (reward.Placement is { } placement)
            {
                await MentorAsync(userId, PlacementMentorScript.Finished(placement.Points, placement.League, placement.Division));
            }

            await notifier.ToPlayerAsync(userId, DuelEvents.MatchEnded, reward);
        }

        registry.KeepFinishedChat(live.Match.Id, live.Chat.ToList(), now);
        registry.Remove(live.Match.Id);
        logger.LogInformation("Partida {MatchId} encerrada: {Reason}, vencedor {WinnerId}", live.Match.Id, outcome.Reason, outcome.WinnerId);
    }

    private async Task<DuelProblem> PickProblemAsync(LiveMatch live, ProblemNeeded needed, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<DuelPersistence>();

        int problemId;
        if (live.PlacementProblemIds is { } placement)
        {
            problemId = placement[needed.Round - 1];
        }
        else
        {
            var excluded = live.RecentProblemIds.Concat(live.UsedProblemIds).ToHashSet();
            var candidates = await store.GetCandidatesAsync(needed.Difficulty, cancellationToken);
            var pick = ProblemPicker.Pick(candidates, live.Match.League, excluded, random)
                ?? throw new AppException(AppErrorKind.Unavailable, "no_duel_problems",
                    "Não há problemas de duelo cadastrados para esta dificuldade.");

            if (pick.Source != ProblemPickSource.SameLeague)
            {
                logger.LogWarning("Faltou problema {Difficulty} inédito na liga {League}; usado {Source} (problema {ProblemId})",
                    needed.Difficulty, live.Match.League, pick.Source, pick.ProblemId);
            }

            problemId = pick.ProblemId;
        }

        return await store.GetProblemAsync(problemId, cancellationToken)
            ?? throw new InvalidOperationException($"Problema de duelo {problemId} não encontrado.");
    }

    private async Task WithStoreAsync(Func<DuelPersistence, Task> action)
    {
        await using var scope = scopes.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<DuelPersistence>());
    }

    private Task MentorAsync(Guid userId, string text) =>
        notifier.ToPlayerAsync(userId, DuelEvents.MentorMessage, new { Text = text, At = calendar.UtcNow });

    private LiveMatch GetLive(Guid matchId, Guid userId)
    {
        var live = registry.Get(matchId)
            ?? throw AppException.NotFound("match_not_found", "Partida não encontrada ou já encerrada.");
        if (!live.Match.IsPlayer(userId))
        {
            throw new AppException(AppErrorKind.Forbidden, "not_in_match", "Você não está nesta partida.");
        }

        return live;
    }

    private async Task WithGateAsync(LiveMatch live, Func<Task> action)
    {
        IReadOnlyList<Func<Task>> deferred;
        await live.Gate.WaitAsync();
        try
        {
            await action();
        }
        finally
        {
            deferred = live.TakeAfterGate();
            live.Gate.Release();
        }

        ScheduleDeferred(live, deferred);
    }

    private async Task<T> WithGateAsync<T>(LiveMatch live, Func<Task<T>> action)
    {
        IReadOnlyList<Func<Task>> deferred;
        T result;
        await live.Gate.WaitAsync();
        try
        {
            result = await action();
        }
        finally
        {
            deferred = live.TakeAfterGate();
            live.Gate.Release();
        }

        ScheduleDeferred(live, deferred);
        return result;
    }

    private void ScheduleDeferred(LiveMatch live, IReadOnlyList<Func<Task>> deferred)
    {
        foreach (var work in deferred)
        {
            validationScheduler.Schedule(live.Match.Id, work);
        }
    }

    public MatchStateDto Snapshot(LiveMatch live, Guid you)
    {
        var match = live.Match;
        var players = match.PlayerOrder.Select(id =>
        {
            var participant = match.Participant(id);
            var info = live.Info[id];
            return new DuelPlayerDto(id, info.DisplayName, info.AvatarUrl, participant.IsBot, match.IsConnected(id), match.RoundsWon(id),
                DuelRules.MaxSkipsPerPlayer - match.SkipsUsed(id), match.QueuePosition(id), match.FixSolved(id),
                match.StyleSubmissionOf(id) is not null, info.Skin, info.League, info.Division, info.VisibleRating);
        }).ToList();

        return new MatchStateDto(match.Id, match.Kind, match.League, live.BackgroundId, you, match.Round, DuelRules.MaxRounds, players,
            live.Mode != GameMode.Fit || live.CurrentProblem is null ? null : ProblemView(live.CurrentProblem),
            match.AwaitingProblem ? null : match.RoundStartedAt,
            match.AwaitingProblem ? null : match.RoundDeadline,
            calendar.UtcNow,
            match.SkipRequestedBy is { } by ? new SkipRequestDto(by, match.SkipExpiresAt!.Value) : null,
            match.Draft(you),
            live.Chat.ToList(),
            match.IsFinished,
            live.Mode,
            live.Mode == GameMode.Fix && live.CurrentFix is not null ? FixView(live.CurrentFix) : null,
            live.Mode == GameMode.Style && live.CurrentStyle is not null ? StyleView(live.CurrentStyle) : null,
            live.Mode == GameMode.Style && match.StyleSubmissionOf(you) is not null && !match.Participant(match.OpponentOf(you)).IsBot
                ? match.Draft(match.OpponentOf(you))
                : null);
    }

    private static DuelProblemViewDto ProblemView(DuelProblem problem) => new(problem.Id, problem.Title, problem.Description,
        problem.FunctionName, problem.StarterCode, problem.Examples.Select(ExampleDto.From).ToList(), problem.Difficulty, problem.Tests.Count);
}

public static class DuelEvents
{
    public const string RoundStarted = nameof(RoundStarted);
    public const string ValidationQueued = nameof(ValidationQueued);
    public const string ValidationStarted = nameof(ValidationStarted);
    public const string ValidationResult = nameof(ValidationResult);
    public const string ValidationFinished = nameof(ValidationFinished);
    public const string ValidationDiscarded = nameof(ValidationDiscarded);
    public const string FixProgress = nameof(FixProgress);
    public const string OpponentProgress = nameof(OpponentProgress);
    public const string StyleSubmitted = nameof(StyleSubmitted);
    public const string StyleEvaluating = nameof(StyleEvaluating);
    public const string StyleScores = nameof(StyleScores);
    public const string SpectateSnapshot = nameof(SpectateSnapshot);
    public const string RoundWon = nameof(RoundWon);
    public const string RoundUnsolved = nameof(RoundUnsolved);
    public const string BotFinished = nameof(BotFinished);
    public const string SkipRequested = nameof(SkipRequested);
    public const string SkipAnswered = nameof(SkipAnswered);
    public const string SkipExpired = nameof(SkipExpired);
    public const string OpponentDisconnected = nameof(OpponentDisconnected);
    public const string OpponentReconnected = nameof(OpponentReconnected);
    public const string ChatMessage = nameof(ChatMessage);
    public const string MentorMessage = nameof(MentorMessage);
    public const string MatchEnded = nameof(MatchEnded);
}
