using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Infrastructure.Data.Seed;

public static class PracticeSeed
{
    private static readonly Lazy<SeedData> Data = new(Load);

    public static IReadOnlyList<QuestProblem> Problems => Data.Value.Problems;
    public static IReadOnlyList<QuestProblemTest> Tests => Data.Value.Tests;
    public static IReadOnlyList<QuestProblemStarter> Starters => Data.Value.Starters;
    public static IReadOnlyList<QuestProblemHint> Hints => Data.Value.Hints;
    public static IReadOnlyList<QuestProblemFile> Files => Data.Value.Files;

    public static int TestId(int problemId, int order) => problemId * 100 + order;

    private sealed record SeedData(
        List<QuestProblem> Problems,
        List<QuestProblemTest> Tests,
        List<QuestProblemStarter> Starters,
        List<QuestProblemHint> Hints,
        List<QuestProblemFile> Files);

    // Desafios semanais em projeto (practice-projects.json): arquivos e o módulo testado.
    private sealed record ProjectFile(Dictionary<string, ProjectJson> Projects);

    private sealed record ProjectJson(string Module, List<ProjectFileJson> Files);

    private sealed record ProjectFileJson(string Path, string Content, bool Editable);

    private sealed record ProblemFile(List<ProblemJson> Problems);

    private sealed record ProblemJson(
        int Id,
        QuestKind Kind,
        Difficulty? Difficulty,
        int? WeeklyLevel,
        string Title,
        Topic Topic,
        string Description,
        List<string> Rules,
        List<string> Restrictions,
        List<QuestExample> Examples,
        Dictionary<ProgrammingLanguage, string> Functions,
        Dictionary<ProgrammingLanguage, string> Starters,
        List<TestJson> Tests,
        List<string> Hints);

    private sealed record TestJson(JsonElement Input, JsonElement Expected, bool Hidden);

    private static SeedData Load()
    {
        using var stream = typeof(PracticeSeed).Assembly.GetManifestResourceStream("DevMania.Seed.PracticeProblems.json")
            ?? throw new InvalidOperationException("Seed practice-problems.json não encontrado nos recursos embutidos.");

        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
        var file = JsonSerializer.Deserialize<ProblemFile>(stream, options)
            ?? throw new InvalidOperationException("Seed practice-problems.json vazio.");

        using var projectStream = typeof(PracticeSeed).Assembly.GetManifestResourceStream("DevMania.Seed.PracticeProjects.json")
            ?? throw new InvalidOperationException("Seed practice-projects.json não encontrado nos recursos embutidos.");
        var projects = JsonSerializer.Deserialize<ProjectFile>(projectStream, options)?.Projects ?? [];

        var data = new SeedData([], [], [], [], []);
        foreach (var p in file.Problems)
        {
            var project = projects.GetValueOrDefault(p.Id.ToString());
            data.Problems.Add(new QuestProblem(p.Id, p.Title, p.Description, p.Kind, p.Difficulty, p.WeeklyLevel,
                p.Rules, p.Restrictions, p.Examples, ReviewStatus.Approved, p.Topic));

            for (var i = 0; i < p.Tests.Count; i++)
            {
                var test = p.Tests[i];
                var order = i + 1;
                data.Tests.Add(new QuestProblemTest(TestId(p.Id, order), p.Id, order,
                    test.Input.Raw(), test.Expected.Raw(), test.Hidden, project?.Module));
            }

            if (project is not null)
            {
                // Projeto é só JavaScript: o código inicial é o arquivo editável.
                data.Files.AddRange(project.Files.Select(f => new QuestProblemFile(p.Id, f.Path, f.Content, f.Editable)));
                var main = project.Files.First(f => f.Editable);
                data.Starters.Add(new QuestProblemStarter(p.Id, ProgrammingLanguage.JavaScript, p.Functions[ProgrammingLanguage.JavaScript], main.Content));
            }
            else
            {
                foreach (var (language, code) in p.Starters)
                {
                    data.Starters.Add(new QuestProblemStarter(p.Id, language, p.Functions[language], code));
                }
            }

            for (var i = 0; i < p.Hints.Count; i++)
            {
                data.Hints.Add(new QuestProblemHint(p.Id, i + 1, p.Hints[i]));
            }
        }

        return data;
    }
}
