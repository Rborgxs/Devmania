using System.ComponentModel.DataAnnotations;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Dtos;

/// <summary>Resumo de uma quest para a Home (cartões das diárias e do semanal), com o primeiro exemplo.</summary>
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
    /// <summary>Resolvido pelo jogador.</summary>
    Completed,

    /// <summary>É o desafio de hoje e ainda não foi resolvido.</summary>
    Available,

    /// <summary>Dia que já passou sem resolver (não pode mais ser jogado).</summary>
    Missed,

    /// <summary>Dia que ainda não chegou.</summary>
    Upcoming
}

/// <summary>Um dia do quadro do desafio semanal (domingo nível 1 até sábado nível 7).</summary>
public sealed record WeekDayDto(DateOnly Date, DayOfWeek DayOfWeek, int Level, int GoldReward, int? QuestId, string? Title, WeekDayStatus Status);

/// <summary>Resposta de GET /quests/today.</summary>
public sealed record TodayResponse(DateOnly Date, IReadOnlyList<QuestSummaryDto> Daily, QuestSummaryDto? Weekly, IReadOnlyList<WeekDayDto> Week);

public sealed record ExampleDto(string Input, string Output, string? Explanation)
{
    public static ExampleDto From(QuestExample example) => new(example.Input, example.Output, example.Explanation);
}

/// <summary>Teste público mostrado na aba de testes. <see cref="InputJson"/> é a lista de argumentos.</summary>
public sealed record PublicTestDto(int Order, string InputJson, string ExpectedJson);

public sealed record StarterDto(ProgrammingLanguage Language, string FunctionName, string StarterCode);

/// <summary>Dica: o texto só vem depois de comprada.</summary>
public sealed record HintDto(int Order, int Price, bool Unlocked, string? Text);

/// <summary>Resposta de GET /quests/{id}: tudo que a tela da Prática precisa.</summary>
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
    DateTime? StartedAt);

public sealed record StartQuestResponse(int QuestId, DateTime StartedAt, DateTime ServerTime);

public sealed record CodeRequest
{
    [Required(ErrorMessage = "Envie o código.")]
    [MaxLength(Submission.MaxCodeLength, ErrorMessage = "O código passou do tamanho máximo de 50 mil caracteres.")]
    public string Code { get; init; } = string.Empty;

    [Required(ErrorMessage = "Informe a linguagem.")]
    public ProgrammingLanguage? Language { get; init; }
}

/// <summary>
/// Resultado de um teste. Para testes ocultos só vêm a ordem, se passou e o tipo de erro:
/// nunca a entrada nem o esperado (seção 10.1).
/// </summary>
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

/// <summary>Resposta de Rodar/Debug (POST /quests/{id}/run): só testes públicos, com logs e retorno.</summary>
public sealed record RunResponse(bool CompileError, string? Message, int PassedTests, int TotalTests, IReadOnlyList<TestResultDto> Tests);

public sealed record RewardDto(int Gold, int GoldBalance, long DurationSeconds, int HintsUsed, int GoldSpentOnHints, bool FreeTrainingGranted);

/// <summary>
/// Resposta de Verificar (POST /quests/{id}/submit). <see cref="Reward"/> só vem na primeira
/// conclusão; reenvios de quest já resolvida trazem <see cref="AlreadyCompleted"/>.
/// </summary>
public sealed record SubmitResponse(
    bool Passed,
    bool CompileError,
    string? Message,
    int PassedTests,
    int TotalTests,
    IReadOnlyList<TestResultDto> Tests,
    RewardDto? Reward,
    bool AlreadyCompleted);

public sealed record UnlockHintResponse(int Order, string Text, int Price, int GoldBalance);

public sealed record TerminalCommandRequest
{
    [Required(ErrorMessage = "Digite um comando.")]
    [MaxLength(TerminalCommand.MaxCommandLength, ErrorMessage = "Comando longo demais.")]
    public string Command { get; init; } = string.Empty;
}

/// <summary>Resposta do CMD. Comando fora da lista volta com <see cref="Accepted"/> falso, sem erro HTTP.</summary>
public sealed record TerminalCommandResponse(string Command, bool Accepted, string Output);
