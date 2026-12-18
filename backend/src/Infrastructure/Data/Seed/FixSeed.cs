using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Infrastructure.Data.Seed;

/// <summary>
/// Projetos do Fix, lidos do arquivo embutido <c>fix-projects.json</c>: 3 por dificuldade (fácil com
/// 1 arquivo, médio com 2, difícil com 3 ou mais em pastas; Apêndice A.9). Cada teste chama uma
/// função exportada por um módulo do projeto. O teste de integração do seed confere que todos os
/// testes passam no projeto original e que cada projeto tem linhas suficientes que servem como bug.
/// </summary>
public static class FixSeed
{
    private static readonly Lazy<SeedData> Data = new(Load);

    public static IReadOnlyList<FixProject> Projects => Data.Value.Projects;
    public static IReadOnlyList<FixProjectFile> Files => Data.Value.Files;
    public static IReadOnlyList<FixProjectTest> Tests => Data.Value.Tests;

    /// <summary>Id do teste: id do projeto × 100 + ordem (o projeto 3 tem os testes 301, 302...).</summary>
    public static int TestId(int projectId, int order) => projectId * 100 + order;

    /// <summary>Projetos com arquivos e testes preenchidos (para testes que não passam pelo banco).</summary>
    public static IReadOnlyList<FixProject> FullProjects() => Data.Value.Full;

    private sealed record SeedData(List<FixProject> Projects, List<FixProjectFile> Files, List<FixProjectTest> Tests, List<FixProject> Full);

    private sealed record ProjectFile(List<ProjectJson> Projects);

    private sealed record ProjectJson(
        int Id,
        string Title,
        string Description,
        Difficulty Difficulty,
        League League,
        Dictionary<string, string> Files,
        List<TestJson> Tests);

    private sealed record TestJson(string Module, string Fn, JsonElement Input, JsonElement Expected);

    private static SeedData Load()
    {
        using var stream = typeof(FixSeed).Assembly.GetManifestResourceStream("DevMania.Seed.FixProjects.json")
            ?? throw new InvalidOperationException("Seed fix-projects.json não encontrado nos recursos embutidos.");

        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
        var file = JsonSerializer.Deserialize<ProjectFile>(stream, options)
            ?? throw new InvalidOperationException("Seed fix-projects.json vazio.");

        var data = new SeedData([], [], [], []);
        foreach (var p in file.Projects)
        {
            data.Projects.Add(new FixProject(p.Id, p.Title, p.Description, p.Difficulty, p.League));

            var full = new FixProject(p.Id, p.Title, p.Description, p.Difficulty, p.League);
            foreach (var (path, content) in p.Files.OrderBy(f => f.Key, StringComparer.Ordinal))
            {
                // O JSON guarda "\n"; o arquivo também, para os números de linha baterem em qualquer sistema.
                var normalized = content.Replace("\r\n", "\n", StringComparison.Ordinal);
                data.Files.Add(new FixProjectFile(p.Id, path, normalized));
                full.Files.Add(new FixProjectFile(p.Id, path, normalized));
            }

            for (var i = 0; i < p.Tests.Count; i++)
            {
                var test = p.Tests[i];
                var entity = new FixProjectTest(TestId(p.Id, i + 1), p.Id, i + 1, test.Module, test.Fn,
                    test.Input.GetRawText(), test.Expected.GetRawText());
                data.Tests.Add(entity);
                full.Tests.Add(entity);
            }

            data.Full.Add(full);
        }

        return data;
    }
}
