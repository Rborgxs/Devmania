using DevMania.Api.IntegrationTests.Sandbox;
using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Features.Fix;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;
using DevMania.Infrastructure.Data.Seed;
using DevMania.Infrastructure.Sandbox;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DevMania.Api.IntegrationTests.Seed;

[Collection(LocalNodeCollection.Name)]
public class FixSeedTests
{
    [Fact]
    public void HasThreeProjectsPerDifficulty_WithTheRightSize()
    {
        var projects = FixSeed.FullProjects();
        Assert.Equal(9, projects.Count);
        foreach (var difficulty in Enum.GetValues<Difficulty>())
        {
            var ofDifficulty = projects.Where(p => p.Difficulty == difficulty).ToList();
            Assert.Equal(3, ofDifficulty.Count);
            Assert.All(ofDifficulty, p => Assert.True(p.Files.Count >= FixLineRules.MinFiles(difficulty), p.Title));
        }

        // Difícil: arquivos em pastas.
        Assert.All(projects.Where(p => p.Difficulty == Difficulty.Hard), p => Assert.Contains(p.Files, f => f.Path.Count(c => c == '/') >= 2));

        // Todo teste aponta para um arquivo do projeto, e os ids são únicos.
        Assert.All(projects, p => Assert.All(p.Tests, t => Assert.Contains(p.Files, f => f.Path == t.Module)));
        Assert.Equal(FixSeed.Tests.Count, FixSeed.Tests.Select(t => t.Id).Distinct().Count());
    }

    public static TheoryData<int> ProjectIds() => new(FixSeed.FullProjects().Select(p => p.Id));

    [NodeTheory]
    [MemberData(nameof(ProjectIds))]
    public async Task OriginalPasses_AndEveryRemovedLineBreaksATest(int projectId)
    {
        var project = FixSeed.FullProjects().Single(p => p.Id == projectId);
        var client = new LocalNodeSandboxClient(
            Options.Create(new SandboxOptions { Provider = SandboxProvider.Local, PerTestTimeoutMs = 5000, LocalRunTimeoutMs = 60000 }),
            NullLogger<LocalNodeSandboxClient>.Instance);
        var tests = project.Tests.OrderBy(t => t.Order).ToList();

        var original = await client.RunAsync(FixVariantGenerator.BuildRequest(project.FileMap(), tests), CancellationToken.None);
        Assert.Equal(SandboxStatus.Completed, original.Status);
        Assert.All(original.Tests, t => Assert.True(t.Passed, $"{project.Title}: teste {t.Id} falhou no original ({t.Message})"));

        // Sorteio com semente fixa por projeto: a mesma variante a cada execução (com o sorteio de verdade,
        // cada rodada testava linhas diferentes e uma combinação rara falhava só de vez em quando).
        var generator = new FixVariantGenerator(new NoFixes(), client, new SeededRandom(projectId), new NoUnitOfWork(),
            new GameCalendar(TimeProvider.System), NullLogger<FixVariantGenerator>.Instance);
        var variant = await generator.BuildAsync(project, CancellationToken.None);

        Assert.NotNull(variant);
        var bugs = variant.Bugs();
        Assert.Equal(FixLineRules.BugCount(project.Difficulty), bugs.Count);

        // Com todos os bugs juntos, os testes de cada bug quebram (o progresso começa em zero).
        var broken = await client.RunAsync(FixVariantGenerator.BuildRequest(variant.ApplyTo(project.FileMap()), tests), CancellationToken.None);
        var passed = broken.Tests.Where(t => t.Passed).Select(t => t.Id).ToHashSet();
        Assert.Equal(0, FixVariant.CountSolved(bugs, passed));
    }

    private sealed class SeededRandom(int seed) : IRandomSource
    {
        private readonly Random random = new(seed);
        public double NextDouble() => random.NextDouble();
        public string NumericCode(int digits) => throw new NotSupportedException();
    }

    private sealed class NoFixes : IFixRepository
    {
        public Task<IReadOnlyList<DuelProblemCandidate>> GetCandidatesAsync(Difficulty difficulty, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<FixProject?> GetProjectAsync(int id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IReadOnlyList<(int ProjectId, Difficulty Difficulty, int Variants)>> GetStockAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IReadOnlyList<int>> GetVariantIdsAsync(int projectId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<FixVariant?> GetVariantAsync(int id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public void Add(FixVariant variant) => throw new NotSupportedException();
    }

    private sealed class NoUnitOfWork : IUnitOfWork
    {
        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        public void ClearTracking() { }
        public Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken) => operation(cancellationToken);
    }
}
