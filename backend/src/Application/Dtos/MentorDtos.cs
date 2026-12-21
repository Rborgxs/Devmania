using System.ComponentModel.DataAnnotations;
using DevMania.Domain.Enums;
using DevMania.Domain.Mentor;

namespace DevMania.Application.Dtos;

public sealed record MentorAdviceDto(AdviceKind Kind, Topic? Topic, string Text, string? Link);

public sealed record TopicStatDto(Topic Topic, string Label, int Attempts, int Successes, double SuccessRate, long AvgDurationMs,
    DateTime? LastPracticedAt, ErrorType TopError)
{
    public static TopicStatDto From(PlayerTopicStat s) =>
        new(s.Topic, TopicNames.Label(s.Topic), s.Attempts, s.Successes, Math.Round(s.SuccessRate, 3), s.AvgDurationMs, s.LastPracticedAt, s.TopError);
}

public sealed record MentorTodayDto(DateOnly Date, string? MasterName, string? MasterImageUrl, IReadOnlyList<MentorAdviceDto> Advice,
    int FreeTrainings, IReadOnlyList<TopicStatDto> Topics);

public sealed record MentorChatRequest
{
    [Required(ErrorMessage = "Escolha a pergunta.")]
    public MentorQuestion? Question { get; init; }

    public int? QuestId { get; init; }

    public int? TrainingProblemId { get; init; }
}

public sealed record MentorChatAnswerDto(MentorQuestion Question, string Text, string? Link);
