using System.ComponentModel.DataAnnotations;
using DevMania.Domain.Enums;

namespace DevMania.Application.Dtos;

// ---------- Matchmaking ----------

/// <summary>Evento QueueStatus: há quanto tempo o jogador espera e a janela de rating atual.</summary>
public sealed record QueueStatusDto(GameMode Mode, int Rating, int WaitedSeconds, int Window, int PlayersInQueue);

/// <summary>Evento MatchFound: o cliente abre /duelo/{matchId} e entra no DuelHub.</summary>
public sealed record MatchFoundDto(Guid MatchId, MatchKind Kind);

// ---------- Estado do duelo ----------

/// <param name="FixSolved">Fix: bugs corrigidos no último envio validado da rodada (o adversário vê só este número).</param>
/// <param name="StyleSubmitted">Style: já entregou a tela nesta rodada.</param>
public sealed record DuelPlayerDto(Guid UserId, string DisplayName, string? AvatarUrl, bool IsBot, bool Connected, int RoundsWon, int SkipsLeft,
    int? QueuePosition, int FixSolved = 0, bool StyleSubmitted = false);

/// <summary>Problema da rodada. Duelos são sempre em JavaScript; só os exemplos aparecem, nunca os testes.</summary>
public sealed record DuelProblemViewDto(int Id, string Title, string Description, string FunctionName, string StarterCode,
    IReadOnlyList<ExampleDto> Examples, Difficulty Difficulty, int TestCount);

/// <summary>Arquivo do projeto do Fix, já sem as linhas removidas.</summary>
public sealed record FixFileDto(string Path, string Content);

/// <summary>
/// Projeto da rodada do Fix (seção 4.2): os arquivos com as linhas removidas e quantos bugs há. Os
/// testes não saem do servidor; o jogador vê o resultado de cada envio.
/// </summary>
public sealed record FixRoundViewDto(int VariantId, string Title, string Description, Difficulty Difficulty, IReadOnlyList<FixFileDto> Files,
    int TotalBugs, int TestCount);

/// <summary>Evento FixProgress: bugs corrigidos por um jogador (a barra de progresso dos dois).</summary>
public sealed record FixProgressDto(Guid PlayerId, int Solved, int Total);

/// <summary>
/// Tela da rodada do Style (seção 4.3): a imagem de referência (PNG em <see cref="ImageUrl"/>, com
/// JWT) e o tamanho em que o envio será renderizado e comparado.
/// </summary>
public sealed record StyleRoundViewDto(int TemplateId, string Title, string Description, Difficulty Difficulty, int Width, int Height,
    string ImageUrl);

/// <summary>Evento StyleSubmitted: um jogador entregou a tela.</summary>
public sealed record StyleSubmittedDto(Guid PlayerId, DateTime At);

/// <summary>Evento SpectateSnapshot: o HTML atual do adversário, só para quem já entregou (seção 4.3).</summary>
public sealed record SpectateSnapshotDto(Guid PlayerId, string Html);

/// <summary>Evento StyleScores: as notas da rodada (0 a 100), por jogador que entregou.</summary>
public sealed record StyleScoresDto(int Round, IReadOnlyDictionary<Guid, int> Scores);

public sealed record SkipRequestDto(Guid RequestedBy, DateTime ExpiresAt);

public sealed record ChatMessageDto(Guid FromUserId, string DisplayName, string Text, DateTime At);

/// <summary>
/// Estado completo da partida, devolvido ao entrar (JoinMatch) e ao reconectar: problema, tempo
/// restante, placar, fila e o último rascunho do jogador (seção 9.4).
/// </summary>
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

/// <summary>Evento RoundStarted (rodada nova ou troca de problema, sempre com o cronômetro cheio).</summary>
/// <remarks>No Fit vem <see cref="Problem"/>; no Fix, <see cref="Fix"/>; no Style, <see cref="Style"/>.</remarks>
public sealed record RoundStartedDto(int Round, DuelProblemViewDto? Problem, DateTime StartedAt, DateTime Deadline, DateTime ServerTime,
    string Reason, IReadOnlyDictionary<Guid, int> Score, FixRoundViewDto? Fix = null, StyleRoundViewDto? Style = null);

/// <summary>Evento ValidationResult, só para quem enviou: os testes ocultos vêm mascarados.</summary>
public sealed record DuelValidationResultDto(bool Passed, bool CompileError, string? Message, int PassedTests, int TotalTests, IReadOnlyList<TestResultDto> Tests);

public enum DuelResult
{
    Victory,
    Defeat,
    Annulled,
    PlacementCompleted
}

/// <summary>Pop-up de recompensas (evento MatchEnded), por jogador.</summary>
/// <param name="Bits">Bits que a partida somou na semana (seção 5.4).</param>
/// <param name="BitsCounted">
/// A partida contou para a semana. Falso quando as 20 partidas que somam bits já foram jogadas,
/// na desistência da 1ª rodada, na partida anulada e na colocação.
/// </param>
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
    bool BitsCounted = false);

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
    /// <summary>Lista JSON com os argumentos da função.</summary>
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
