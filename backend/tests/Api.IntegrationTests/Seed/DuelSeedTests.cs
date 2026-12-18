using System.Text.Json;
using DevMania.Api.IntegrationTests.Sandbox;
using DevMania.Application.Abstractions;
using DevMania.Domain.Enums;
using DevMania.Infrastructure.Data.Seed;
using DevMania.Infrastructure.Sandbox;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DevMania.Api.IntegrationTests.Seed;

/// <summary>
/// Confere o banco inicial de problemas de duelo: a forma (7 ligas × 3 dificuldades × 6, mais os 3
/// da colocação) e, com Node instalado, cada problema rodado pelo harness real com a solução de
/// referência (todos os testes passam). O código inicial devolve null e não passa em todos.
/// </summary>
[Collection(LocalNodeCollection.Name)]
public class DuelSeedTests
{
    [Fact]
    public void HasSixProblemsPerLeagueAndDifficulty_PlusPlacement()
    {
        var ranked = DuelSeed.Problems.Where(p => !p.IsPlacement).ToList();
        Assert.Equal(126, ranked.Count);
        foreach (var league in Enum.GetValues<League>())
        {
            foreach (var difficulty in Enum.GetValues<Difficulty>())
            {
                Assert.Equal(6, ranked.Count(p => p.League == league && p.Difficulty == difficulty));
            }
        }

        Assert.Equal([1, 2, 3], DuelSeed.PlacementChallenges.Select(c => c.Order));
        Assert.Equal([25, 50, 100], DuelSeed.PlacementChallenges.Select(c => c.Points));
        Assert.All(DuelSeed.PlacementChallenges, c => Assert.True(DuelSeed.Problems.Single(p => p.Id == c.DuelProblemId).IsPlacement));
    }

    [Fact]
    public void EveryProblem_HasPublicAndHiddenTests_AndValidShape()
    {
        Assert.Equal(DuelSeed.Problems.Count, DuelSeed.Problems.Select(p => p.Id).Distinct().Count());
        Assert.Equal(DuelSeed.Problems.Count, DuelSeed.Problems.Select(p => p.Title).Distinct().Count());
        Assert.All(DuelSeed.Problems, p => Assert.InRange(p.Id, 1, 9999));
        Assert.Equal(DuelSeed.Tests.Count, DuelSeed.Tests.Select(t => t.Id).Distinct().Count());

        foreach (var problem in DuelSeed.Problems)
        {
            var tests = DuelSeed.Tests.Where(t => t.DuelProblemId == problem.Id).ToList();
            Assert.Equal(3, tests.Count(t => !t.Hidden));
            Assert.Equal(3, tests.Count(t => t.Hidden));
            Assert.Contains($"function {problem.FunctionName}(", problem.StarterCode);

            // O código inicial devolve null: algum teste precisa esperar outra coisa.
            Assert.Contains("return null;", problem.StarterCode);
            Assert.Contains(tests, t => t.ExpectedJson != "null");
            Assert.Equal(3, problem.Examples.Count);
            Assert.All(tests, t => Assert.Equal(JsonValueKind.Array, JsonDocument.Parse(t.InputJson).RootElement.ValueKind));
        }
    }

    [NodeFact]
    public async Task ReferenceSolutionsPass()
    {
        var references = JsonSerializer.Deserialize<Dictionary<int, string>>(
            await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Seed", "duel-reference-solutions.json")))!;
        var client = new LocalNodeSandboxClient(
            Options.Create(new SandboxOptions { Provider = SandboxProvider.Local, PerTestTimeoutMs = 2000, LocalRunTimeoutMs = 20000 }),
            NullLogger<LocalNodeSandboxClient>.Instance);

        var failures = new System.Collections.Concurrent.ConcurrentBag<string>();
        await Parallel.ForEachAsync(DuelSeed.Problems, new ParallelOptions { MaxDegreeOfParallelism = 6 }, async (problem, ct) =>
        {
            var tests = DuelSeed.Tests.Where(t => t.DuelProblemId == problem.Id).OrderBy(t => t.Order)
                .Select(t => new SandboxTest(t.Order, t.InputJson, t.ExpectedJson, Debug: false)).ToList();

            var reference = await client.RunAsync(new SandboxRequest(ProgrammingLanguage.JavaScript, references[problem.Id], problem.FunctionName, tests), ct);
            if (reference.Status != SandboxStatus.Completed || reference.Tests.Count != tests.Count || !reference.Tests.All(t => t.Passed))
            {
                failures.Add($"{problem.Id} {problem.Title}: a referência não passou ({reference.Status} {reference.Message})");
            }

        });

        Assert.Empty(failures);
    }
}
