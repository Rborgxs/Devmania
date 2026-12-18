using DevMania.Domain.Common;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Entities;

/// <summary>
/// Problema do banco de duelos do Fit (tabela DuelProblems), separado dos problemas de quest e de
/// treino. Classificado por liga e dificuldade. Duelos são sempre em JavaScript.
/// </summary>
public class DuelProblem
{
    public const int TitleMaxLength = 120;

    private DuelProblem()
    {
    }

    public DuelProblem(int id, string title, string description, string functionName, string starterCode,
        IEnumerable<QuestExample> examples, League league, Difficulty difficulty, bool isPlacement, Guid? authorId, ReviewStatus reviewStatus)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > TitleMaxLength)
        {
            throw new DomainException($"O título deve ter de 1 a {TitleMaxLength} caracteres.", "invalid_title");
        }

        if (!System.Text.RegularExpressions.Regex.IsMatch(functionName ?? string.Empty, @"^[A-Za-z_$][\w$]*$"))
        {
            throw new DomainException("Nome de função inválido para JavaScript.", "invalid_function_name");
        }

        Id = id;
        Title = title.Trim();
        Description = description;
        FunctionName = functionName!;
        StarterCode = starterCode;
        Examples = examples.ToList();
        League = league;
        Difficulty = difficulty;
        IsPlacement = isPlacement;
        AuthorId = authorId;
        ReviewStatus = reviewStatus;
    }

    public int Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string FunctionName { get; private set; } = string.Empty;
    public string StarterCode { get; private set; } = string.Empty;
    public List<QuestExample> Examples { get; private set; } = [];
    public League League { get; private set; }
    public Difficulty Difficulty { get; private set; }

    /// <summary>Problema reservado à colocação: nunca é sorteado no ranqueado.</summary>
    public bool IsPlacement { get; private set; }

    public Guid? AuthorId { get; private set; }
    public ReviewStatus ReviewStatus { get; private set; }

    public List<DuelProblemTest> Tests { get; private set; } = [];

    public void Approve()
    {
        if (Tests.Count == 0)
        {
            throw new DomainException("O problema precisa de pelo menos um teste para ser aprovado.", "no_tests");
        }

        ReviewStatus = ReviewStatus.Approved;
    }

    public void Reject() => ReviewStatus = ReviewStatus.Rejected;
}

/// <summary>Teste de um problema de duelo (tabela DuelProblemTests).</summary>
public class DuelProblemTest
{
    private DuelProblemTest()
    {
    }

    public DuelProblemTest(int id, int duelProblemId, int order, string inputJson, string expectedJson, bool hidden)
    {
        Id = id;
        DuelProblemId = duelProblemId;
        Order = order;
        InputJson = inputJson;
        ExpectedJson = expectedJson;
        Hidden = hidden;
    }

    public int Id { get; private set; }
    public int DuelProblemId { get; private set; }
    public int Order { get; private set; }
    public string InputJson { get; private set; } = "[]";
    public string ExpectedJson { get; private set; } = "null";
    public bool Hidden { get; private set; }
}

/// <summary>Os 3 desafios fixos da colocação (tabela PlacementChallenges, seção 5.2).</summary>
public class PlacementChallenge
{
    private PlacementChallenge()
    {
    }

    public PlacementChallenge(int order, Difficulty difficulty, int duelProblemId)
    {
        if (order is < 1 or > 3)
        {
            throw new ArgumentOutOfRangeException(nameof(order), order, "A colocação tem 3 desafios.");
        }

        Order = order;
        Difficulty = difficulty;
        Points = PlacementMapper.PointsFor(difficulty);
        DuelProblemId = duelProblemId;
    }

    public int Order { get; private set; }
    public Difficulty Difficulty { get; private set; }
    public int Points { get; private set; }
    public int DuelProblemId { get; private set; }
}

/// <summary>Partida (tabela Matches). O estado ao vivo fica em memória; aqui ficam os eventos importantes.</summary>
public class Match
{
    private Match()
    {
    }

    public Match(Guid id, GameMode mode, MatchKind kind, League league, string backgroundId, DateTime startedAt)
    {
        Id = id;
        Mode = mode;
        Kind = kind;
        League = league;
        BackgroundId = backgroundId;
        StartedAt = startedAt;
        Status = MatchStatus.InProgress;
        CurrentRound = 1;
    }

    public Guid Id { get; private set; }
    public GameMode Mode { get; private set; }
    public MatchKind Kind { get; private set; }
    public MatchStatus Status { get; private set; }

    /// <summary>Liga da partida (média do rating), que define os problemas.</summary>
    public League League { get; private set; }

    public string BackgroundId { get; private set; } = string.Empty;
    public int CurrentRound { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime? EndedAt { get; private set; }
    public Guid? WinnerId { get; private set; }
    public MatchEndReason? EndReason { get; private set; }

    public List<MatchPlayer> Players { get; private set; } = [];
    public List<MatchRound> Rounds { get; private set; } = [];

    public void AdvanceTo(int round) => CurrentRound = round;

    public void Finish(MatchEndReason reason, Guid? winnerId, DateTime endedAt)
    {
        Status = reason == MatchEndReason.Annulled ? MatchStatus.Annulled : MatchStatus.Finished;
        EndReason = reason;
        WinnerId = winnerId;
        EndedAt = endedAt;
    }
}

/// <summary>Jogador numa partida (tabela MatchPlayers). O PlacementBot não é gravado.</summary>
public class MatchPlayer
{
    private MatchPlayer()
    {
    }

    public MatchPlayer(Guid matchId, Guid userId, int seat, int ratingBefore)
    {
        MatchId = matchId;
        UserId = userId;
        Seat = seat;
        RatingBefore = ratingBefore;
    }

    public Guid MatchId { get; private set; }
    public Guid UserId { get; private set; }

    /// <summary>Lado na tela (1 ou 2).</summary>
    public int Seat { get; private set; }

    public int RoundsWon { get; private set; }
    public int SkipsUsed { get; private set; }
    public bool Forfeited { get; private set; }
    public int RatingBefore { get; private set; }
    public int? RatingDelta { get; private set; }
    public int GoldEarned { get; private set; }
    /// <summary>Bits que somaram no placar da semana (decimal: o Style gera meio bit).</summary>
    public decimal BitsEarned { get; private set; }

    public void UpdateProgress(int roundsWon, int skipsUsed)
    {
        RoundsWon = roundsWon;
        SkipsUsed = skipsUsed;
    }

    public void Close(bool forfeited, int? ratingDelta, int gold, decimal bits = 0m)
    {
        Forfeited = forfeited;
        RatingDelta = ratingDelta;
        GoldEarned = gold;
        BitsEarned = bits;
    }
}

/// <summary>
/// Rodada da partida (tabela MatchRounds). Guarda o último desafio da rodada e quantas trocas houve.
/// O desafio é um problema (Fit), uma variante de projeto (Fix) ou uma tela (Style): exatamente uma
/// coluna preenchida.
/// </summary>
public class MatchRound
{
    private MatchRound()
    {
    }

    public MatchRound(Guid matchId, int number, int duelProblemId, Difficulty difficulty, DateTime startedAt)
        : this(matchId, number, GameMode.Fit, duelProblemId, difficulty, startedAt)
    {
    }

    public MatchRound(Guid matchId, int number, GameMode mode, int challengeId, Difficulty difficulty, DateTime startedAt)
    {
        MatchId = matchId;
        Number = number;
        SetChallenge(mode, challengeId);
        Difficulty = difficulty;
        StartedAt = startedAt;
    }

    public Guid MatchId { get; private set; }
    public int Number { get; private set; }
    public int? DuelProblemId { get; private set; }
    public int? FixVariantId { get; private set; }
    public int? StyleTemplateId { get; private set; }
    public Difficulty Difficulty { get; private set; }
    public int ProblemChanges { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime? EndedAt { get; private set; }
    public Guid? WinnerId { get; private set; }

    public void ChangeProblem(int duelProblemId, DateTime now) => ChangeProblem(GameMode.Fit, duelProblemId, now);

    public void ChangeProblem(GameMode mode, int challengeId, DateTime now)
    {
        SetChallenge(mode, challengeId);
        StartedAt = now;
        ProblemChanges++;
    }

    private void SetChallenge(GameMode mode, int challengeId)
    {
        DuelProblemId = mode == GameMode.Fit ? challengeId : null;
        FixVariantId = mode == GameMode.Fix ? challengeId : null;
        StyleTemplateId = mode == GameMode.Style ? challengeId : null;
        if (DuelProblemId is null && FixVariantId is null && StyleTemplateId is null)
        {
            throw new ArgumentOutOfRangeException(nameof(mode), mode, "Modo desconhecido.");
        }
    }

    public void Close(Guid? winnerId, DateTime now)
    {
        WinnerId = winnerId;
        EndedAt = now;
    }
}

/// <summary>Desafio visto recentemente (tabela RecentChallenges). Só os 3 últimos de cada jogador ficam.</summary>
public class RecentChallenge
{
    private RecentChallenge()
    {
    }

    public RecentChallenge(Guid userId, int duelProblemId, DateTime seenAt)
        : this(userId, GameMode.Fit, duelProblemId, seenAt)
    {
    }

    /// <summary>No Fix, o desafio guardado é o projeto (não a variante): o jogador não recebe o mesmo projeto de novo.</summary>
    public RecentChallenge(Guid userId, GameMode mode, int challengeId, DateTime seenAt)
    {
        UserId = userId;
        DuelProblemId = mode == GameMode.Fit ? challengeId : null;
        FixProjectId = mode == GameMode.Fix ? challengeId : null;
        StyleTemplateId = mode == GameMode.Style ? challengeId : null;
        if (DuelProblemId is null && FixProjectId is null && StyleTemplateId is null)
        {
            throw new ArgumentOutOfRangeException(nameof(mode), mode, "Modo desconhecido.");
        }

        SeenAt = seenAt;
    }

    public long Id { get; private set; }
    public Guid UserId { get; private set; }
    public int? DuelProblemId { get; private set; }
    public int? FixProjectId { get; private set; }
    public int? StyleTemplateId { get; private set; }
    public DateTime SeenAt { get; private set; }

    public GameMode Mode => FixProjectId is not null ? GameMode.Fix : StyleTemplateId is not null ? GameMode.Style : GameMode.Fit;

    public int ChallengeId => DuelProblemId ?? FixProjectId ?? StyleTemplateId ?? 0;
}

/// <summary>Denúncia de um jogador (tabela PlayerReports), com as últimas mensagens do chat como evidência.</summary>
public class PlayerReport
{
    public const int CommentMaxLength = 500;

    private PlayerReport()
    {
    }

    public PlayerReport(Guid id, Guid reporterId, Guid reportedId, Guid? matchId, ReportReason reason, string? comment, string chatLogJson, DateTime createdAt)
    {
        if (reporterId == reportedId)
        {
            throw new DomainException("Não é possível denunciar a si mesmo.", "self_report");
        }

        Id = id;
        ReporterId = reporterId;
        ReportedId = reportedId;
        MatchId = matchId;
        Reason = reason;
        Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim()[..Math.Min(comment.Trim().Length, CommentMaxLength)];
        ChatLogJson = chatLogJson;
        Status = ReportStatus.Open;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid ReporterId { get; private set; }
    public Guid ReportedId { get; private set; }
    public Guid? MatchId { get; private set; }
    public ReportReason Reason { get; private set; }
    public string? Comment { get; private set; }
    public string ChatLogJson { get; private set; } = "[]";
    public ReportStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
}
