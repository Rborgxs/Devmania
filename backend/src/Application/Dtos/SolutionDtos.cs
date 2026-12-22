using System.ComponentModel.DataAnnotations;
using DevMania.Domain.Enums;
using DevMania.Domain.Solutions;

namespace DevMania.Application.Dtos;

public sealed record SolutionDto(Guid Id, Guid UserId, string DisplayName, string? AvatarUrl, ProgrammingLanguage Language, string Code,
    int Similar, int Likes, bool LikedByMe, int Comments, bool Mine, DateTime CreatedAt);

public sealed record SolutionMentorDto(string? Name, string? ImageUrl, string Comment);

public sealed record NextQuestDto(int QuestId, QuestKind Kind, Difficulty? Difficulty, int? DayLevel, string Title);

public sealed record SolutionsPageDto(int QuestId, string QuestTitle, int Total, int Page, int PageSize, IReadOnlyList<SolutionDto> Items,
    SolutionDto? Mine, SolutionMentorDto? Mentor, IReadOnlyList<NextQuestDto> NextQuests, IReadOnlyList<ProgrammingLanguage> Languages);

public sealed record SolutionLikeResponse(int Likes, bool Liked);

public sealed record SolutionCommentDto(long Id, Guid UserId, string DisplayName, string Text, DateTime CreatedAt);

public sealed record SolutionCommentRequest
{
    [Required(ErrorMessage = "Escreva o comentário.")]
    [MaxLength(SolutionComment.TextMax, ErrorMessage = "O comentário tem até 500 caracteres.")]
    public string Text { get; init; } = string.Empty;
}
