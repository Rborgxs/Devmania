using System.Reflection;
using DevMania.Application.Abstractions;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Tests.Fakes;

public sealed class InMemoryQuests : IQuestRepository
{
    private static readonly PropertyInfo QuestId = typeof(Quest).GetProperty(nameof(Quest.Id))!;

    public List<QuestProblem> Problems { get; } = [];
    public List<Quest> Quests { get; } = [];

    public Task<IReadOnlyList<Quest>> GetForDateAsync(DateOnly date, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Quest>>(Quests.Where(q => q.Date == date).OrderBy(q => q.Slot).ToList());

    public Task<IReadOnlyList<Quest>> GetWeeklyBetweenAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Quest>>(Quests.Where(q => q.Kind == QuestKind.Weekly && q.Date >= from && q.Date <= to).ToList());

    public Task<Quest?> GetWithProblemAsync(int questId, CancellationToken cancellationToken) =>
        Task.FromResult(Quests.SingleOrDefault(q => q.Id == questId));

    public Task<IReadOnlyList<QuestProblem>> GetApprovedProblemsAsync(QuestKind kind, Difficulty? difficulty, int? weeklyLevel, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<QuestProblem>>(Problems
            .Where(p => p.Kind == kind && p.ReviewStatus == ReviewStatus.Approved)
            .Where(p => difficulty == null || p.Difficulty == difficulty)
            .Where(p => weeklyLevel == null || p.WeeklyLevel == weeklyLevel)
            .OrderBy(p => p.Id)
            .ToList());

    public Task<IReadOnlyDictionary<int, DateOnly>> GetLastUseByProblemAsync(IEnumerable<int> problemIds, CancellationToken cancellationToken)
    {
        var ids = problemIds.ToHashSet();
        IReadOnlyDictionary<int, DateOnly> result = Quests
            .Where(q => ids.Contains(q.QuestProblemId))
            .GroupBy(q => q.QuestProblemId)
            .ToDictionary(g => g.Key, g => g.Max(q => q.Date));
        return Task.FromResult(result);
    }

    public void Add(Quest quest)
    {
        QuestId.SetValue(quest, Quests.Count + 1);
        Quests.Add(quest);
    }
}

public sealed class InMemoryProgress : IQuestProgressRepository
{
    public List<QuestSession> Sessions { get; } = [];
    public List<QuestHintUnlock> Unlocks { get; } = [];
    public List<QuestCompletion> Completions { get; } = [];

    public Task<QuestSession?> GetSessionAsync(Guid userId, int questId, CancellationToken cancellationToken) =>
        Task.FromResult(Sessions.SingleOrDefault(s => s.UserId == userId && s.QuestId == questId));

    public void Add(QuestSession session) => Sessions.Add(session);

    public Task<IReadOnlyList<QuestHintUnlock>> GetHintUnlocksAsync(Guid userId, int questId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<QuestHintUnlock>>(Unlocks.Where(u => u.UserId == userId && u.QuestId == questId).OrderBy(u => u.HintOrder).ToList());

    public void Add(QuestHintUnlock unlock) => Unlocks.Add(unlock);

    public Task<QuestCompletion?> GetCompletionAsync(Guid userId, int questId, CancellationToken cancellationToken) =>
        Task.FromResult(Completions.SingleOrDefault(c => c.UserId == userId && c.QuestId == questId));

    public Task<IReadOnlyList<QuestCompletion>> GetCompletionsAsync(Guid userId, IEnumerable<int> questIds, CancellationToken cancellationToken)
    {
        var ids = questIds.ToHashSet();
        return Task.FromResult<IReadOnlyList<QuestCompletion>>(Completions.Where(c => c.UserId == userId && ids.Contains(c.QuestId)).ToList());
    }

    public void Add(QuestCompletion completion) => Completions.Add(completion);

    public List<QuestProblemLike> Likes { get; } = [];

    public Task<IReadOnlyList<QuestSession>> GetRunningSessionsAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<QuestSession>>(Sessions.Where(s => s.UserId == userId && s.Running).ToList());

    public Task<(int Likes, bool LikedByMe)> GetLikesAsync(Guid userId, int questProblemId, CancellationToken cancellationToken) =>
        Task.FromResult((Likes.Count(l => l.QuestProblemId == questProblemId), Likes.Any(l => l.QuestProblemId == questProblemId && l.UserId == userId)));

    public Task<QuestProblemLike?> GetLikeAsync(Guid userId, int questProblemId, CancellationToken cancellationToken) =>
        Task.FromResult(Likes.SingleOrDefault(l => l.UserId == userId && l.QuestProblemId == questProblemId));

    public void Add(QuestProblemLike like) => Likes.Add(like);

    public void Remove(QuestProblemLike like) => Likes.Remove(like);
}

public sealed class InMemorySubmissions : ISubmissionRepository
{
    public List<Submission> All { get; } = [];
    public void Add(Submission submission) => All.Add(submission);

    public Task<int> RemoveTrainingAsync(Guid userId, IReadOnlyCollection<int> trainingProblemIds, DateTime sinceUtc, CancellationToken cancellationToken) =>
        Task.FromResult(All.RemoveAll(s => s.UserId == userId && s.TrainingProblemId is { } id && trainingProblemIds.Contains(id) && s.CreatedAt >= sinceUtc));
}

public sealed class InMemoryTerminal : ITerminalCommandRepository
{
    public List<TerminalCommand> Commands { get; } =
    [
        new(1, "ajuda", "lista de comandos"),
        new(2, "git status", "nothing to commit"),
        new(3, "git commit -m", "commit registrado", matchPrefix: true),
        new(11, "git add", string.Empty, matchPrefix: true)
    ];

    public Task<IReadOnlyList<TerminalCommand>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<TerminalCommand>>(Commands);
}

public sealed class ScriptedSandbox : ISandboxClient
{
    public List<SandboxRequest> Requests { get; } = [];

    public List<ProgrammingLanguage> Languages { get; } = [ProgrammingLanguage.JavaScript, ProgrammingLanguage.Python, ProgrammingLanguage.CSharp];

    public IReadOnlyCollection<ProgrammingLanguage> SupportedLanguages => Languages;

    public Func<SandboxRequest, SandboxResult> Behavior { get; set; } = AllPass;

    public Task<SandboxResult> RunAsync(SandboxRequest request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        return Task.FromResult(Behavior(request));
    }

    public Task<bool> IsHealthyAsync(CancellationToken cancellationToken) => Task.FromResult(true);

    public static SandboxResult AllPass(SandboxRequest request) => new(SandboxStatus.Completed,
        request.Tests.Select(t => new SandboxTestResult(t.Id, true, 1, ErrorType.None, null, t.Debug ? t.ExpectedJson : null,
            t.Debug ? ["log do teste"] : [])).ToList(), null);

    public static Func<SandboxRequest, SandboxResult> FailIds(params int[] ids) => request => new(SandboxStatus.Completed,
        request.Tests.Select(t => ids.Contains(t.Id)
            ? new SandboxTestResult(t.Id, false, 1, ErrorType.WrongAnswer, null, t.Debug ? "\"errado\"" : null, [])
            : new SandboxTestResult(t.Id, true, 1, ErrorType.None, null, null, [])).ToList(), null);
}
