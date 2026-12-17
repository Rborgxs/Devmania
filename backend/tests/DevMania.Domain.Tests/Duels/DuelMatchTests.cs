using DevMania.Domain.Common;
using DevMania.Domain.Duels;
using DevMania.Domain.Enums;

namespace DevMania.Domain.Tests.Duels;

public class DuelMatchTests
{
    private static readonly DateTime T0 = new(2026, 12, 17, 15, 0, 0, DateTimeKind.Utc);
    private static readonly Guid A = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid B = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");

    private int nextProblem = 100;

    private static DuelMatch Ranked(int ratingA = 500, int ratingB = 500) =>
        DuelMatch.CreateRanked(Guid.NewGuid(), new DuelParticipant(A, "Arthur", ratingA), new DuelParticipant(B, "Morgana", ratingB));

    /// <summary>Atende o pedido de problema como o serviço faria.</summary>
    private List<DuelEvent> Feed(DuelMatch match, IEnumerable<DuelEvent> events, DateTime now)
    {
        var all = events.ToList();
        var needed = all.OfType<ProblemNeeded>().LastOrDefault();
        if (needed is not null && !match.IsFinished)
        {
            all.AddRange(match.StartRound(nextProblem++, now, needed.Reason));
        }

        return all;
    }

    private DuelMatch Started(int ratingA = 500, int ratingB = 500)
    {
        var match = Ranked(ratingA, ratingB);
        Feed(match, match.Begin(), T0);
        return match;
    }

    /// <summary>Jogador envia, é validado e o resultado volta.</summary>
    private List<DuelEvent> SubmitAndValidate(DuelMatch match, Guid player, bool passes, DateTime now)
    {
        var events = new List<DuelEvent>(match.Enqueue(player, "function f() {}", now));
        var (ticket, started) = match.BeginNextValidation();
        events.AddRange(started);
        Assert.NotNull(ticket);
        Assert.Equal(player, ticket.PlayerId);
        return Feed(match, events.Concat(match.CompleteValidation(ticket, passes, now)), now);
    }

    // ---------- Partida completa ----------

    [Fact]
    public void FullMatch_TwoToZero()
    {
        var match = Started();
        Assert.Equal(1, match.Round);
        Assert.Equal(T0.AddMinutes(10), match.RoundDeadline);

        var r1 = SubmitAndValidate(match, A, passes: true, T0.AddMinutes(2));
        Assert.Contains(r1, e => e is RoundWon { Round: 1 } w && w.WinnerId == A);
        Assert.Equal(2, match.Round);
        Assert.Equal(T0.AddMinutes(12), match.RoundDeadline); // os dois seguem com cronômetro cheio

        var r2 = SubmitAndValidate(match, A, passes: true, T0.AddMinutes(5));
        var finished = Assert.Single(r2.OfType<MatchFinished>());
        Assert.Equal(MatchEndReason.RoundsWon, finished.Outcome.Reason);
        Assert.Equal(A, finished.Outcome.WinnerId);
        Assert.Equal(B, finished.Outcome.LoserId);
        Assert.Equal(2, finished.Outcome.Score[A]);
        Assert.True(match.IsFinished);
    }

    [Fact]
    public void FullMatch_TwoToOne_GoesToThirdRound()
    {
        var match = Started();
        SubmitAndValidate(match, A, true, T0.AddMinutes(1));
        SubmitAndValidate(match, B, true, T0.AddMinutes(2));
        Assert.Equal(3, match.Round);
        Assert.Equal(Difficulty.Medium, match.CurrentDifficulty); // Madeira: F, F, M

        var r3 = SubmitAndValidate(match, B, true, T0.AddMinutes(3));
        var outcome = r3.OfType<MatchFinished>().Single().Outcome;
        Assert.Equal(B, outcome.WinnerId);
        Assert.Equal(3, outcome.EndedInRound);
        Assert.Equal(1, outcome.Score[A]);
        Assert.Equal(2, outcome.Score[B]);
    }

    [Fact]
    public void Ranked_LeagueComesFromAverageRating()
    {
        Assert.Equal(League.Safira, Ranked(640, 660).League);
        Assert.Equal(Difficulty.Easy, Started(640, 660).DifficultyFor(1));
        Assert.Equal(Difficulty.Hard, Started(640, 660).DifficultyFor(3));
    }

    [Fact]
    public void Ranked_RejectsBotsAndSelfMatch()
    {
        Assert.Throws<ArgumentException>(() => DuelMatch.CreateRanked(Guid.NewGuid(), new(A, "a", 500), new(A, "a", 500)));
        Assert.Throws<ArgumentException>(() => DuelMatch.CreateRanked(Guid.NewGuid(), new(A, "a", 500), new(B, "bot", 500, IsBot: true)));
    }

    // ---------- Fila de validação ----------

    [Fact]
    public void ValidationQueue_OneAtATime_InArrivalOrder()
    {
        var match = Started();
        Assert.Equal(1, match.Enqueue(B, "codigo B", T0.AddMinutes(1)).OfType<ValidationQueued>().Single().Position);
        Assert.Equal(2, match.Enqueue(A, "codigo A", T0.AddMinutes(1)).OfType<ValidationQueued>().Single().Position);

        var (first, _) = match.BeginNextValidation();
        Assert.Equal(B, first!.PlayerId);
        Assert.Equal("codigo B", first.Code);

        // Enquanto B é validado, A aguarda.
        var (none, _) = match.BeginNextValidation();
        Assert.Null(none);
        Assert.Equal(0, match.QueuePosition(B));
        Assert.Equal(1, match.QueuePosition(A));
    }

    [Fact]
    public void ValidationQueue_FailurePassesTheTurn()
    {
        var match = Started();
        match.Enqueue(B, "errado", T0.AddMinutes(1));
        match.Enqueue(A, "certo", T0.AddMinutes(1));

        var (b, _) = match.BeginNextValidation();
        Assert.Contains(match.CompleteValidation(b!, false, T0.AddMinutes(1)), e => e is ValidationFailed f && f.PlayerId == B);

        var (a, _) = match.BeginNextValidation();
        Assert.Equal(A, a!.PlayerId);
        var events = match.CompleteValidation(a, true, T0.AddMinutes(1));
        Assert.Contains(events, e => e is RoundWon w && w.WinnerId == A);
    }

    [Fact]
    public void ValidationQueue_WinnerDiscardsTheOthersWaiting()
    {
        var match = Started();
        match.Enqueue(A, "certo", T0.AddMinutes(1));
        match.Enqueue(B, "na fila", T0.AddMinutes(1));

        var (a, _) = match.BeginNextValidation();
        var events = match.CompleteValidation(a!, true, T0.AddMinutes(1));

        Assert.Contains(events, e => e is ValidationDiscarded d && d.PlayerId == B);
        Assert.Null(match.QueuePosition(B));
    }

    [Fact]
    public void ValidationQueue_OneSubmissionPerPlayer()
    {
        var match = Started();
        match.Enqueue(A, "um", T0.AddMinutes(1));
        var ex = Assert.Throws<DomainException>(() => match.Enqueue(A, "dois", T0.AddMinutes(1)));
        Assert.Equal("already_queued", ex.Code);

        var (ticket, _) = match.BeginNextValidation();
        Assert.Throws<DomainException>(() => match.Enqueue(A, "três", T0.AddMinutes(1))); // sendo validado
        match.CompleteValidation(ticket!, false, T0.AddMinutes(1));
        match.Enqueue(A, "quatro", T0.AddMinutes(1)); // depois do resultado, pode tentar de novo
    }

    [Fact]
    public void ValidationQueue_StaleResultIsIgnored()
    {
        var match = Started();
        match.Enqueue(A, "um", T0.AddMinutes(1));
        var (ticket, _) = match.BeginNextValidation();

        Assert.Empty(match.CompleteValidation(ticket! with { RoundToken = 999 }, true, T0.AddMinutes(1)));
        Assert.Equal(1, match.Round);
    }

    [Fact]
    public void EmptyCode_IsRejected()
    {
        Assert.Throws<DomainException>(() => Started().Enqueue(A, "   ", T0));
    }

    // ---------- Tempo ----------

    [Fact]
    public void TimeUp_SwapsTheProblemWithAFullClock()
    {
        var match = Started();
        var firstProblem = match.ProblemId;

        Assert.Empty(match.Tick(T0.AddMinutes(9)));
        var events = Feed(match, match.Tick(T0.AddMinutes(10)), T0.AddMinutes(10));

        var needed = Assert.Single(events.OfType<ProblemNeeded>());
        Assert.Equal(ProblemChangeReason.TimeUp, needed.Reason);
        Assert.Equal(Difficulty.Easy, needed.Difficulty); // mesma dificuldade
        Assert.NotEqual(firstProblem, match.ProblemId);
        Assert.Equal(1, match.Round);
        Assert.Equal(T0.AddMinutes(20), match.RoundDeadline);
    }

    [Fact]
    public void TimeUp_WaitsForTheValidationInProgress()
    {
        var match = Started();
        match.Enqueue(A, "codigo", T0.AddMinutes(9));
        var (ticket, _) = match.BeginNextValidation();

        Assert.DoesNotContain(match.Tick(T0.AddMinutes(10)), e => e is ProblemNeeded);
        Assert.Contains(match.CompleteValidation(ticket!, true, T0.AddMinutes(10)), e => e is RoundWon);
    }

    [Fact]
    public void AfterTimeUp_NoNewSubmissions()
    {
        var match = Started();
        var ex = Assert.Throws<DomainException>(() => match.Enqueue(A, "codigo", T0.AddMinutes(10)));
        Assert.Equal("round_time_up", ex.Code);
    }

    // ---------- Pular ----------

    [Fact]
    public void Skip_OnlyAfter30Seconds()
    {
        var match = Started();
        Assert.Equal("skip_too_early", Assert.Throws<DomainException>(() => match.RequestSkip(A, T0.AddSeconds(29))).Code);
        Assert.Single(match.RequestSkip(A, T0.AddSeconds(30)).OfType<SkipRequested>());
    }

    [Fact]
    public void Skip_Accepted_SwapsSameDifficultyAndCountsForTheRequester()
    {
        var match = Started();
        match.RequestSkip(A, T0.AddMinutes(1));
        var events = Feed(match, match.AnswerSkip(B, true, T0.AddMinutes(1)), T0.AddMinutes(1));

        Assert.Contains(events, e => e is SkipAnswered { Accepted: true });
        Assert.Equal(ProblemChangeReason.Skipped, events.OfType<ProblemNeeded>().Single().Reason);
        Assert.Equal(1, match.SkipsUsed(A));
        Assert.Equal(0, match.SkipsUsed(B));
        Assert.Equal(T0.AddMinutes(11), match.RoundDeadline);
    }

    [Fact]
    public void Skip_RefusedOrExpired_DoesNotCount()
    {
        var match = Started();
        match.RequestSkip(A, T0.AddMinutes(1));
        Assert.Contains(match.AnswerSkip(B, false, T0.AddMinutes(1)), e => e is SkipAnswered { Accepted: false });

        match.RequestSkip(A, T0.AddMinutes(2));
        Assert.Empty(match.Tick(T0.AddMinutes(2).AddSeconds(14)));
        Assert.Contains(match.Tick(T0.AddMinutes(2).AddSeconds(15)), e => e is SkipExpired);
        Assert.Equal(0, match.SkipsUsed(A));
    }

    [Fact]
    public void Skip_TwoPerPlayer()
    {
        var match = Started();
        var now = T0.AddMinutes(1);
        for (var i = 0; i < 2; i++)
        {
            match.RequestSkip(A, now);
            Feed(match, match.AnswerSkip(B, true, now), now);
            now = now.AddMinutes(1);
        }

        Assert.Equal("skip_limit", Assert.Throws<DomainException>(() => match.RequestSkip(A, now)).Code);
        match.RequestSkip(B, now); // o adversário ainda tem os dele
    }

    [Fact]
    public void Skip_OnlyTheOpponentAnswers_AndOneRequestAtATime()
    {
        var match = Started();
        match.RequestSkip(A, T0.AddMinutes(1));
        Assert.Equal("skip_own_request", Assert.Throws<DomainException>(() => match.AnswerSkip(A, true, T0.AddMinutes(1))).Code);
        Assert.Equal("skip_pending", Assert.Throws<DomainException>(() => match.RequestSkip(B, T0.AddMinutes(1))).Code);
    }

    // ---------- Desistência em cada rodada ----------

    [Fact]
    public void Forfeit_InFirstRound()
    {
        var match = Started();
        var outcome = match.Forfeit(A, T0.AddMinutes(1)).OfType<MatchFinished>().Single().Outcome;

        Assert.Equal(MatchEndReason.Forfeit, outcome.Reason);
        Assert.Equal(B, outcome.WinnerId);
        Assert.Equal(A, outcome.LoserId);
        Assert.Equal(1, outcome.EndedInRound);
    }

    [Fact]
    public void Forfeit_InSecondRound()
    {
        var match = Started();
        SubmitAndValidate(match, A, true, T0.AddMinutes(1));
        var outcome = match.Forfeit(A, T0.AddMinutes(2)).OfType<MatchFinished>().Single().Outcome;

        Assert.Equal(2, outcome.EndedInRound);
        Assert.Equal(B, outcome.WinnerId); // quem desiste perde mesmo estando na frente
    }

    [Fact]
    public void Forfeit_InThirdRound()
    {
        var match = Started();
        SubmitAndValidate(match, A, true, T0.AddMinutes(1));
        SubmitAndValidate(match, B, true, T0.AddMinutes(2));
        var outcome = match.Forfeit(B, T0.AddMinutes(3)).OfType<MatchFinished>().Single().Outcome;

        Assert.Equal(3, outcome.EndedInRound);
        Assert.Equal(A, outcome.WinnerId);
    }

    [Fact]
    public void FinishedMatch_RejectsActions()
    {
        var match = Started();
        match.Forfeit(A, T0);
        Assert.Equal("match_finished", Assert.Throws<DomainException>(() => match.Enqueue(B, "x", T0)).Code);
        Assert.Empty(match.Forfeit(B, T0));
        Assert.Empty(match.Tick(T0.AddHours(1)));
    }

    // ---------- Queda e reconexão ----------

    [Fact]
    public void Reconnect_Within30Seconds_KeepsPlaying()
    {
        var match = Started();
        var disconnected = match.Disconnect(A, T0.AddMinutes(1)).OfType<PlayerDisconnected>().Single();
        Assert.Equal(T0.AddMinutes(1).AddSeconds(30), disconnected.GraceUntil);

        // O adversário continua jogando normalmente.
        SubmitAndValidate(match, B, true, T0.AddMinutes(1).AddSeconds(10));

        Assert.Empty(match.Tick(T0.AddMinutes(1).AddSeconds(29)));
        Assert.Contains(match.Reconnect(A), e => e is PlayerReconnected);
        Assert.DoesNotContain(match.Tick(T0.AddMinutes(5)), e => e is MatchFinished);
        Assert.False(match.IsFinished);
    }

    [Fact]
    public void NoReconnect_After30Seconds_CountsAsForfeit()
    {
        var match = Started();
        SubmitAndValidate(match, A, true, T0.AddMinutes(1)); // rodada 2
        match.Disconnect(A, T0.AddMinutes(2));

        var outcome = match.Tick(T0.AddMinutes(2).AddSeconds(30)).OfType<MatchFinished>().Single().Outcome;
        Assert.Equal(MatchEndReason.Disconnected, outcome.Reason);
        Assert.Equal(B, outcome.WinnerId);
        Assert.Equal(2, outcome.EndedInRound);
    }

    [Fact]
    public void DraftSurvivesTheReconnection()
    {
        var match = Started();
        match.SaveDraft(A, "function f() { return 42; }");
        match.Disconnect(A, T0.AddMinutes(1));
        match.Reconnect(A);
        Assert.Equal("function f() { return 42; }", match.Draft(A));
    }

    [Fact]
    public void BothGone_AnnulsTheMatch()
    {
        var match = Started();
        match.Disconnect(A, T0.AddMinutes(1));
        match.Disconnect(B, T0.AddMinutes(1));

        var outcome = match.Tick(T0.AddMinutes(1).AddSeconds(30)).OfType<MatchFinished>().Single().Outcome;
        Assert.Equal(MatchEndReason.Annulled, outcome.Reason);
        Assert.Null(outcome.WinnerId);
    }

    [Fact]
    public void Restore_KeepsScoreAndGivesBothPlayers30Seconds()
    {
        var participants = new[] { new DuelParticipant(A, "a", 500), new DuelParticipant(B, "b", 500) };
        var match = DuelMatch.Restore(Guid.NewGuid(), MatchKind.Ranked, participants, new Dictionary<Guid, int> { [A] = 1, [B] = 0 }, 2, T0);
        Feed(match, [new ProblemNeeded(2, match.DifficultyFor(2), ProblemChangeReason.NewRound)], T0);

        Assert.Equal(2, match.Round);
        Assert.Equal(1, match.RoundsWon(A));
        Assert.False(match.IsConnected(A));
        match.Reconnect(A);
        match.Reconnect(B);
        Assert.DoesNotContain(match.Tick(T0.AddMinutes(1)), e => e is MatchFinished);
    }

    // ---------- Colocação ----------

    private DuelMatch Placement()
    {
        var match = DuelMatch.CreatePlacement(Guid.NewGuid(), new DuelParticipant(A, "Arthur", 500),
            new DuelParticipant(B, "Sombra do Mestre", 500, IsBot: true));
        Feed(match, match.Begin(), T0);
        return match;
    }

    [Fact]
    public void Placement_ThreeRounds_EasyMediumHard()
    {
        var match = Placement();
        Assert.Equal(Difficulty.Easy, match.CurrentDifficulty);

        SubmitAndValidate(match, A, true, T0.AddMinutes(1));
        Assert.Equal(Difficulty.Medium, match.CurrentDifficulty);

        // Rodada 2 não resolvida: o tempo acaba e segue para a 3ª (sem troca de problema).
        var timeout = Feed(match, match.Tick(match.RoundDeadline), match.RoundDeadline);
        Assert.Contains(timeout, e => e is RoundUnsolved { Round: 2 });
        Assert.Equal(Difficulty.Hard, match.CurrentDifficulty);

        var end = SubmitAndValidate(match, A, true, match.RoundStartedAt.AddMinutes(5));
        var outcome = end.OfType<MatchFinished>().Single().Outcome;
        Assert.Equal(MatchEndReason.PlacementCompleted, outcome.Reason);
        Assert.Equal([Difficulty.Easy, Difficulty.Hard], outcome.SolvedDifficulties);
    }

    [Fact]
    public void Placement_BotOnlyShowsThePace()
    {
        var match = Placement();
        Assert.Contains(match.Tick(T0.AddMinutes(3)), e => e is BotFinished { Round: 1 });
        Assert.Equal(1, match.Round); // a rodada continua: o jogador ainda pode resolver
        Assert.Contains(SubmitAndValidate(match, A, true, T0.AddMinutes(8)), e => e is RoundWon);
    }

    [Fact]
    public void Placement_HasNoSkip_AndLeavingKeepsThePoints()
    {
        var match = Placement();
        Assert.Equal("skip_not_allowed", Assert.Throws<DomainException>(() => match.RequestSkip(A, T0.AddMinutes(1))).Code);

        SubmitAndValidate(match, A, true, T0.AddMinutes(1));
        var outcome = match.Forfeit(A, T0.AddMinutes(2)).OfType<MatchFinished>().Single().Outcome;
        Assert.Equal(MatchEndReason.PlacementCompleted, outcome.Reason);
        Assert.Equal([Difficulty.Easy], outcome.SolvedDifficulties);
    }

    [Fact]
    public void Placement_NeedsTheBot()
    {
        Assert.Throws<ArgumentException>(() =>
            DuelMatch.CreatePlacement(Guid.NewGuid(), new DuelParticipant(A, "a", 500), new DuelParticipant(B, "b", 500)));
    }
}
