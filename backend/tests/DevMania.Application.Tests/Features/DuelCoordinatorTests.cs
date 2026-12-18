using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Duels;
using DevMania.Domain.Common;
using DevMania.Domain.Enums;

namespace DevMania.Application.Tests.Features;

public class DuelCoordinatorTests
{
    private readonly DuelTestBed bed = new();

    // ---------- Partida completa ----------

    [Fact]
    public async Task FullMatch_FromQueueToRewards()
    {
        var (a, b, matchId) = await bed.StartRankedAsync();

        var found = bed.Notifier.Payloads<MatchFoundDto>(MatchmakingService.MatchFoundEvent).ToList();
        Assert.Equal(2, found.Count);
        Assert.All(found, f => Assert.Equal(matchId, f.MatchId));

        var state = await bed.Coordinator.JoinAsync(a, matchId, CancellationToken.None);
        Assert.Equal(1, state.Round);
        Assert.Equal(League.Madeira, state.League); // média 500
        Assert.Equal(Difficulty.Easy, state.Problem!.Difficulty);
        Assert.Equal(bed.Now.AddMinutes(10), state.RoundDeadline);

        await bed.SubmitAsync(a, matchId, passes: true);
        Assert.Contains(bed.Notifier.ToPlayer<DuelValidationResultDto>(a, DuelEvents.ValidationResult), r => r.Passed);
        Assert.Equal(1, bed.Notifier.Count(DuelEvents.RoundWon));

        await bed.SubmitAsync(a, matchId, passes: true);

        var rewardA = bed.Notifier.ToPlayer<MatchRewardDto>(a, DuelEvents.MatchEnded).Single();
        var rewardB = bed.Notifier.ToPlayer<MatchRewardDto>(b, DuelEvents.MatchEnded).Single();
        Assert.Equal((DuelResult.Victory, 30, 80), (rewardA.Result, rewardA.Gold, rewardA.GoldBalance));
        Assert.Equal((DuelResult.Defeat, 10, 60), (rewardB.Result, rewardB.Gold, rewardB.GoldBalance));
        Assert.False(rewardA.RatingVisible); // Pedra: rating oculto na base

        // Bits da semana: vitória por 2 a 0 no Fit = 125; derrota sem rodada = 0, mas a partida conta.
        Assert.Equal((125m, true), (rewardA.Bits, rewardA.BitsCounted));
        Assert.Equal((0m, true), (rewardB.Bits, rewardB.BitsCounted));
        Assert.Equal(2, bed.Leagues.Members.Count);
        Assert.All(bed.Leagues.Members, m => Assert.Equal(1, m.MatchesPlayed));

        // Primeira partida ranqueada do modo: K = 100, então ±50 com ratings iguais.
        Assert.Equal(550, bed.FitRating(a));
        Assert.Equal(450, bed.FitRating(b));

        var saved = bed.Matches.Matches.Single();
        Assert.Equal(MatchStatus.Finished, saved.Status);
        Assert.Equal(a, saved.WinnerId);
        Assert.Equal(2, saved.Rounds.Count);
        Assert.Equal((50, 30), (saved.Players.Single(p => p.UserId == a).RatingDelta, saved.Players.Single(p => p.UserId == a).GoldEarned));
        Assert.Equal(125m, saved.Players.Single(p => p.UserId == a).BitsEarned);
        Assert.Null(bed.Registry.Get(matchId));

        Assert.Equal(2, bed.Ledger.Entries.Count(e => e.Reason == LedgerReason.DuelReward));
        Assert.Equal(2, bed.Submissions.All.Count(s => s.Kind == SubmissionKind.Duel && s.MatchId == matchId));
        Assert.Equal(2, bed.Recent.All.Count(r => r.UserId == a)); // os 2 problemas vistos
    }

    [Fact]
    public async Task FullMatch_TwoToOne_ThirdRoundIsMedium()
    {
        var (a, b, matchId) = await bed.StartRankedAsync();
        await bed.SubmitAsync(a, matchId, true);
        await bed.SubmitAsync(b, matchId, true);

        var state = await bed.Coordinator.JoinAsync(b, matchId, CancellationToken.None);
        Assert.Equal(3, state.Round);
        Assert.Equal(Difficulty.Medium, state.Problem!.Difficulty); // Madeira: F, F, M

        await bed.SubmitAsync(b, matchId, true);
        Assert.Equal(DuelResult.Victory, bed.Notifier.ToPlayer<MatchRewardDto>(b, DuelEvents.MatchEnded).Single().Result);
    }

    // ---------- Fila de validação ----------

    [Fact]
    public async Task ValidationQueue_FirstFailsThenNextWins()
    {
        var (a, b, matchId) = await bed.StartRankedAsync();
        bed.Scheduler.Inline = false;

        await bed.SubmitAsync(b, matchId, passes: false);
        await bed.SubmitAsync(a, matchId, passes: true);
        Assert.Empty(bed.Sandbox.Requests); // ninguém validado ainda: os dois na fila

        await bed.Scheduler.RunPendingAsync();

        // Um por vez, na ordem de chegada: B (falha), depois A (passa).
        Assert.Equal(2, bed.Sandbox.Requests.Count);
        Assert.DoesNotContain("PASS", bed.Sandbox.Requests[0].Code);
        Assert.Contains("PASS", bed.Sandbox.Requests[1].Code);

        Assert.False(bed.Notifier.ToPlayer<DuelValidationResultDto>(b, DuelEvents.ValidationResult).Single().Passed);
        Assert.True(bed.Notifier.ToPlayer<DuelValidationResultDto>(a, DuelEvents.ValidationResult).Single().Passed);
        var queued = bed.Notifier.All.Where(s => s.Event == DuelEvents.ValidationQueued).ToList();
        Assert.Equal(2, queued.Count);
    }

    [Fact]
    public async Task ValidationQueue_WinnerDiscardsTheOtherWaiting()
    {
        var (a, b, matchId) = await bed.StartRankedAsync();
        bed.Scheduler.Inline = false;

        await bed.SubmitAsync(a, matchId, passes: true);
        await bed.SubmitAsync(b, matchId, passes: true);
        await bed.Scheduler.RunPendingAsync();

        // A passou primeiro; o envio de B, que esperava, foi descartado (a rodada acabou).
        Assert.Single(bed.Sandbox.Requests);
        Assert.Single(bed.Notifier.ToPlayer<object>(b, DuelEvents.ValidationDiscarded));
        Assert.Equal(1, bed.Notifier.Count(DuelEvents.RoundWon));
    }

    [Fact]
    public async Task ValidationQueue_OneSubmissionPerPlayer()
    {
        var (a, _, matchId) = await bed.StartRankedAsync();
        bed.Scheduler.Inline = false;

        await bed.SubmitAsync(a, matchId, passes: false);
        var ex = await Assert.ThrowsAsync<DomainException>(() => bed.SubmitAsync(a, matchId, passes: true));
        Assert.Equal("already_queued", ex.Code);
    }

    [Fact]
    public async Task HiddenTests_AreMaskedInTheResult()
    {
        var (a, _, matchId) = await bed.StartRankedAsync();
        await bed.SubmitAsync(a, matchId, passes: false);

        var result = bed.Notifier.ToPlayer<DuelValidationResultDto>(a, DuelEvents.ValidationResult).Single();
        var hidden = result.Tests.Single(t => t.Hidden);
        Assert.Null(hidden.InputJson);
        Assert.Null(hidden.ExpectedJson);
        Assert.StartsWith("Falhou no teste 2", hidden.Message);
    }

    // ---------- Reconexão ----------

    [Fact]
    public async Task Reconnection_Within30Seconds_RestoresState()
    {
        var (a, b, matchId) = await bed.StartRankedAsync();
        await bed.Coordinator.SaveDraftAsync(a, matchId, "function f(x) { /* rascunho */ }");

        await bed.Coordinator.PlayerDisconnectedAsync(a, CancellationToken.None);
        Assert.Single(bed.Notifier.Payloads<object>(DuelEvents.OpponentDisconnected));

        // O adversário continua jogando enquanto A está fora.
        await bed.SubmitAsync(b, matchId, passes: true);

        bed.Time.Advance(TimeSpan.FromSeconds(20));
        await bed.Coordinator.TickAsync(CancellationToken.None);

        var state = await bed.Coordinator.JoinAsync(a, matchId, CancellationToken.None);
        Assert.Single(bed.Notifier.Payloads<object>(DuelEvents.OpponentReconnected));
        Assert.Equal(2, state.Round);
        Assert.Equal(1, state.Players.Single(p => p.UserId == b).RoundsWon);
        Assert.True(state.Players.Single(p => p.UserId == a).Connected);
        Assert.NotNull(state.RoundDeadline);

        bed.Time.Advance(TimeSpan.FromMinutes(1));
        await bed.Coordinator.TickAsync(CancellationToken.None);
        Assert.Empty(bed.Notifier.Payloads<MatchRewardDto>(DuelEvents.MatchEnded));
    }

    [Fact]
    public async Task Reconnection_DraftComesBack()
    {
        var (a, _, matchId) = await bed.StartRankedAsync();
        await bed.Coordinator.SaveDraftAsync(a, matchId, "function f(x) { return 42; }");
        await bed.Coordinator.PlayerDisconnectedAsync(a, CancellationToken.None);

        var state = await bed.Coordinator.JoinAsync(a, matchId, CancellationToken.None);
        Assert.Equal("function f(x) { return 42; }", state.Draft);
    }

    [Fact]
    public async Task NoReconnection_After30Seconds_IsForfeit()
    {
        var (a, b, matchId) = await bed.StartRankedAsync();
        await bed.Coordinator.PlayerDisconnectedAsync(a, CancellationToken.None);

        bed.Time.Advance(TimeSpan.FromSeconds(30));
        await bed.Coordinator.TickAsync(CancellationToken.None);

        var rewardB = bed.Notifier.ToPlayer<MatchRewardDto>(b, DuelEvents.MatchEnded).Single();
        Assert.Equal((DuelResult.Victory, MatchEndReason.Disconnected), (rewardB.Result, rewardB.Reason));
        Assert.Equal(500, bed.FitRating(a)); // caiu na 1ª rodada: não perde rating
        Assert.True(bed.Matches.Matches.Single().Players.Single(p => p.UserId == a).Forfeited);
    }

    // ---------- Desistência em cada rodada ----------

    [Theory]
    [InlineData(1, 500, 50, 0, 0, false)]   // 1ª rodada: quem sai não perde rating nem ganha ouro, e a partida não conta
    [InlineData(2, 450, 60, 10, 0, true)]   // 2ª: derrota normal (−50 com K = 100, +10 de ouro)
    [InlineData(3, 450, 60, 10, 10, true)]  // 3ª: derrota normal, com uma rodada vencida (+10 bits)
    public async Task Forfeit_InEachRound(int round, int quitterRating, int quitterGold, int quitterEarned, int quitterBits, bool quitterCounted)
    {
        var (a, b, matchId) = await bed.StartRankedAsync();
        if (round >= 2) await bed.SubmitAsync(b, matchId, true);
        if (round >= 3) await bed.SubmitAsync(a, matchId, true);

        await bed.Coordinator.ForfeitAsync(a, matchId, CancellationToken.None);

        var quitter = bed.Notifier.ToPlayer<MatchRewardDto>(a, DuelEvents.MatchEnded).Single();
        var winner = bed.Notifier.ToPlayer<MatchRewardDto>(b, DuelEvents.MatchEnded).Single();
        Assert.Equal((DuelResult.Defeat, MatchEndReason.Forfeit, quitterEarned), (quitter.Result, quitter.Reason, quitter.Gold));
        Assert.Equal((DuelResult.Victory, 30), (winner.Result, winner.Gold));

        Assert.Equal(quitterRating, bed.FitRating(a));
        Assert.Equal(quitterGold, bed.Gold(a));
        Assert.Equal(550, bed.FitRating(b));
        Assert.Equal(80, bed.Gold(b));

        // Vitória sem 2 a 0 vale 100 bits; quem desistiu na 1ª rodada nem entra na semana.
        Assert.Equal((100m, true), (winner.Bits, winner.BitsCounted));
        Assert.Equal(((decimal)quitterBits, quitterCounted), (quitter.Bits, quitter.BitsCounted));
        Assert.Equal(quitterCounted, bed.Leagues.Members.Any(m => m.UserId == a));

        var saved = bed.Matches.Matches.Single();
        Assert.Equal(round, saved.CurrentRound);
        Assert.True(saved.Players.Single(p => p.UserId == a).Forfeited);
    }

    // ---------- Tempo e pular ----------

    [Fact]
    public async Task TimeUp_SwapsProblemWithFullClock()
    {
        var (a, _, matchId) = await bed.StartRankedAsync();
        var first = (await bed.Coordinator.JoinAsync(a, matchId, CancellationToken.None)).Problem!.Id;

        bed.Time.Advance(TimeSpan.FromMinutes(10));
        await bed.Coordinator.TickAsync(CancellationToken.None);

        var started = bed.Notifier.Payloads<RoundStartedDto>(DuelEvents.RoundStarted).Last();
        Assert.Equal("TimeUp", started.Reason);
        Assert.Equal(1, started.Round);
        Assert.NotEqual(first, started.Problem!.Id);
        Assert.Equal(Difficulty.Easy, started.Problem.Difficulty);
        Assert.Equal(bed.Now.AddMinutes(10), started.Deadline);
        Assert.Equal(1, bed.Matches.Matches.Single().Rounds.Single().ProblemChanges);
    }

    [Fact]
    public async Task Skip_RequestedAndAccepted()
    {
        var (a, b, matchId) = await bed.StartRankedAsync();
        bed.Time.Advance(TimeSpan.FromSeconds(31));

        await bed.Coordinator.RequestSkipAsync(a, matchId, CancellationToken.None);
        Assert.Single(bed.Notifier.Payloads<SkipRequestDto>(DuelEvents.SkipRequested));

        await bed.Coordinator.AnswerSkipAsync(b, matchId, accept: true, CancellationToken.None);
        Assert.Equal("Skipped", bed.Notifier.Payloads<RoundStartedDto>(DuelEvents.RoundStarted).Last().Reason);

        var state = await bed.Coordinator.JoinAsync(a, matchId, CancellationToken.None);
        Assert.Equal(1, state.Players.Single(p => p.UserId == a).SkipsLeft);
    }

    // ---------- Chat e denúncia ----------

    [Fact]
    public async Task Chat_And_Report_KeepTheEvidence()
    {
        var (a, b, matchId) = await bed.StartRankedAsync();
        await bed.Coordinator.SendChatAsync(b, matchId, "😈 vou te vencer", CancellationToken.None);
        Assert.Single(bed.Notifier.Payloads<ChatMessageDto>(DuelEvents.ChatMessage));

        await bed.Coordinator.ReportAsync(a, matchId, ReportReason.Offensive, "provocação", CancellationToken.None);
        var report = bed.Reports.All.Single();
        Assert.Equal((a, b, matchId), (report.ReporterId, report.ReportedId, report.MatchId!.Value));
        Assert.Contains("vou te vencer", report.ChatLogJson);

        await Assert.ThrowsAsync<AppException>(() => bed.Coordinator.SendChatAsync(a, matchId, new string('x', 201), CancellationToken.None));
    }

    [Fact]
    public async Task Report_AfterTheMatchEnded_UsesTheKeptChat()
    {
        var (a, b, matchId) = await bed.StartRankedAsync();
        await bed.Coordinator.SendChatAsync(b, matchId, "fácil demais", CancellationToken.None);
        await bed.SubmitAsync(b, matchId, true);
        await bed.SubmitAsync(b, matchId, true);
        Assert.Null(bed.Registry.Get(matchId));

        await bed.Coordinator.ReportAsync(a, matchId, ReportReason.Other, null, CancellationToken.None);
        var report = bed.Reports.All.Single();
        Assert.Equal(b, report.ReportedId);
        Assert.Contains("fácil demais", report.ChatLogJson);
    }

    // ---------- Entrada na partida ----------

    [Fact]
    public async Task PlayerWhoNeverJoins_LosesByAbandonment()
    {
        var a = bed.AddPlayer("Arthur");
        var b = bed.AddPlayer("Morgana");
        var matchId = await bed.Coordinator.CreateRankedMatchAsync(a, b, GameMode.Fit, CancellationToken.None);
        await bed.Coordinator.JoinAsync(a, matchId, CancellationToken.None);

        bed.Time.Advance(TimeSpan.FromSeconds(30));
        await bed.Coordinator.TickAsync(CancellationToken.None);

        var rewardA = bed.Notifier.ToPlayer<MatchRewardDto>(a, DuelEvents.MatchEnded).Single();
        Assert.Equal((DuelResult.Victory, MatchEndReason.Disconnected), (rewardA.Result, rewardA.Reason));
    }

    [Fact]
    public async Task NobodyJoins_MatchIsAnnulled()
    {
        var a = bed.AddPlayer("Arthur");
        var b = bed.AddPlayer("Morgana");
        await bed.Coordinator.CreateRankedMatchAsync(a, b, GameMode.Fit, CancellationToken.None);

        bed.Time.Advance(TimeSpan.FromSeconds(30));
        await bed.Coordinator.TickAsync(CancellationToken.None);

        Assert.All(bed.Notifier.Payloads<MatchRewardDto>(DuelEvents.MatchEnded), r => Assert.Equal(DuelResult.Annulled, r.Result));
        Assert.Equal((500, 500), (bed.FitRating(a), bed.FitRating(b)));
    }

    [Fact]
    public async Task OutsiderCannotAct()
    {
        var (_, _, matchId) = await bed.StartRankedAsync();
        var outsider = bed.AddPlayer("Intruso");
        var ex = await Assert.ThrowsAsync<AppException>(() => bed.Coordinator.JoinAsync(outsider, matchId, CancellationToken.None));
        Assert.Equal(AppErrorKind.Forbidden, ex.Kind);
    }

    // ---------- Anti-repetição ----------

    [Fact]
    public async Task RecentChallenges_AreNotDrawnAgain()
    {
        var a = bed.AddPlayer("Arthur");
        var b = bed.AddPlayer("Morgana");
        await bed.Recent.RecordAsync(a, [1, 2, 3], bed.Now, 3, CancellationToken.None);

        await bed.Matchmaking.EnterAsync(a, GameMode.Fit, CancellationToken.None);
        await bed.Matchmaking.EnterAsync(b, GameMode.Fit, CancellationToken.None);
        await bed.Matchmaking.TickAsync(CancellationToken.None);

        var state = await bed.Coordinator.JoinAsync(a, bed.Registry.ActiveMatchOf(a)!.Match.Id, CancellationToken.None);
        Assert.Equal(4, state.Problem!.Id); // o único fácil de Madeira que A não viu
    }

    // ---------- Reinício da API ----------

    [Fact]
    public async Task Restore_BringsBackTheMatchAfterARestart()
    {
        var (a, b, matchId) = await bed.StartRankedAsync();
        await bed.SubmitAsync(a, matchId, true); // 1 a 0, rodada 2
        bed.Registry.Remove(matchId);            // "reinício": a memória se perde

        await bed.Coordinator.RestoreAsync(CancellationToken.None);

        var live = bed.Registry.Get(matchId)!;
        Assert.Equal(2, live.Match.Round);
        Assert.Equal(1, live.Match.RoundsWon(a));
        Assert.False(live.Match.IsConnected(a));

        await bed.Coordinator.JoinAsync(a, matchId, CancellationToken.None);
        await bed.Coordinator.JoinAsync(b, matchId, CancellationToken.None);
        await bed.SubmitAsync(a, matchId, true);
        Assert.Equal(DuelResult.Victory, bed.Notifier.ToPlayer<MatchRewardDto>(a, DuelEvents.MatchEnded).Single().Result);
    }
}

public class MatchmakingServiceTests
{
    private readonly DuelTestBed bed = new();

    [Fact]
    public async Task PlacementIsRequired()
    {
        var newbie = bed.AddPlayer("Novato", placed: false);
        var ex = await Assert.ThrowsAsync<AppException>(() => bed.Matchmaking.EnterAsync(newbie, GameMode.Fit, CancellationToken.None));
        Assert.Equal("placement_required", ex.Code);
    }

    [Fact]
    public async Task StyleIsNotAvailableYet()
    {
        var player = bed.AddPlayer("Arthur");
        var ex = await Assert.ThrowsAsync<AppException>(() => bed.Matchmaking.EnterAsync(player, GameMode.Style, CancellationToken.None));
        Assert.Equal("mode_unavailable", ex.Code);
    }

    [Fact]
    public async Task Fix_IsLockedBelowSafira()
    {
        var player = bed.AddPlayer("Arthur");
        var ex = await Assert.ThrowsAsync<AppException>(() => bed.Matchmaking.EnterAsync(player, GameMode.Fix, CancellationToken.None));
        Assert.Equal("mode_locked", ex.Code);
    }

    [Fact]
    public async Task Window_OpensEveryMinute_AndNeverUsesABot()
    {
        var a = bed.AddPlayer("Arthur");
        var b = bed.AddPlayer("Lancelot", fitRating: 620);
        var gap = bed.FitRating(b) - 500;
        Assert.InRange(gap, 101, 200);

        await bed.Matchmaking.EnterAsync(a, GameMode.Fit, CancellationToken.None);
        await bed.Matchmaking.EnterAsync(b, GameMode.Fit, CancellationToken.None);

        await bed.Matchmaking.TickAsync(CancellationToken.None);          // ±50
        bed.Time.Advance(TimeSpan.FromMinutes(1));
        await bed.Matchmaking.TickAsync(CancellationToken.None);          // ±100
        Assert.Null(bed.Registry.ActiveMatchOf(a));

        bed.Time.Advance(TimeSpan.FromMinutes(1));
        await bed.Matchmaking.TickAsync(CancellationToken.None);          // ±200
        var live = bed.Registry.ActiveMatchOf(a);
        Assert.NotNull(live);
        Assert.All(live.Match.PlayerOrder, p => Assert.False(live.Match.Participant(p).IsBot));
    }

    [Fact]
    public async Task Alone_KeepsWaiting()
    {
        var a = bed.AddPlayer("Arthur");
        await bed.Matchmaking.EnterAsync(a, GameMode.Fit, CancellationToken.None);
        bed.Time.Advance(TimeSpan.FromMinutes(30));
        await bed.Matchmaking.TickAsync(CancellationToken.None);

        Assert.True(bed.Queue.Contains(a));
        Assert.Null(bed.Registry.ActiveMatchOf(a));
    }

    [Fact]
    public async Task PlayerInAMatch_GoesBackToIt()
    {
        var (a, _, matchId) = await bed.StartRankedAsync();
        await bed.Matchmaking.EnterAsync(a, GameMode.Fit, CancellationToken.None);
        Assert.Equal(matchId, bed.Notifier.ToPlayer<MatchFoundDto>(a, MatchmakingService.MatchFoundEvent).Last().MatchId);
        Assert.False(bed.Queue.Contains(a));
    }
}

public class PlacementServiceTests
{
    private readonly DuelTestBed bed = new();

    [Fact]
    public async Task ThreeChallenges_DefineTheInitialDivision()
    {
        var player = bed.AddPlayer("Novato", placed: false);
        var found = await bed.Placement.StartAsync(player, CancellationToken.None);
        Assert.Equal(MatchKind.Placement, found.Kind);

        var state = await bed.Coordinator.JoinAsync(player, found.MatchId, CancellationToken.None);
        Assert.Equal(901, state.Problem!.Id);
        Assert.Contains(state.Players, p => p.IsBot);
        Assert.NotEmpty(bed.Notifier.ToPlayer<object>(player, DuelEvents.MentorMessage)); // tutorial do mestre

        await bed.SubmitAsync(player, found.MatchId, true);   // fácil: 25

        bed.Time.Advance(TimeSpan.FromMinutes(6));
        await bed.Coordinator.TickAsync(CancellationToken.None); // o bot "termina" a média, só ritmo
        Assert.Single(bed.Notifier.Payloads<object>(DuelEvents.BotFinished));
        bed.Time.Advance(TimeSpan.FromMinutes(4));
        await bed.Coordinator.TickAsync(CancellationToken.None); // tempo da média acaba: 0

        await bed.SubmitAsync(player, found.MatchId, true);   // difícil: 100

        var reward = bed.Notifier.ToPlayer<MatchRewardDto>(player, DuelEvents.MatchEnded).Single();
        Assert.Equal(DuelResult.PlacementCompleted, reward.Result);
        Assert.Equal((125, League.Pedra, 4), (reward.Placement!.Points, reward.Placement.League, reward.Placement.Division));
        Assert.Equal(0, reward.Gold);
        Assert.Equal(500, bed.FitRating(player)); // a colocação não mexe no rating

        var status = await bed.Placement.GetStatusAsync(player, CancellationToken.None);
        Assert.True(status.Done);
    }

    [Fact]
    public async Task CannotRepeatPlacement()
    {
        var player = bed.AddPlayer("Veterano", placed: true);
        var ex = await Assert.ThrowsAsync<AppException>(() => bed.Placement.StartAsync(player, CancellationToken.None));
        Assert.Equal("placement_done", ex.Code);
    }

    [Fact]
    public async Task StartingTwice_ReturnsTheSameMatch()
    {
        var player = bed.AddPlayer("Novato", placed: false);
        var first = await bed.Placement.StartAsync(player, CancellationToken.None);
        var second = await bed.Placement.StartAsync(player, CancellationToken.None);
        Assert.Equal(first.MatchId, second.MatchId);
    }
}

public class ProblemPickerTests
{
    private static readonly List<DevMania.Application.Abstractions.DuelProblemCandidate> Candidates =
    [
        new(1, League.Madeira), new(2, League.Madeira), new(3, League.Pedra), new(4, League.Rubi)
    ];

    private static readonly Fakes.FixedRandom First = new(value: 0.0);

    [Fact]
    public void PrefersSameLeague()
    {
        Assert.Equal((1, ProblemPickSource.SameLeague), ProblemPicker.Pick(Candidates, League.Madeira, new HashSet<int>(), First));
    }

    [Fact]
    public void FallsBackToNearestLeague()
    {
        Assert.Equal((3, ProblemPickSource.NearestLeague), ProblemPicker.Pick(Candidates, League.Madeira, new HashSet<int> { 1, 2 }, First));
    }

    [Fact]
    public void RepeatsWhenEverythingWasSeen()
    {
        Assert.Equal((1, ProblemPickSource.RepeatedSameLeague), ProblemPicker.Pick(Candidates, League.Madeira, new HashSet<int> { 1, 2, 3, 4 }, First));
    }

    [Fact]
    public void NoProblems_ReturnsNull()
    {
        Assert.Null(ProblemPicker.Pick([], League.Madeira, new HashSet<int>(), First));
    }
}
