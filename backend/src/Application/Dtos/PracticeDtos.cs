using System.ComponentModel.DataAnnotations;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Dtos;

public sealed record QuestSummaryDto(
    int Id,
    QuestKind Kind,
    Difficulty? Difficulty,
    int? DayLevel,
    string Title,
    string Description,
    ExampleDto? Example,
    int GoldReward,
    int HintPrice,
    bool Completed);

public enum WeekDayStatus
{
    Completed,

    Available,

    Missed,

    Upcoming
}

public sealed record WeekDayDto(DateOnly Date, DayOfWeek DayOfWeek, int Level, int GoldReward, int? QuestId, string? Title, WeekDayStatus Status);

public sealed record TodayResponse(DateOnly Date, IReadOnlyList<QuestSummaryDto> Daily, QuestSummaryDto? Weekly, IReadOnlyList<WeekDayDto> Week);

public sealed record ExampleDto(string Input, string Output, string? Explanation)
{
    public static ExampleDto From(QuestExample example) => new(example.Input, example.Output, example.Explanation);
}

public sealed record PublicTestDto(int Order, string InputJson, string ExpectedJson);

public sealed record StarterDto(ProgrammingLanguage Language, string FunctionName, string StarterCode);

public sealed record HintDto(int Order, int Price, bool Unlocked, string? Text);

public sealed record QuestDetailResponse(
    int Id,
    QuestKind Kind,
    DateOnly Date,
    Difficulty? Difficulty,
    int? DayLevel,
    string Title,
    string Description,
    IReadOnlyList<string> Rules,
    IReadOnlyList<string> Restrictions,
    IReadOnlyList<ExampleDto> Examples,
    IReadOnlyList<PublicTestDto> PublicTests,
    int HiddenTestCount,
    IReadOnlyList<StarterDto> Starters,
    IReadOnlyList<HintDto> Hints,
    int GoldReward,
    bool Playable,
    bool Completed,
    DateTime? StartedAt,
    long ElapsedMs,
    bool Running,
    long? FinalDurationMs,
    int Likes,
    bool LikedByMe,
    IReadOnlyList<QuestFileDto> Files);

// Arquivo do desafio em projeto; só os editáveis vêm do jogador no envio.
public sealed record QuestFileDto(string Path, string Content, bool Editable);

public sealed record StartQuestResponse(int QuestId, DateTime StartedAt, DateTime ServerTime, long ElapsedMs, bool Running);

public sealed record QuestLikeResponse(int Likes, bool Liked);

public sealed record CodeRequest
{
    // Quest de um arquivo: o código. No desafio em projeto, vale Files.
    [MaxLength(Submission.MaxCodeLength, ErrorMessage = "O código passou do tamanho máximo de 50 mil caracteres.")]
    public string Code { get; init; } = string.Empty;

    [Required(ErrorMessage = "Informe a linguagem.")]
    public ProgrammingLanguage? Language { get; init; }

    // Desafio em projeto: caminho → conteúdo, só dos arquivos editáveis.
    public Dictionary<string, string>? Files { get; init; }
}

public sealed record TestResultDto(
    int Order,
    bool Hidden,
    bool Passed,
    ErrorType Error,
    string? Message,
    long TimeMs,
    string? InputJson,
    string? ExpectedJson,
    string? ActualJson,
    IReadOnlyList<string> Logs);

public sealed record RunResponse(bool CompileError, string? Message, int PassedTests, int TotalTests, IReadOnlyList<TestResultDto> Tests);

public sealed record RewardDto(int Gold, int GoldBalance, long DurationSeconds, int HintsUsed, int GoldSpentOnHints, bool FreeTrainingGranted);

public sealed record SubmitResponse(
    bool Passed,
    bool CompileError,
    string? Message,
    int PassedTests,
    int TotalTests,
    IReadOnlyList<TestResultDto> Tests,
    RewardDto? Reward,
    bool AlreadyCompleted,
    long? FinalDurationSeconds = null,
    bool FirstCompletion = false);

public sealed record UnlockHintResponse(int Order, string Text, int Price, int GoldBalance);

public sealed record TerminalCommandRequest
{
    [Required(ErrorMessage = "Digite um comando.")]
    [MaxLength(TerminalCommand.MaxCommandLength, ErrorMessage = "Comando longo demais.")]
    public string Command { get; init; } = string.Empty;

    // A quest aberta: ls e cat respondem com os arquivos dela.
    public int? QuestId { get; init; }
}

public sealed record TerminalCommandResponse(string Command, bool Accepted, string Output);
