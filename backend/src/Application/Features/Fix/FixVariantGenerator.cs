using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;
using Microsoft.Extensions.Logging;

namespace DevMania.Application.Features.Fix;

public sealed class FixVariantGenerator(
    IFixRepository fixes,
    ISandboxClient sandbox,
    IRandomSource random,
    IUnitOfWork unitOfWork,
    GameCalendar calendar,
    ILogger<FixVariantGenerator> logger)
{
    public async Task<FixVariant?> GenerateAsync(int projectId, CancellationToken cancellationToken)
    {
        var project = await fixes.GetProjectAsync(projectId, cancellationToken);
        if (project is null)
        {
            return null;
        }

        var variant = await BuildAsync(project, cancellationToken);
        if (variant is null)
        {
            return null;
        }

        fixes.Add(variant);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return variant;
    }

    public async Task<FixVariant?> BuildAsync(FixProject project, CancellationToken cancellationToken)
    {
        var files = project.FileMap();
        var tests = project.Tests.OrderBy(t => t.Order).ToList();

        var original = await RunAsync(files, tests, cancellationToken);
        if (original is null || original.Failed.Count > 0)
        {
            logger.LogWarning("Projeto do Fix {ProjectId} não passa nos próprios testes; variante não gerada", project.Id);
            return null;
        }

        var wanted = FixLineRules.BugCount(project.Difficulty);
        var candidates = Shuffle(FixProjectLines.Eligible(files));
        var bugs = new List<FixBug>();

        foreach (var line in candidates)
        {
            if (bugs.Count == wanted)
            {
                break;
            }

            var single = new FixBug(line.Path, line.Line, line.Text, [1]);
            var run = await RunAsync(FixVariant.RemoveLines(files, [single]), tests, cancellationToken);

            // Sandbox fora do ar: tentar de novo depois, sem gravar uma variante pela metade.
            if (run is null)
            {
                return null;
            }

            // Sem teste quebrado, ou o arquivo inteiro deixou de compilar: não serve como bug.
            if (run.CompileError || run.Failed.Count == 0)
            {
                continue;
            }

            bugs.Add(single with { TestIds = run.Failed.Order().ToList() });
        }

        if (bugs.Count < wanted)
        {
            logger.LogWarning("Projeto do Fix {ProjectId} tem só {Found} de {Wanted} linhas que servem como bug", project.Id, bugs.Count, wanted);
            return null;
        }

        var ordered = bugs.OrderBy(b => b.Path, StringComparer.Ordinal).ThenBy(b => b.Line).ToList();
        return FixVariant.Create(project.Id, project.Difficulty, ordered, calendar.UtcNow);
    }

    private sealed record Run(bool CompileError, IReadOnlyList<int> Failed);

    private async Task<Run?> RunAsync(IReadOnlyDictionary<string, string> files, IReadOnlyList<FixProjectTest> tests,
        CancellationToken cancellationToken)
    {
        var result = await sandbox.RunAsync(BuildRequest(files, tests), cancellationToken);
        return result.Status switch
        {
            SandboxStatus.Unavailable => null,
            SandboxStatus.CompileError => new Run(true, tests.Select(t => t.Id).ToList()),
            _ => new Run(false, tests.Where(t => result.Tests.FirstOrDefault(r => r.Id == t.Id) is not { Passed: true }).Select(t => t.Id).ToList())
        };
    }

    public static SandboxRequest BuildRequest(IReadOnlyDictionary<string, string> files, IReadOnlyList<FixProjectTest> tests, bool debugAll = false) =>
        new(ProgrammingLanguage.JavaScript, string.Empty, string.Empty,
            tests.Select(t => new SandboxTest(t.Id, t.InputJson, t.ExpectedJson, debugAll, t.Module, t.FunctionName)).ToList(),
            files);

    private List<FixLine> Shuffle(IReadOnlyList<FixLine> lines)
    {
        var list = lines.ToList();
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = Math.Min(i, (int)(random.NextDouble() * (i + 1)));
            (list[i], list[j]) = (list[j], list[i]);
        }

        return list;
    }
}
