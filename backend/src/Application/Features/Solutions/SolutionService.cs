using System.Collections.Concurrent;
using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Practice;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Mentor;
using DevMania.Domain.Rules;
using DevMania.Domain.Solutions;

namespace DevMania.Application.Features.Solutions;

// Um comentário a cada 10 segundos por jogador.
public sealed class CommentThrottle(GameCalendar calendar)
{
    public static readonly TimeSpan MinInterval = TimeSpan.FromSeconds(10);
    private readonly ConcurrentDictionary<Guid, DateTime> last = new();

    public bool TryPass(Guid userId)
    {
        var now = calendar.UtcNow;
        while (true)
        {
            if (!last.TryGetValue(userId, out var previous))
            {
                if (last.TryAdd(userId, now)) return true;
                continue;
            }

            if (now - previous < MinInterval) return false;
            if (last.TryUpdate(userId, now, previous)) return true;
        }
    }
}

// Soluções da quest: só para quem já resolveu; filtro por curtidas, mais usadas ou minhas, e por linguagem.
public sealed class SolutionService(
    ISolutionRepository solutions,
    IQuestRepository quests,
    IPlayerRepository players,
    IMasterRepository masters,
    PracticeService practice,
    IUnitOfWork unitOfWork,
    CommentThrottle throttle,
    GameCalendar calendar)
{
    public const int MaxPageSize = 20;

    public async Task<SolutionsPageDto> ListAsync(Guid userId, int questId, SolutionFilter filter, ProgrammingLanguage? language, int page,
        int pageSize, CancellationToken cancellationToken)
    {
        var quest = await quests.GetWithProblemAsync(questId, cancellationToken)
            ?? throw AppException.NotFound("quest_not_found", "Quest não encontrada.");
        var problem = quest.Problem!;
        await EnsureSolvedAsync(userId, problem.Id, cancellationToken);

        if (!Enum.IsDefined(filter))
        {
            throw AppException.Validation("invalid_filter", "Filtro desconhecido (likes, used ou mine).");
        }

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var (rows, total) = await solutions.PageAsync(problem.Id, language, filter, userId, page, pageSize, cancellationToken);

        var mineRows = (await solutions.PageAsync(problem.Id, null, SolutionFilter.Mine, userId, 1, 10, cancellationToken)).Items;
        var mineRow = mineRows.FirstOrDefault(r => language is null || r.Solution.Language == language) ?? mineRows.FirstOrDefault();

        var userIds = rows.Select(r => r.Solution.UserId).Append(userId).Distinct();
        var cards = await players.GetCardsAsync(userIds, cancellationToken);

        SolutionDto ToDto(SolutionRow r) => new(r.Solution.Id, r.Solution.UserId,
            cards.GetValueOrDefault(r.Solution.UserId)?.DisplayName ?? "Jogador", cards.GetValueOrDefault(r.Solution.UserId)?.AvatarUrl,
            r.Solution.Language, SolutionRecorder.Readable(problem, r.Solution.Code), r.Similar, r.Likes, r.LikedByMe, r.Comments,
            r.Solution.UserId == userId, r.Solution.CreatedAt);

        var mentor = mineRow is null ? null : await MentorAsync(userId, quest, mineRow, cancellationToken);
        var next = await NextQuestsAsync(userId, questId, cancellationToken);
        var languages = problem.Starters.Select(s => s.Language).OrderBy(l => l).ToList();

        return new SolutionsPageDto(questId, problem.Title, total, page, pageSize, rows.Select(ToDto).ToList(),
            mineRow is null ? null : ToDto(mineRow), mentor, next, languages);
    }

    public async Task<SolutionLikeResponse> ToggleLikeAsync(Guid userId, Guid solutionId, CancellationToken cancellationToken)
    {
        await LoadSolutionAsync(userId, solutionId, cancellationToken);
        if (await solutions.GetLikeAsync(solutionId, userId, cancellationToken) is { } like)
        {
            solutions.Remove(like);
        }
        else
        {
            solutions.Add(new SolutionLike(solutionId, userId, calendar.UtcNow));
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            unitOfWork.ClearTracking();
        }

        var liked = await solutions.GetLikeAsync(solutionId, userId, cancellationToken) is not null;
        return new SolutionLikeResponse(await solutions.CountLikesAsync(solutionId, cancellationToken), liked);
    }

    public async Task<IReadOnlyList<SolutionCommentDto>> CommentsAsync(Guid userId, Guid solutionId, CancellationToken cancellationToken)
    {
        await LoadSolutionAsync(userId, solutionId, cancellationToken);
        var comments = await solutions.GetCommentsAsync(solutionId, cancellationToken);
        var cards = await players.GetCardsAsync(comments.Select(c => c.UserId).Distinct(), cancellationToken);
        return comments.Select(c => new SolutionCommentDto(c.Id, c.UserId, cards.GetValueOrDefault(c.UserId)?.DisplayName ?? "Jogador",
            c.Text, c.CreatedAt)).ToList();
    }

    public async Task<SolutionCommentDto> CommentAsync(Guid userId, Guid solutionId, string? text, CancellationToken cancellationToken)
    {
        await LoadSolutionAsync(userId, solutionId, cancellationToken);
        var comment = SolutionComment.Create(solutionId, userId, text, calendar.UtcNow);
        if (!throttle.TryPass(userId))
        {
            throw new AppException(AppErrorKind.TooManyRequests, "comment_too_fast", "Calma: um comentário a cada 10 segundos.");
        }

        solutions.Add(comment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var name = (await players.GetCardsAsync([userId], cancellationToken)).GetValueOrDefault(userId)?.DisplayName ?? "Jogador";
        return new SolutionCommentDto(comment.Id, userId, name, comment.Text, comment.CreatedAt);
    }

    private async Task<SolutionMentorDto> MentorAsync(Guid userId, Quest quest, SolutionRow mine, CancellationToken cancellationToken)
    {
        var problem = quest.Problem!;
        var solution = mine.Solution;
        var functionName = problem.Starters.FirstOrDefault(s => s.Language == solution.Language)?.FunctionName ?? string.Empty;
        var shape = SolutionNormalizer.Analyze(SolutionRecorder.Readable(problem, solution.Code), solution.Language, functionName);
        var stats = await solutions.GetStatsAsync(problem.Id, solution.Language, cancellationToken);
        long? fast = quest.Kind == QuestKind.Daily && quest.Difficulty is { } difficulty
            ? (long)PracticeRewards.FastThreshold(difficulty).TotalMilliseconds
            : null;

        var facts = new SolutionFacts(shape.Lines, stats.AverageLines, mine.Similar, stats.Total, stats.LargestGroup, solution.Attempts,
            solution.DurationMs, fast, shape.NestedLoop, shape.UsesFunctional);

        var profile = await players.GetProfileAsync(userId, cancellationToken);
        var master = profile?.MasterId is { } masterId ? await masters.GetAsync(masterId, cancellationToken) : null;
        return new SolutionMentorDto(master?.Name, master?.ImageUrl, SolutionMentorRules.Comment(facts, null));
    }

    // As diárias de hoje ainda não resolvidas e o desafio semanal do dia, sem a quest atual.
    private async Task<IReadOnlyList<NextQuestDto>> NextQuestsAsync(Guid userId, int questId, CancellationToken cancellationToken)
    {
        var today = await practice.GetTodayAsync(userId, cancellationToken);
        var list = today.Daily.Where(q => !q.Completed && q.Id != questId)
            .Select(q => new NextQuestDto(q.Id, q.Kind, q.Difficulty, q.DayLevel, q.Title))
            .ToList();
        if (today.Weekly is { Completed: false } weekly && weekly.Id != questId)
        {
            list.Add(new NextQuestDto(weekly.Id, weekly.Kind, weekly.Difficulty, weekly.DayLevel, weekly.Title));
        }

        return list;
    }

    private async Task<QuestSolution> LoadSolutionAsync(Guid userId, Guid solutionId, CancellationToken cancellationToken)
    {
        var solution = await solutions.GetByIdAsync(solutionId, cancellationToken)
            ?? throw AppException.NotFound("solution_not_found", "Solução não encontrada.");
        await EnsureSolvedAsync(userId, solution.QuestProblemId, cancellationToken);
        return solution;
    }

    private async Task EnsureSolvedAsync(Guid userId, int questProblemId, CancellationToken cancellationToken)
    {
        if (!await solutions.HasSolvedAsync(userId, questProblemId, cancellationToken))
        {
            throw AppException.Forbidden("solutions_locked", "Resolva a quest para ver as soluções dos outros aventureiros.");
        }
    }
}
