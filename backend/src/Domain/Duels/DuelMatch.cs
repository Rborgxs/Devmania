using DevMania.Domain.Common;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Duels;

public sealed record DuelParticipant(Guid UserId, string DisplayName, int Rating, bool IsBot = false);

public sealed record ValidationTicket(Guid PlayerId, string Code, int Round, int ProblemId, int RoundToken);

public sealed class DuelMatch
{
    private readonly Dictionary<Guid, PlayerState> players;
    private readonly List<Guid> queue = [];
    private readonly List<Difficulty> solvedDifficulties = [];
    private readonly IReadOnlyList<Difficulty>? placementPlan;
    private readonly Dictionary<Guid, ValidationTicket> fixValidating = [];
    private readonly Dictionary<Guid, StyleSubmission> styleSubmissions = [];

    private sealed class PlayerState(DuelParticipant participant)
    {
        public DuelParticipant Participant { get; } = participant;
        public int RoundsWon { get; set; }
        public int SkipsUsed { get; set; }
        public string? PendingCode { get; set; }
        public string Draft { get; set; } = string.Empty;
        public DateTime? DisconnectedAt { get; set; }

        public int FixSolved { get; set; }
    }

    private DuelMatch(Guid id, MatchKind kind, GameMode mode, League league, IEnumerable<DuelParticipant> participants,
        IReadOnlyList<Difficulty>? placementPlan)
    {
        Id = id;
        Kind = kind;
        Mode = mode;
        League = league;
        players = participants.ToDictionary(p => p.UserId, p => new PlayerState(p));
        this.placementPlan = placementPlan;
        PlayerOrder = players.Keys.ToList();
    }

    public Guid Id { get; }
    public MatchKind Kind { get; }
    public GameMode Mode { get; }

    public League League { get; }

    public IReadOnlyList<Guid> PlayerOrder { get; }
    public int Round { get; private set; }
    public int? ProblemId { get; private set; }
    public Difficulty CurrentDifficulty { get; private set; }
    public DateTime RoundStartedAt { get; private set; }
    public DateTime RoundDeadline { get; private set; }

    public int RoundToken { get; private set; }

    public bool AwaitingProblem { get; private set; } = true;

    public bool StyleEvaluating { get; private set; }
    public ValidationTicket? Validating { get; private set; }
    public Guid? SkipRequestedBy { get; private set; }
    public DateTime? SkipExpiresAt { get; private set; }
    public DuelOutcome? Outcome { get; private set; }
    public bool IsFinished => Outcome is not null;
    public DateTime? BotFinishesAt { get; private set; }

    public static DuelMatch CreateRanked(Guid id, DuelParticipant a, DuelParticipant b, GameMode mode = GameMode.Fit)
    {
        if (a.UserId == b.UserId)
        {
            throw new ArgumentException("Um jogador não pode duelar contra si mesmo.");
        }

        if (a.IsBot || b.IsBot)
        {
            throw new ArgumentException("Não entra bot no ranqueado.");
        }

        return new DuelMatch(id, MatchKind.Ranked, mode, DuelRules.MatchLeague(mode, a.Rating, b.Rating), [a, b], null);
    }

    // Guilda (Friendly) e torneio: as regras do ranqueado, sem rating nem bits.
    public static DuelMatch CreateUnranked(Guid id, DuelParticipant a, DuelParticipant b, GameMode mode, MatchKind kind)
    {
        if (kind is not (MatchKind.Friendly or MatchKind.Tournament))
        {
            throw new ArgumentException("Partida sem rating é de guilda ou de torneio.", nameof(kind));
        }

        if (a.UserId == b.UserId)
        {
            throw new ArgumentException("Um jogador não pode duelar contra si mesmo.");
        }

        if (a.IsBot || b.IsBot)
        {
            throw new ArgumentException("Bot só entra na colocação.");
        }

        return new DuelMatch(id, kind, mode, DuelRules.MatchLeague(mode, a.Rating, b.Rating), [a, b], null);
    }

    public static DuelMatch CreatePlacement(Guid id, DuelParticipant player, DuelParticipant bot)
    {
        if (!bot.IsBot || player.IsBot)
        {
            throw new ArgumentException("A colocação é um jogador contra o PlacementBot.");
        }

        return new DuelMatch(id, MatchKind.Placement, GameMode.Fit, League.Madeira, [player, bot],
            [Difficulty.Easy, Difficulty.Medium, Difficulty.Hard]);
    }

    public DuelParticipant Participant(Guid playerId) => Get(playerId).Participant;

    public Guid OpponentOf(Guid playerId) => PlayerOrder.Single(p => p != playerId);

    public int RoundsWon(Guid playerId) => Get(playerId).RoundsWon;
    public int SkipsUsed(Guid playerId) => Get(playerId).SkipsUsed;
    public string Draft(Guid playerId) => Get(playerId).Draft;
    public bool IsConnected(Guid playerId) => Get(playerId).DisconnectedAt is null;
    public bool IsPlayer(Guid userId) => players.ContainsKey(userId);
    public int FixSolved(Guid playerId) => Get(playerId).FixSolved;

    public StyleSubmission? StyleSubmissionOf(Guid playerId) => styleSubmissions.GetValueOrDefault(Get(playerId).Participant.UserId);
    public IReadOnlyList<Difficulty> SolvedDifficulties => solvedDifficulties;

    public IReadOnlyDictionary<Guid, int> Score() => players.ToDictionary(p => p.Key, p => p.Value.RoundsWon);

    public int? QueuePosition(Guid playerId)
    {
        if (Validating?.PlayerId == playerId || fixValidating.ContainsKey(playerId)) return 0;
        var index = queue.IndexOf(playerId);
        return index < 0 ? null : index + 1;
    }

    public IReadOnlyList<DuelEvent> Begin()
    {
        if (Round != 0)
        {
            throw new InvalidOperationException("A partida já começou.");
        }

        Round = 1;
        AwaitingProblem = true;
        return [new ProblemNeeded(Round, DifficultyFor(Round), ProblemChangeReason.NewRound)];
    }

    public Difficulty DifficultyFor(int round) =>
        placementPlan is not null ? placementPlan[round - 1] : DuelRules.RoundDifficulty(League, round);

    public IReadOnlyList<DuelEvent> StartRound(int problemId, DateTime now, ProblemChangeReason reason)
    {
        EnsureNotFinished();
        if (!AwaitingProblem)
        {
            throw new InvalidOperationException("A rodada já tem um problema.");
        }

        var events = new List<DuelEvent>();
        DiscardQueue(events);

        ProblemId = problemId;
        CurrentDifficulty = DifficultyFor(Round);
        RoundStartedAt = now;
        RoundDeadline = now + (Kind == MatchKind.Placement ? DuelRules.RoundTime : DuelRules.RoundTimeFor(Mode, League));
        RoundToken++;
        fixValidating.Clear();
        styleSubmissions.Clear();
        StyleEvaluating = false;
        AwaitingProblem = false;
        SkipRequestedBy = null;
        SkipExpiresAt = null;
        foreach (var player in players.Values)
        {
            player.Draft = string.Empty;
            player.FixSolved = 0;
        }

        BotFinishesAt = Kind == MatchKind.Placement ? now + PlacementBotTime(CurrentDifficulty) : null;

        events.Add(new RoundStarted(Round, problemId, CurrentDifficulty, RoundStartedAt, RoundDeadline, reason));
        return events;
    }

    public static TimeSpan PlacementBotTime(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => TimeSpan.FromMinutes(3),
        Difficulty.Medium => TimeSpan.FromMinutes(6),
        _ => TimeSpan.FromMinutes(9)
    };

    public IReadOnlyList<DuelEvent> Enqueue(Guid playerId, string code, DateTime now)
    {
        if (Mode != GameMode.Fit)
        {
            throw new InvalidOperationException("A fila única é só do Fit; no Fix use StartFixValidation.");
        }

        EnsurePlaying();
        var player = Get(playerId);
        if (player.Participant.IsBot)
        {
            throw new InvalidOperationException("O bot não envia código.");
        }

        if (QueuePosition(playerId) is not null)
        {
            throw new DomainException("Seu código já está na fila de validação. Aguarde o resultado.", "already_queued");
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("Escreva o código antes de testar.", "empty_code");
        }

        if (now >= RoundDeadline)
        {
            throw new DomainException("O tempo desta rodada acabou. Aguarde o próximo problema.", "round_time_up");
        }

        player.PendingCode = code;
        player.Draft = code;
        queue.Add(playerId);

        // Posição na fila de espera: 1 = o próximo a ser validado.
        return [new ValidationQueued(playerId, queue.Count)];
    }

    public (ValidationTicket? Ticket, IReadOnlyList<DuelEvent> Events) BeginNextValidation()
    {
        if (IsFinished || AwaitingProblem || Validating is not null || queue.Count == 0)
        {
            return (null, []);
        }

        var playerId = queue[0];
        queue.RemoveAt(0);
        var player = Get(playerId);
        Validating = new ValidationTicket(playerId, player.PendingCode!, Round, ProblemId!.Value, RoundToken);
        player.PendingCode = null;
        return (Validating, [new ValidationStarted(playerId)]);
    }

    public IReadOnlyList<DuelEvent> CompleteValidation(ValidationTicket ticket, bool passed, DateTime now)
    {
        if (Validating is null || Validating != ticket)
        {
            return [];
        }

        Validating = null;
        if (IsFinished || ticket.RoundToken != RoundToken)
        {
            return [new ValidationDiscarded(ticket.PlayerId)];
        }

        if (!passed)
        {
            return [new ValidationFailed(ticket.PlayerId)];
        }

        return WinRound(ticket.PlayerId, now);
    }

    public (ValidationTicket Ticket, IReadOnlyList<DuelEvent> Events) StartFixValidation(Guid playerId, string code, DateTime now)
    {
        if (Mode != GameMode.Fix)
        {
            throw new InvalidOperationException("Validação independente é só do Fix.");
        }

        EnsurePlaying();
        var player = Get(playerId);
        if (fixValidating.ContainsKey(playerId))
        {
            throw new DomainException("Seu envio ainda está sendo testado. Aguarde o resultado.", "already_queued");
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("Escreva o código antes de testar.", "empty_code");
        }

        if (now >= RoundDeadline)
        {
            throw new DomainException("O tempo desta rodada acabou. Aguarde o próximo projeto.", "round_time_up");
        }

        player.Draft = code;
        var ticket = new ValidationTicket(playerId, code, Round, ProblemId!.Value, RoundToken);
        fixValidating[playerId] = ticket;
        return (ticket, [new ValidationStarted(playerId)]);
    }

    public IReadOnlyList<DuelEvent> CompleteFixValidation(ValidationTicket ticket, int solved, int total, bool allPassed, DateTime now)
    {
        if (!fixValidating.TryGetValue(ticket.PlayerId, out var current) || current != ticket)
        {
            return IsFinished ? [] : [new ValidationDiscarded(ticket.PlayerId)];
        }

        fixValidating.Remove(ticket.PlayerId);
        if (IsFinished || ticket.RoundToken != RoundToken)
        {
            return [new ValidationDiscarded(ticket.PlayerId)];
        }

        var player = Get(ticket.PlayerId);
        player.FixSolved = Math.Clamp(solved, 0, total);
        var events = new List<DuelEvent> { new FixProgressChanged(ticket.PlayerId, player.FixSolved, total) };
        if (!allPassed)
        {
            events.Add(new ValidationFailed(ticket.PlayerId));
            return events;
        }

        events.AddRange(WinRound(ticket.PlayerId, now));
        return events;
    }

    public IReadOnlyList<DuelEvent> SubmitStyle(Guid playerId, string html, DateTime now)
    {
        if (Mode != GameMode.Style)
        {
            throw new InvalidOperationException("Envio de tela é só do Style.");
        }

        EnsurePlaying();
        var player = Get(playerId);
        if (StyleEvaluating)
        {
            throw new DomainException("As telas já estão sendo avaliadas.", "style_evaluating");
        }

        if (styleSubmissions.ContainsKey(playerId))
        {
            throw new DomainException("Você já entregou esta tela.", "style_already_submitted");
        }

        if (string.IsNullOrWhiteSpace(html))
        {
            throw new DomainException("Escreva o HTML antes de entregar.", "empty_code");
        }

        if (now >= RoundDeadline)
        {
            throw new DomainException("O tempo desta rodada acabou.", "round_time_up");
        }

        player.Draft = html;
        styleSubmissions[playerId] = new StyleSubmission(playerId, html, now);
        var events = new List<DuelEvent> { new StyleSubmitted(playerId, now) };
        if (styleSubmissions.Count == players.Count)
        {
            events.Add(BeginStyleEvaluation());
        }

        return events;
    }

    public IReadOnlyList<DuelEvent> CompleteStyleEvaluation(int roundToken, IReadOnlyDictionary<Guid, int> scores, DateTime now)
    {
        if (!StyleEvaluating || roundToken != RoundToken || IsFinished)
        {
            return [];
        }

        StyleEvaluating = false;
        var ranked = styleSubmissions.Values
            .Where(s => scores.ContainsKey(s.PlayerId))
            .Select(s => (s.PlayerId, Score: scores[s.PlayerId], s.SubmittedAt))
            .OrderByDescending(s => s.Score)
            .ThenBy(s => s.SubmittedAt)
            .ToList();

        var events = new List<DuelEvent> { new StyleScored(Round, scores.ToDictionary(p => p.Key, p => p.Value)) };
        var bothSubmitted = styleSubmissions.Count == players.Count;

        // Empate de nota com as duas telas entregues: ninguém leva, vai para a próxima rodada (tela nova).
        // Na última rodada, desempata quem entregou primeiro.
        if (bothSubmitted && ranked.Count == players.Count && ranked[0].Score == ranked[1].Score && Round < DuelRules.MaxRounds)
        {
            DiscardQueue(events);
            Round++;
            AwaitingProblem = true;
            events.Add(new ProblemNeeded(Round, DifficultyFor(Round), ProblemChangeReason.NewRound));
            return events;
        }

        var winner = bothSubmitted && ranked.Count == players.Count
            ? ranked[0].PlayerId
            : !bothSubmitted && ranked.Count == 1 && ranked[0].Score >= VisualSimilarity.SoloWinMinimum
                ? ranked[0].PlayerId
                : (Guid?)null;

        if (winner is { } id)
        {
            events.AddRange(WinRound(id, now));
            return events;
        }

        // Ninguém venceu (envio solo abaixo de 50 ou avaliação sem nota): troca a tela com o tempo cheio.
        AwaitingProblem = true;
        events.Add(new ProblemNeeded(Round, DifficultyFor(Round), ProblemChangeReason.TimeUp));
        return events;
    }

    private StyleEvaluationNeeded BeginStyleEvaluation()
    {
        StyleEvaluating = true;
        return new StyleEvaluationNeeded(Round, RoundToken, styleSubmissions.Values.OrderBy(s => s.SubmittedAt).ToList());
    }

    public void SaveDraft(Guid playerId, string code)
    {
        if (IsFinished) return;

        // No Style, a tela entregue é a final: o rascunho para de mudar.
        if (styleSubmissions.ContainsKey(playerId)) return;
        Get(playerId).Draft = code.Length > Entities.Submission.MaxCodeLength ? code[..Entities.Submission.MaxCodeLength] : code;
    }

    public IReadOnlyList<DuelEvent> RequestSkip(Guid playerId, DateTime now)
    {
        EnsurePlaying();
        if (Kind == MatchKind.Placement)
        {
            throw new DomainException("Pular não está disponível nesta partida.", "skip_not_allowed");
        }

        var player = Get(playerId);
        if (StyleEvaluating)
        {
            throw new DomainException("As telas já estão sendo avaliadas.", "style_evaluating");
        }

        if (now - RoundStartedAt < DuelRules.SkipAvailableAfter)
        {
            throw new DomainException("Só dá para pedir para pular depois de 30 segundos de rodada.", "skip_too_early");
        }

        if (player.SkipsUsed >= DuelRules.MaxSkipsPerPlayer)
        {
            throw new DomainException("Você já usou os 2 pulos desta partida.", "skip_limit");
        }

        if (SkipRequestedBy is not null)
        {
            throw new DomainException("Já existe um pedido para pular aguardando resposta.", "skip_pending");
        }

        SkipRequestedBy = playerId;
        SkipExpiresAt = now + DuelRules.SkipAnswerTimeout;
        return [new SkipRequested(playerId, SkipExpiresAt.Value)];
    }

    public IReadOnlyList<DuelEvent> AnswerSkip(Guid playerId, bool accept, DateTime now)
    {
        EnsurePlaying();
        if (SkipRequestedBy is not { } requester)
        {
            throw new DomainException("Não há pedido para pular aguardando resposta.", "no_skip_pending");
        }

        if (requester == playerId)
        {
            throw new DomainException("Quem responde o pedido é o adversário.", "skip_own_request");
        }

        SkipRequestedBy = null;
        SkipExpiresAt = null;
        if (!accept)
        {
            return [new SkipAnswered(requester, false)];
        }

        Get(requester).SkipsUsed++;
        AwaitingProblem = true;
        var events = new List<DuelEvent> { new SkipAnswered(requester, true) };
        DiscardQueue(events);
        events.Add(new ProblemNeeded(Round, DifficultyFor(Round), ProblemChangeReason.Skipped));
        return events;
    }

    public IReadOnlyList<DuelEvent> Forfeit(Guid playerId, DateTime now) => EndByForfeit(playerId, MatchEndReason.Forfeit);

    public IReadOnlyList<DuelEvent> Disconnect(Guid playerId, DateTime now)
    {
        var player = Get(playerId);
        if (IsFinished || player.Participant.IsBot || player.DisconnectedAt is not null)
        {
            return [];
        }

        player.DisconnectedAt = now;
        return [new PlayerDisconnected(playerId, now + DuelRules.ReconnectGrace)];
    }

    public IReadOnlyList<DuelEvent> Reconnect(Guid playerId)
    {
        var player = Get(playerId);
        if (IsFinished || player.DisconnectedAt is null)
        {
            return [];
        }

        player.DisconnectedAt = null;
        return [new PlayerReconnected(playerId)];
    }

    public IReadOnlyList<DuelEvent> Tick(DateTime now)
    {
        if (IsFinished)
        {
            return [];
        }

        var expired = players.Values
            .Where(p => p.DisconnectedAt is { } at && now >= at + DuelRules.ReconnectGrace)
            .Select(p => p.Participant.UserId)
            .ToList();

        if (expired.Count > 0)
        {
            var humans = players.Values.Count(p => !p.Participant.IsBot);
            return expired.Count >= humans && humans > 1
                ? Finish(new DuelOutcome(MatchEndReason.Annulled, null, null, Round, Score(), solvedDifficulties.ToList()))
                : EndByForfeit(expired[0], MatchEndReason.Disconnected);
        }

        var events = new List<DuelEvent>();
        if (SkipRequestedBy is { } requester && now >= SkipExpiresAt)
        {
            SkipRequestedBy = null;
            SkipExpiresAt = null;
            events.Add(new SkipExpired(requester));
        }

        if (AwaitingProblem)
        {
            return events;
        }

        if (BotFinishesAt is { } botAt && now >= botAt)
        {
            BotFinishesAt = null;
            events.Add(new BotFinished(Round));
        }

        if (Mode == GameMode.Style && Kind != MatchKind.Placement)
        {
            if (now >= RoundDeadline && !StyleEvaluating)
            {
                if (styleSubmissions.Count > 0)
                {
                    events.Add(BeginStyleEvaluation());
                }
                else
                {
                    AwaitingProblem = true;
                    events.Add(new ProblemNeeded(Round, DifficultyFor(Round), ProblemChangeReason.TimeUp));
                }
            }

            return events;
        }

        if (now >= RoundDeadline && Validating is null && fixValidating.Count == 0)
        {
            if (Kind == MatchKind.Placement)
            {
                events.Add(new RoundUnsolved(Round));
                events.AddRange(AdvanceRound());
            }
            else
            {
                AwaitingProblem = true;
                DiscardQueue(events);
                events.Add(new ProblemNeeded(Round, DifficultyFor(Round), ProblemChangeReason.TimeUp));
            }
        }

        return events;
    }

    public static DuelMatch Restore(Guid id, MatchKind kind, IReadOnlyList<DuelParticipant> participants,
        IReadOnlyDictionary<Guid, int> roundsWon, int round, DateTime now, GameMode mode = GameMode.Fit)
    {
        var match = kind switch
        {
            MatchKind.Placement => CreatePlacement(id, participants.First(p => !p.IsBot), participants.First(p => p.IsBot)),
            MatchKind.Ranked => CreateRanked(id, participants[0], participants[1], mode),
            _ => CreateUnranked(id, participants[0], participants[1], mode, kind)
        };

        foreach (var (playerId, won) in roundsWon)
        {
            match.Get(playerId).RoundsWon = won;
        }

        match.Round = Math.Clamp(round, 1, DuelRules.MaxRounds);
        match.AwaitingProblem = true;
        match.AwaitJoin(now);
        return match;
    }

    public void AwaitJoin(DateTime now)
    {
        foreach (var player in players.Values.Where(p => !p.Participant.IsBot))
        {
            player.DisconnectedAt = now;
        }
    }

    private IReadOnlyList<DuelEvent> WinRound(Guid playerId, DateTime now)
    {
        var events = new List<DuelEvent>();
        DiscardQueue(events);

        if (Kind == MatchKind.Placement)
        {
            solvedDifficulties.Add(CurrentDifficulty);
            Get(playerId).RoundsWon++;
            events.Add(new RoundWon(Round, playerId, Score()));
            events.AddRange(AdvanceRound());
            return events;
        }

        var winner = Get(playerId);
        winner.RoundsWon++;
        events.Add(new RoundWon(Round, playerId, Score()));

        if (winner.RoundsWon >= DuelRules.RoundsToWinFor(Mode))
        {
            events.AddRange(Finish(new DuelOutcome(MatchEndReason.RoundsWon, playerId, OpponentOf(playerId), Round, Score(), solvedDifficulties.ToList())));
            return events;
        }

        events.AddRange(AdvanceRound());
        return events;
    }

    private IReadOnlyList<DuelEvent> AdvanceRound()
    {
        if (Round >= DuelRules.MaxRounds)
        {
            return Finish(new DuelOutcome(MatchEndReason.PlacementCompleted, null, null, Round, Score(), solvedDifficulties.ToList()));
        }

        Round++;
        AwaitingProblem = true;
        return [new ProblemNeeded(Round, DifficultyFor(Round), ProblemChangeReason.NewRound)];
    }

    private IReadOnlyList<DuelEvent> EndByForfeit(Guid playerId, MatchEndReason reason)
    {
        Get(playerId);
        if (IsFinished)
        {
            return [];
        }

        if (Kind == MatchKind.Placement)
        {
            // Na colocação, sair encerra com os pontos que já foram feitos.
            return Finish(new DuelOutcome(MatchEndReason.PlacementCompleted, null, null, Round, Score(), solvedDifficulties.ToList()));
        }

        var winner = OpponentOf(playerId);
        return Finish(new DuelOutcome(reason, winner, playerId, Round, Score(), solvedDifficulties.ToList()));
    }

    private IReadOnlyList<DuelEvent> Finish(DuelOutcome outcome)
    {
        Outcome = outcome;
        queue.Clear();
        Validating = null;
        fixValidating.Clear();
        styleSubmissions.Clear();
        StyleEvaluating = false;
        SkipRequestedBy = null;
        SkipExpiresAt = null;
        AwaitingProblem = false;
        return [new MatchFinished(outcome)];
    }

    private void DiscardQueue(List<DuelEvent> events)
    {
        foreach (var playerId in queue)
        {
            Get(playerId).PendingCode = null;
            events.Add(new ValidationDiscarded(playerId));
        }

        queue.Clear();
    }

    private void EnsurePlaying()
    {
        EnsureNotFinished();
        if (AwaitingProblem)
        {
            throw new DomainException("A rodada ainda está começando.", "round_not_ready");
        }
    }

    private void EnsureNotFinished()
    {
        if (IsFinished)
        {
            throw new DomainException("Esta partida já terminou.", "match_finished");
        }
    }

    private PlayerState Get(Guid playerId) =>
        players.TryGetValue(playerId, out var player)
            ? player
            : throw new DomainException("Você não está nesta partida.", "not_in_match");
}
