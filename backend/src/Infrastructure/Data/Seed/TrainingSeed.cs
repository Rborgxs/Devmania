using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Domain.Academy;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Infrastructure.Data.Seed;

// Os 36 problemas da Academia (6 assuntos × 3 dificuldades × 2), em JavaScript.
public static class TrainingSeed
{
    private static readonly Lazy<(List<TrainingProblem> Problems, List<TrainingProblemTest> Tests)> Data = new(Load);

    public static IReadOnlyList<TrainingProblem> Problems => Data.Value.Problems;
    public static IReadOnlyList<TrainingProblemTest> Tests => Data.Value.Tests;

    public static int TestId(int problemId, int order) => problemId * 100 + order;

    private sealed record ProblemFile(List<ProblemJson> Problems);

    private sealed record ProblemJson(int Id, Topic Topic, Difficulty Difficulty, string Title, string Description,
        string FunctionName, string Starter, List<QuestExample> Examples, List<TestJson> Tests, List<string>? Hints);

    private sealed record TestJson(JsonElement Input, JsonElement Expected, bool Hidden);

    private static (List<TrainingProblem>, List<TrainingProblemTest>) Load()
    {
        using var stream = typeof(TrainingSeed).Assembly.GetManifestResourceStream("DevMania.Seed.TrainingProblems.json")
            ?? throw new InvalidOperationException("Seed training-problems.json não encontrado nos recursos embutidos.");

        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
        var file = JsonSerializer.Deserialize<ProblemFile>(stream, options)
            ?? throw new InvalidOperationException("Seed training-problems.json vazio.");

        var problems = new List<TrainingProblem>();
        var tests = new List<TrainingProblemTest>();
        foreach (var p in file.Problems)
        {
            problems.Add(new TrainingProblem(p.Id, p.Topic, p.Difficulty, p.Title, p.Description, p.FunctionName, p.Starter, p.Examples, p.Hints));
            for (var i = 0; i < p.Tests.Count; i++)
            {
                var test = p.Tests[i];
                tests.Add(new TrainingProblemTest(TestId(p.Id, i + 1), p.Id, i + 1, test.Input.Raw(), test.Expected.Raw(), test.Hidden));
            }
        }

        return (problems, tests);
    }
}
