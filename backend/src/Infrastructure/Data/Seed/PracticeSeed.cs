using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Infrastructure.Data.Seed;

/// <summary>
/// Problemas iniciais da Prática (6 diárias, 2 por dificuldade, e 7 semanais, um por nível), lidos
/// do arquivo embutido <c>practice-problems.json</c>. Os valores esperados foram conferidos
/// rodando soluções de referência pelo harness de JavaScript.
/// </summary>
public static class PracticeSeed
{
    private static readonly Lazy<SeedData> Data = new(Load);

    public static IReadOnlyList<QuestProblem> Problems => Data.Value.Problems;
    public static IReadOnlyList<QuestProblemTest> Tests => Data.Value.Tests;
    public static IReadOnlyList<QuestProblemStarter> Starters => Data.Value.Starters;
    public static IReadOnlyList<QuestProblemHint> Hints => Data.Value.Hints;

    /// <summary>Id do teste: id do problema × 100 + ordem (o problema 101 tem os testes 10101 a 10106).</summary>
    public static int TestId(int problemId, int order) => problemId * 100 + order;

    private sealed record SeedData(
        List<QuestProblem> Problems,
        List<QuestProblemTest> Tests,
        List<QuestProblemStarter> Starters,
        List<QuestProblemHint> Hints);

    private sealed record ProblemFile(List<ProblemJson> Problems);

    private sealed record ProblemJson(
        int Id,
        QuestKind Kind,
        Difficulty? Difficulty,
        int? WeeklyLevel,
        string Title,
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

        var data = new SeedData([], [], [], []);
        foreach (var p in file.Problems)
        {
            data.Problems.Add(new QuestProblem(p.Id, p.Title, p.Description, p.Kind, p.Difficulty, p.WeeklyLevel,
                p.Rules, p.Restrictions, p.Examples, ReviewStatus.Approved));

            for (var i = 0; i < p.Tests.Count; i++)
            {
                var test = p.Tests[i];
                var order = i + 1;
                data.Tests.Add(new QuestProblemTest(TestId(p.Id, order), p.Id, order,
                    test.Input.GetRawText(), test.Expected.GetRawText(), test.Hidden));
            }

            foreach (var (language, code) in p.Starters)
            {
                data.Starters.Add(new QuestProblemStarter(p.Id, language, p.Functions[language], code));
            }

            for (var i = 0; i < p.Hints.Count; i++)
            {
                data.Hints.Add(new QuestProblemHint(p.Id, i + 1, p.Hints[i]));
            }
        }

        return data;
    }
}
