using System.ComponentModel.DataAnnotations;
using DevMania.Domain.Enums;

namespace DevMania.Application.Dtos;

// ---------- Matchmaking ----------

public sealed record QueueStatusDto(GameMode Mode, int Rating, int WaitedSeconds, int Window, int PlayersInQueue);

public sealed record MatchFoundDto(Guid MatchId, MatchKind Kind);

// ---------- Estado do duelo ----------

// Skin, liga e rating para o placar e as cenas; o rating só vem a partir de Safira (regra de visibilidade).
public sealed record DuelPlayerDto(Guid UserId, string DisplayName, string? AvatarUrl, bool IsBot, bool Connected, int RoundsWon, int SkipsLeft,
    int? QueuePosition, int FixSolved = 0, bool StyleSubmitted = false, string? Skin = null, League? League = null, int? Division = null,
    int? Rating = null);

// Progresso do oponente: só a contagem dos testes públicos, nunca o código.
public sealed record OpponentProgressDto(Guid PlayerId, int Passed, int Total);

public sealed record DuelProblemViewDto(int Id, string Title, string Description, string FunctionName, string StarterCode,
    IReadOnlyList<ExampleDto> Examples, Difficulty Difficulty, int TestCount);

public sealed record FixFileDto(string Path, string Content);

public sealed record FixRoundViewDto(int VariantId, string Title, string Description, Difficulty Difficulty, IReadOnlyList<FixFileDto> Files,
    int TotalBugs, int TestCount);

public sealed record FixProgressDto(Guid PlayerId, int Solved, int Total);

public sealed record StyleRoundViewDto(int TemplateId, string Title, string Description, Difficulty Difficulty, int Width, int Height,
    string ImageUrl);

public sealed record StyleSubmittedDto(Guid PlayerId, DateTime At);

public sealed record SpectateSnapshotDto(Guid PlayerId, string Html);

public sealed record StyleScoresDto(int Round, IReadOnlyDictionary<Guid, int> Scores);

public sealed record SkipRequestDto(Guid RequestedBy, DateTime ExpiresAt);

public sealed record ChatMessageDto(Guid FromUserId, string DisplayName, string Text, DateTime At);

public sealed record MatchStateDto(
    Guid MatchId,
    MatchKind Kind,
    League League,
    string BackgroundId,
    Guid You,
    int Round,
    int MaxRounds,
    IReadOnlyList<DuelPlayerDto> Players,
    DuelProblemViewDto? Problem,
    DateTime? RoundStartedAt,
    DateTime? RoundDeadline,
    DateTime ServerTime,
    SkipRequestDto? SkipRequest,
    string Draft,
    IReadOnlyList<ChatMessageDto> Chat,
    bool Finished,
    GameMode Mode = GameMode.Fit,
    FixRoundViewDto? Fix = null,
    StyleRoundViewDto? Style = null,
    string? SpectateHtml = null);

public sealed record RoundStartedDto(int Round, DuelProblemViewDto? Problem, DateTime StartedAt, DateTime Deadline, DateTime ServerTime,
    string Reason, IReadOnlyDictionary<Guid, int> Score, FixRoundViewDto? Fix = null, StyleRoundViewDto? Style = null);

public sealed record DuelValidationResultDto(bool Passed, bool CompileError, string? Message, int PassedTests, int TotalTests, IReadOnlyList<TestResultDto> Tests);

public enum DuelResult
{
    Victory,
    Defeat,
    Annulled,
    PlacementCompleted
}

public sealed record MatchRewardDto(
    Guid MatchId,
    DuelResult Result,
    MatchEndReason Reason,
    IReadOnlyDictionary<Guid, int> Score,
    int Gold,
    int GoldBalance,
    bool RatingVisible,
    int? RatingBefore,
    int? RatingAfter,
    int? RatingDelta,
    PlacementResultDto? Placement,
    decimal Bits = 0m,
    bool BitsCounted = false,
    Guid? OpponentId = null,
    int? OpponentRatingDelta = null);

public sealed record PlacementResultDto(int Points, League League, int Division, IReadOnlyList<Difficulty> Solved);

// ---------- Ações do cliente ----------

public sealed record DuelChatRequest
{
    [Required(ErrorMessage = "Escreva a mensagem.")]
    [MaxLength(200, ErrorMessage = "A mensagem pode ter no máximo 200 caracteres.")]
    public string Text { get; init; } = string.Empty;
}

public sealed record ReportRequest
{
    [Required(ErrorMessage = "Escolha o motivo.")]
    public ReportReason? Reason { get; init; }

    [MaxLength(500, ErrorMessage = "O comentário pode ter no máximo 500 caracteres.")]
    public string? Comment { get; init; }
}

// ---------- REST ----------

public sealed record MatchPlayerSummaryDto(Guid UserId, string DisplayName, int RoundsWon, bool Forfeited, int? RatingDelta, int GoldEarned);

public sealed record MatchSummaryDto(Guid Id, GameMode Mode, MatchKind Kind, MatchStatus Status, League League, DateTime StartedAt,
    DateTime? EndedAt, Guid? WinnerId, MatchEndReason? EndReason, IReadOnlyList<MatchPlayerSummaryDto> Players);

public sealed record PlacementStatusDto(bool Done, League? League, int? Division, Guid? ActiveMatchId);

public sealed record DuelProblemTestInput
{
    [Required] public string InputJson { get; init; } = "[]";
    [Required] public string ExpectedJson { get; init; } = "null";
    public bool Hidden { get; init; }
}

public sealed record CreateDuelProblemRequest
{
    [Required(ErrorMessage = "Informe o título."), MaxLength(120)]
    public string Title { get; init; } = string.Empty;

    [Required(ErrorMessage = "Informe a descrição.")]
    public string Description { get; init; } = string.Empty;

    [Required(ErrorMessage = "Informe o nome da função."), MaxLength(80)]
    public string FunctionName { get; init; } = string.Empty;

    [Required(ErrorMessage = "Informe o código inicial.")]
    public string StarterCode { get; init; } = string.Empty;

    public List<ExampleDto> Examples { get; init; } = [];

    [Required] public League? League { get; init; }
    [Required] public Difficulty? Difficulty { get; init; }

    [MinLength(1, ErrorMessage = "Cadastre pelo menos um teste.")]
    public List<DuelProblemTestInput> Tests { get; init; } = [];
}

public sealed record DuelProblemAdminDto(int Id, string Title, League League, Difficulty Difficulty, ReviewStatus ReviewStatus,
    bool IsPlacement, int TestCount, int HiddenTestCount);
