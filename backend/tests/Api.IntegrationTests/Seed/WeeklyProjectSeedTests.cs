using DevMania.Api.IntegrationTests.Sandbox;
using DevMania.Application.Abstractions;
using DevMania.Domain.Enums;
using DevMania.Infrastructure.Data.Seed;
using DevMania.Infrastructure.Sandbox;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DevMania.Api.IntegrationTests.Seed;

// O código inicial de cada desafio semanal carrega no harness de verdade (require entre os arquivos) e ainda não passa.
[Collection(LocalNodeCollection.Name)]
public class WeeklyProjectSeedTests
{
    public static TheoryData<int> WeeklyIds() => new(PracticeSeed.Problems.Where(p => p.Kind == QuestKind.Weekly).Select(p => p.Id));

    [NodeTheory]
    [MemberData(nameof(WeeklyIds))]
    public async Task Starter_LoadsAndRunsInProjectMode(int problemId)
    {
        var client = new LocalNodeSandboxClient(
            Options.Create(new SandboxOptions { Provider = SandboxProvider.Local, PerTestTimeoutMs = 5000, LocalRunTimeoutMs = 60000 }),
            NullLogger<LocalNodeSandboxClient>.Instance);
        var function = PracticeSeed.Starters.Single(s => s.QuestProblemId == problemId).FunctionName;
        var files = PracticeSeed.Files.Where(f => f.QuestProblemId == problemId).ToDictionary(f => f.Path, f => f.Content);
        var tests = PracticeSeed.Tests.Where(t => t.QuestProblemId == problemId).OrderBy(t => t.Order)
            .Select(t => new SandboxTest(t.Id, t.InputJson, t.ExpectedJson, false, t.Module, function)).ToList();

        var result = await client.RunAsync(new SandboxRequest(ProgrammingLanguage.JavaScript, string.Empty, function, tests, files), CancellationToken.None);

        Assert.Equal(SandboxStatus.Completed, result.Status);
        Assert.Equal(tests.Count, result.Tests.Count);
        Assert.All(result.Tests, t => Assert.NotEqual(ErrorType.Syntax, t.Error));
        Assert.Contains(result.Tests, t => !t.Passed);
    }
}
