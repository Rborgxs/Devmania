using System.ComponentModel.DataAnnotations;
using DevMania.Domain.Enums;

namespace DevMania.Application.Dtos;

public sealed record AcademyTopicDto(Topic Topic, string Label, int Easy, int Medium, int Hard);

public sealed record DifficultyPriceDto(Difficulty Difficulty, int PricePerQuestion);

public sealed record FreeCreditDto(Guid Id, Difficulty Difficulty, DateTime CreatedAt);

public sealed record TrainingSessionSummaryDto(Guid Id, Topic Topic, Difficulty Difficulty, int QuestionCount, int Solved, bool FromMentor,
    DateTime StartedAt, DateTime? FinishedAt);

public sealed record AcademyOverviewDto(IReadOnlyList<AcademyTopicDto> Topics, IReadOnlyList<DifficultyPriceDto> Prices,
    IReadOnlyList<int> AllowedCounts, IReadOnlyList<FreeCreditDto> FreeCredits, IReadOnlyList<TrainingSessionSummaryDto> Sessions);

public sealed record StartTrainingRequest
{
    [Required(ErrorMessage = "Escolha o assunto.")]
    public Topic? Topic { get; init; }

    public Difficulty? Difficulty { get; init; }

    public int? Count { get; init; }

    // Treino grátis pela conta do mestre: 1 questão, na dificuldade do crédito.
    public Guid? FreeCreditId { get; init; }
}

public sealed record TrainingItemDto(int Order, int ProblemId, string Title, string Description, IReadOnlyList<ExampleDto> Examples,
    IReadOnlyList<PublicTestDto> PublicTests, int HiddenTestCount, string FunctionName, string StarterCode, bool Solved, int Attempts,
    DateTime? StartedAt, IReadOnlyList<string> Hints);

public sealed record TrainingSessionDto(Guid Id, Topic Topic, string TopicLabel, Difficulty Difficulty, int QuestionCount, bool FromMentor,
    DateTime StartedAt, DateTime? FinishedAt, IReadOnlyList<TrainingItemDto> Items, DateTime? AbandonedAt = null);

public sealed record TrainingSubmitResponse(bool Passed, bool CompileError, string? Message, int PassedTests, int TotalTests,
    IReadOnlyList<TestResultDto> Tests, bool SessionFinished, int? NextOrder);

public sealed record DailyAttemptsDto(DateOnly Date, int Attempts, int Successes);

public sealed record PlayerStatsDto(IReadOnlyList<TopicStatDto> Topics, IReadOnlyList<DailyAttemptsDto> Daily);
