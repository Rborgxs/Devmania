using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Infrastructure.Data.Seed;

/// <summary>
/// Banco inicial de problemas de duelo, lido do arquivo embutido <c>duel-problems.json</c>:
/// 7 ligas × 3 dificuldades × 6 problemas (ids liga×100 + dificuldade×10 + ordem, de 111 a 736) e
/// os 3 desafios da colocação (901 a 903). Cada problema tem 3 testes públicos e 3 ocultos, com os
/// esperados conferidos rodando soluções de referência pelo harness de JavaScript.
/// </summary>
public static class DuelSeed
{
    private static readonly Lazy<SeedData> Data = new(Load);

    public static IReadOnlyList<DuelProblem> Problems => Data.Value.Problems;
    public static IReadOnlyList<DuelProblemTest> Tests => Data.Value.Tests;
    public static IReadOnlyList<PlacementChallenge> PlacementChallenges => Data.Value.Placement;

    /// <summary>Id do teste: id do problema × 100 + ordem (o problema 111 tem os testes 11101 a 11106).</summary>
    public static int TestId(int problemId, int order) => problemId * 100 + order;

    private sealed record SeedData(List<DuelProblem> Problems, List<DuelProblemTest> Tests, List<PlacementChallenge> Placement);

    private sealed record ProblemFile(List<ProblemJson> Problems);

    private sealed record ProblemJson(
        int Id,
        League League,
        Difficulty Difficulty,
        bool IsPlacement,
        string Title,
        string FunctionName,
        string Description,
        string StarterCode,
        List<QuestExample> Examples,
        List<TestJson> Tests);

    private sealed record TestJson(JsonElement Input, JsonElement Expected, bool Hidden);

    private static SeedData Load()
    {
        using var stream = typeof(DuelSeed).Assembly.GetManifestResourceStream("DevMania.Seed.DuelProblems.json")
            ?? throw new InvalidOperationException("Seed duel-problems.json não encontrado nos recursos embutidos.");

        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
        var file = JsonSerializer.Deserialize<ProblemFile>(stream, options)
            ?? throw new InvalidOperationException("Seed duel-problems.json vazio.");

        var data = new SeedData([], [], []);
        foreach (var p in file.Problems)
        {
            data.Problems.Add(new DuelProblem(p.Id, p.Title, p.Description, p.FunctionName, p.StarterCode, p.Examples,
                p.League, p.Difficulty, p.IsPlacement, authorId: null, ReviewStatus.Approved));

            for (var i = 0; i < p.Tests.Count; i++)
            {
                var test = p.Tests[i];
                var order = i + 1;
                data.Tests.Add(new DuelProblemTest(TestId(p.Id, order), p.Id, order,
                    test.Input.GetRawText(), test.Expected.GetRawText(), test.Hidden));
            }
        }

        // Colocação: fácil (25), médio (50) e difícil (100 pontos), nessa ordem.
        var placement = file.Problems.Where(p => p.IsPlacement).OrderBy(p => p.Difficulty).ThenBy(p => p.Id).ToList();
        for (var i = 0; i < placement.Count; i++)
        {
            data.Placement.Add(new PlacementChallenge(i + 1, placement[i].Difficulty, placement[i].Id));
        }

        return data;
    }
}
