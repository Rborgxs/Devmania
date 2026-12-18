using DevMania.Application.Abstractions;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Tests.Fakes;

public sealed class InMemoryDuelProblems : IDuelProblemRepository
{
    public List<DuelProblem> Problems { get; } = [];
    public List<PlacementChallenge> Placement { get; } = [];

    public Task<IReadOnlyList<DuelProblemCandidate>> GetRankedCandidatesAsync(Difficulty difficulty, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<DuelProblemCandidate>>(Problems
            .Where(p => p.Difficulty == difficulty && !p.IsPlacement && p.ReviewStatus == ReviewStatus.Approved)
            .Select(p => new DuelProblemCandidate(p.Id, p.League)).ToList());

    public Task<DuelProblem?> GetWithTestsAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(Problems.SingleOrDefault(p => p.Id == id));

    public Task<IReadOnlyList<DuelProblem>> ListAsync(ReviewStatus? status, League? league, Difficulty? difficulty, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<DuelProblem>>(Problems.Where(p => (status == null || p.ReviewStatus == status) &&
            (league == null || p.League == league) && (difficulty == null || p.Difficulty == difficulty)).ToList());

    public Task<int> NextIdAsync(CancellationToken cancellationToken) => Task.FromResult(Math.Max(10000, Problems.Max(p => p.Id) + 1));

    public void Add(DuelProblem problem) => Problems.Add(problem);

    public Task<IReadOnlyList<PlacementChallenge>> GetPlacementChallengesAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PlacementChallenge>>(Placement.OrderBy(c => c.Order).ToList());

    /// <summary>Problema com 1 teste público e 1 oculto.</summary>
    public DuelProblem AddProblem(int id, League league, Difficulty difficulty, bool placement = false)
    {
        var problem = new DuelProblem(id, $"Duelo {id}", "Descrição", "f", "function f(x) {}", [new QuestExample("f(1)", "1")],
            league, difficulty, placement, null, ReviewStatus.Approved);
        problem.Tests.Add(new DuelProblemTest(id * 100 + 1, id, 1, "[1]", "1", false));
        problem.Tests.Add(new DuelProblemTest(id * 100 + 2, id, 2, "[2]", "2", true));
        Problems.Add(problem);
        return problem;
    }
}

public sealed class InMemoryMatches : IMatchRepository
{
    public List<Match> Matches { get; } = [];

    public void Add(Match match) => Matches.Add(match);

    public Task<Match?> GetAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Matches.SingleOrDefault(m => m.Id == id));

    public Task<IReadOnlyList<Match>> GetInProgressAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Match>>(Matches.Where(m => m.Status == MatchStatus.InProgress).ToList());

    public Task<IReadOnlyList<Match>> GetHistoryAsync(Guid userId, int take, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Match>>(Matches.Where(m => m.Players.Any(p => p.UserId == userId)).OrderByDescending(m => m.StartedAt).Take(take).ToList());
}

public sealed class InMemoryRecentChallenges : IRecentChallengeRepository
{
    public List<RecentChallenge> All { get; } = [];

    public Task<IReadOnlyList<int>> GetRecentProblemIdsAsync(IEnumerable<Guid> userIds, int perUser, CancellationToken cancellationToken,
        GameMode mode = GameMode.Fit)
    {
        var ids = userIds.ToHashSet();
        return Task.FromResult<IReadOnlyList<int>>(All.Where(r => ids.Contains(r.UserId) && r.Mode == mode)
            .GroupBy(r => r.UserId)
            .SelectMany(g => g.OrderByDescending(r => r.SeenAt).Take(perUser))
            .Select(r => r.ChallengeId).Distinct().ToList());
    }

    public Task RecordAsync(Guid userId, IReadOnlyList<int> problemIds, DateTime seenAt, int keep, CancellationToken cancellationToken,
        GameMode mode = GameMode.Fit)
    {
        var offset = 0;
        foreach (var id in problemIds)
        {
            All.Add(new RecentChallenge(userId, mode, id, seenAt.AddTicks(offset++)));
        }

        var stale = All.Where(r => r.UserId == userId && r.Mode == mode).OrderByDescending(r => r.SeenAt).Skip(keep).ToList();
        All.RemoveAll(stale.Contains);
        return Task.CompletedTask;
    }
}

public sealed class InMemoryReports : IPlayerReportRepository
{
    public List<PlayerReport> All { get; } = [];
    public void Add(PlayerReport report) => All.Add(report);
}

/// <summary>Guarda tudo que seria enviado pelo hub.</summary>
public sealed class RecordingNotifier : IDuelNotifier, IMatchmakingNotifier
{
    public sealed record Sent(string Target, Guid Id, string Event, object Payload);

    public List<Sent> All { get; } = [];

    public Task ToMatchAsync(Guid matchId, string eventName, object payload)
    {
        All.Add(new Sent("match", matchId, eventName, payload));
        return Task.CompletedTask;
    }

    public Task ToPlayerAsync(Guid userId, string eventName, object payload)
    {
        All.Add(new Sent("player", userId, eventName, payload));
        return Task.CompletedTask;
    }

    public IEnumerable<T> Payloads<T>(string eventName) => All.Where(s => s.Event == eventName).Select(s => s.Payload).OfType<T>();
    public IEnumerable<T> ToPlayer<T>(Guid userId, string eventName) =>
        All.Where(s => s.Target == "player" && s.Id == userId && s.Event == eventName).Select(s => s.Payload).OfType<T>();
    public int Count(string eventName) => All.Count(s => s.Event == eventName);
}

/// <summary>Validação manual: os envios ficam na fila até o teste mandar validar.</summary>
public sealed class ManualValidationScheduler : IValidationScheduler
{
    private readonly List<Func<Task>> pending = [];
    public bool Inline { get; set; } = true;

    public void Schedule(Guid matchId, Func<Task> drain)
    {
        if (Inline)
        {
            drain().GetAwaiter().GetResult();
        }
        else
        {
            pending.Add(drain);
        }
    }

    public async Task RunPendingAsync()
    {
        var work = pending.ToList();
        pending.Clear();
        foreach (var drain in work)
        {
            await drain();
        }
    }
}

/// <summary>
/// Sandbox falso do duelo: passa se o código contém "PASS"; "SYNTAX" vira erro de sintaxe.
/// Projeto (Fix): o teste de id N passa se algum arquivo ainda contém a marca "TN" (a linha com a
/// marca foi removida = o teste quebra), e "SYNTAX" em qualquer arquivo vira erro de sintaxe.
/// </summary>
public sealed class CodeMarkerSandbox : ISandboxClient
{
    public List<SandboxRequest> Requests { get; } = [];

    public IReadOnlyCollection<ProgrammingLanguage> SupportedLanguages { get; } = [ProgrammingLanguage.JavaScript];

    public Task<SandboxResult> RunAsync(SandboxRequest request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        if (request.Files is { } files)
        {
            var all = string.Join("\n", files.Values);
            if (all.Contains("SYNTAX"))
            {
                return Task.FromResult(new SandboxResult(SandboxStatus.CompileError, [], "SyntaxError (app.js, linha 1)"));
            }

            return Task.FromResult(new SandboxResult(SandboxStatus.Completed, request.Tests.Select(t =>
            {
                var passed = System.Text.RegularExpressions.Regex.IsMatch(all, $@"\bT{t.Id}\b");
                return new SandboxTestResult(t.Id, passed, 1, passed ? ErrorType.None : ErrorType.WrongAnswer, null, null, []);
            }).ToList(), null));
        }

        if (request.Code.Contains("SYNTAX"))
        {
            return Task.FromResult(new SandboxResult(SandboxStatus.CompileError, [], "SyntaxError (linha 1)"));
        }

        var pass = request.Code.Contains("PASS");
        return Task.FromResult(new SandboxResult(SandboxStatus.Completed,
            request.Tests.Select(t => new SandboxTestResult(t.Id, pass, 1, pass ? ErrorType.None : ErrorType.WrongAnswer, null, null, [])).ToList(), null));
    }

    public Task<bool> IsHealthyAsync(CancellationToken cancellationToken) => Task.FromResult(true);
}

/// <summary>Projetos e variantes do Fix em memória. O id da variante é dado na gravação, como o banco faria.</summary>
public sealed class InMemoryFixes : IFixRepository
{
    public List<FixProject> Projects { get; } = [];
    public List<FixVariant> Variants { get; } = [];

    public Task<IReadOnlyList<DuelProblemCandidate>> GetCandidatesAsync(Difficulty difficulty, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<DuelProblemCandidate>>(Projects.Where(p => p.Difficulty == difficulty)
            .Select(p => new DuelProblemCandidate(p.Id, p.League)).ToList());

    public Task<FixProject?> GetProjectAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(Projects.SingleOrDefault(p => p.Id == id));

    public Task<IReadOnlyList<(int ProjectId, Difficulty Difficulty, int Variants)>> GetStockAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<(int, Difficulty, int)>>(Projects.Select(p => (p.Id, p.Difficulty, Variants.Count(v => v.ProjectId == p.Id))).ToList());

    public Task<IReadOnlyList<int>> GetVariantIdsAsync(int projectId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<int>>(Variants.Where(v => v.ProjectId == projectId).Select(v => v.Id).ToList());

    public Task<FixVariant?> GetVariantAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(Variants.SingleOrDefault(v => v.Id == id));

    public void Add(FixVariant variant)
    {
        typeof(FixVariant).GetProperty(nameof(FixVariant.Id))!.SetValue(variant, Variants.Count + 1);
        Variants.Add(variant);
    }

    /// <summary>Projeto de teste: cada linha marcada com "Tn" é a única que faz o teste n passar.</summary>
    public FixProject AddProject(int id, Difficulty difficulty, League league, IReadOnlyDictionary<string, string> files, params int[] testIds)
    {
        var project = new FixProject(id, $"Projeto {id}", "Conserte o projeto.", difficulty, league);
        foreach (var (path, content) in files)
        {
            project.Files.Add(new FixProjectFile(id, path, content));
        }

        var order = 1;
        foreach (var testId in testIds)
        {
            project.Tests.Add(new FixProjectTest(testId, id, order++, files.Keys.First(), "f", "[]", "1"));
        }

        Projects.Add(project);
        return project;
    }
}

/// <summary>Telas do Style em memória.</summary>
public sealed class InMemoryStyleTemplates : IStyleTemplateRepository
{
    public List<StyleTemplate> Templates { get; } = [];

    public Task<IReadOnlyList<DuelProblemCandidate>> GetCandidatesAsync(Difficulty difficulty, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<DuelProblemCandidate>>(Templates.Where(t => t.Difficulty == difficulty)
            .Select(t => new DuelProblemCandidate(t.Id, t.League)).ToList());

    public Task<StyleTemplate?> GetAsync(int id, CancellationToken cancellationToken) => Task.FromResult(Templates.SingleOrDefault(t => t.Id == id));

    public Task<IReadOnlyList<int>> GetUnrenderedIdsAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<int>>(Templates.Where(t => !t.IsRendered).Select(t => t.Id).ToList());

    public Task<byte[]?> GetImageAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(Templates.SingleOrDefault(t => t.Id == id)?.ReferenceImage);
}

/// <summary>
/// Render falso do Style: fundo branco com um bloco escuro proporcional a "BLOCO:NN" no HTML (sem
/// marca, página vazia). A referência usa "BLOCO:100"; um envio com "BLOCO:60" tira 60.
/// O "PNG" é o próprio HTML em bytes, e decodificá-lo é renderizar de novo. "FALHA" no HTML lança erro.
/// </summary>
public sealed class FakeStyleRenderer : IStyleRenderer
{
    public int Renders { get; private set; }

    public Task<RenderedImage> RenderAsync(string html, int width, int height, CancellationToken cancellationToken)
    {
        Renders++;
        if (html.Contains("FALHA"))
        {
            throw new InvalidOperationException("Chromium fora do ar.");
        }

        return Task.FromResult(new RenderedImage(System.Text.Encoding.UTF8.GetBytes(html), Pixels(html, width, height), width, height));
    }

    public Task<byte[]> DecodePngAsync(byte[] png, CancellationToken cancellationToken) =>
        Task.FromResult(Pixels(System.Text.Encoding.UTF8.GetString(png), Width, Height));

    /// <summary>Tamanho das telas de teste.</summary>
    public const int Width = 200, Height = 150;

    private static byte[] Pixels(string html, int width, int height)
    {
        var match = System.Text.RegularExpressions.Regex.Match(html, @"BLOCO:(\d+)");
        var percent = match.Success ? int.Parse(match.Groups[1].Value) : 0;
        // 100% do bloco = 40% da largura: o fundo branco continua sendo a cor mais comum da referência.
        var blockWidth = width * percent * 40 / 10000;
        var rgba = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var value = (byte)(x < blockWidth ? 20 : 255);
                var o = (y * width + x) * 4;
                (rgba[o], rgba[o + 1], rgba[o + 2], rgba[o + 3]) = (value, value, value, 255);
            }
        }

        return rgba;
    }
}
