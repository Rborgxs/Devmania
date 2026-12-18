using System.Text.Json;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Entities;

/// <summary>
/// Projeto correto do Fix (tabela FixProjects, seção 11.3): arquivos e testes. As partidas usam
/// variantes dele com linhas removidas. A dificuldade vem do tamanho do projeto (Apêndice A.9).
/// </summary>
public class FixProject
{
    public const int TitleMaxLength = 120;

    private FixProject()
    {
    }

    public FixProject(int id, string title, string description, Difficulty difficulty, League league)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"O título deve ter de 1 a {TitleMaxLength} caracteres.", nameof(title));
        }

        Id = id;
        Title = title;
        Description = description;
        Difficulty = difficulty;
        League = league;
    }

    public int Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public Difficulty Difficulty { get; private set; }

    /// <summary>Liga mais baixa em que o projeto aparece (o sorteio prefere a liga da partida).</summary>
    public League League { get; private set; }

    public List<FixProjectFile> Files { get; private set; } = [];
    public List<FixProjectTest> Tests { get; private set; } = [];

    public IReadOnlyDictionary<string, string> FileMap() =>
        Files.OrderBy(f => f.Path, StringComparer.Ordinal).ToDictionary(f => f.Path, f => f.Content, StringComparer.Ordinal);
}

/// <summary>Arquivo de um projeto do Fix. O caminho é relativo à raiz (ex.: "src/carrinho.js").</summary>
public class FixProjectFile
{
    public const int PathMaxLength = 120;

    private FixProjectFile()
    {
    }

    public FixProjectFile(int projectId, string path, string content)
    {
        ProjectId = projectId;
        Path = path;
        Content = content;
    }

    public int ProjectId { get; private set; }
    public string Path { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
}

/// <summary>
/// Teste de um projeto do Fix (desvio do Apêndice A.3): chama a função <see cref="FunctionName"/>
/// exportada pelo módulo <see cref="Module"/> com a entrada e compara com o esperado.
/// </summary>
public class FixProjectTest
{
    private FixProjectTest()
    {
    }

    public FixProjectTest(int id, int projectId, int order, string module, string functionName, string inputJson, string expectedJson)
    {
        Id = id;
        ProjectId = projectId;
        Order = order;
        Module = module;
        FunctionName = functionName;
        InputJson = inputJson;
        ExpectedJson = expectedJson;
    }

    public int Id { get; private set; }
    public int ProjectId { get; private set; }
    public int Order { get; private set; }
    public string Module { get; private set; } = string.Empty;
    public string FunctionName { get; private set; } = string.Empty;
    public string InputJson { get; private set; } = string.Empty;
    public string ExpectedJson { get; private set; } = string.Empty;
}

/// <summary>Um bug de uma variante: a linha removida e os testes que ela quebra sozinha.</summary>
/// <param name="Line">Número da linha no arquivo original, a partir de 1.</param>
public sealed record FixBug(string Path, int Line, string Text, IReadOnlyList<int> TestIds);

/// <summary>
/// Variante gerada de um projeto (tabela FixVariants, seção 10.4): as linhas removidas e o mapa
/// "bug → testes que ele quebra". A correção é medida pelos testes, não pelo texto da linha.
/// </summary>
public class FixVariant
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private FixVariant()
    {
    }

    public int Id { get; private set; }
    public int ProjectId { get; private set; }
    public Difficulty Difficulty { get; private set; }

    /// <summary>[{ path, line, text, testIds }], um por bug.</summary>
    public string BugsJson { get; private set; } = "[]";

    public DateTime CreatedAt { get; private set; }

    public static FixVariant Create(int projectId, Difficulty difficulty, IReadOnlyList<FixBug> bugs, DateTime nowUtc)
    {
        if (bugs.Count == 0)
        {
            throw new ArgumentException("A variante precisa de pelo menos um bug.", nameof(bugs));
        }

        if (bugs.Any(b => b.TestIds.Count == 0))
        {
            throw new ArgumentException("Todo bug precisa quebrar pelo menos um teste (seção 10.4).", nameof(bugs));
        }

        if (bugs.GroupBy(b => (b.Path, b.Line)).Any(g => g.Count() > 1))
        {
            throw new ArgumentException("A mesma linha não pode ser dois bugs.", nameof(bugs));
        }

        return new FixVariant
        {
            ProjectId = projectId,
            Difficulty = difficulty,
            BugsJson = JsonSerializer.Serialize(bugs, Json),
            CreatedAt = nowUtc
        };
    }

    public IReadOnlyList<FixBug> Bugs() => JsonSerializer.Deserialize<List<FixBug>>(BugsJson, Json) ?? [];

    /// <summary>Os arquivos do projeto sem as linhas dos bugs: o que o jogador recebe na rodada.</summary>
    public IReadOnlyDictionary<string, string> ApplyTo(IReadOnlyDictionary<string, string> files) => RemoveLines(files, Bugs());

    /// <summary>Tira as linhas indicadas (números do arquivo original), mantendo as quebras de linha do arquivo.</summary>
    public static IReadOnlyDictionary<string, string> RemoveLines(IReadOnlyDictionary<string, string> files, IEnumerable<FixBug> bugs)
    {
        var byFile = bugs.GroupBy(b => b.Path).ToDictionary(g => g.Key, g => g.Select(b => b.Line).ToHashSet());
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (path, content) in files)
        {
            if (!byFile.TryGetValue(path, out var lines))
            {
                result[path] = content;
                continue;
            }

            var newline = content.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
            var kept = SplitLines(content).Where((_, index) => !lines.Contains(index + 1));
            result[path] = string.Join(newline, kept);
        }

        return result;
    }

    public static string[] SplitLines(string content) => content.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');

    /// <summary>
    /// Bugs corrigidos num envio: os bugs com todos os seus testes passando (seção 10.4). A rodada
    /// só é vencida com todos os testes do projeto verdes.
    /// </summary>
    public static int CountSolved(IEnumerable<FixBug> bugs, IReadOnlySet<int> passedTestIds) =>
        bugs.Count(b => b.TestIds.All(passedTestIds.Contains));
}

/// <summary>Uma linha candidata a bug, com o número no arquivo original.</summary>
public sealed record FixLine(string Path, int Line, string Text);

public static class FixProjectLines
{
    /// <summary>Linhas elegíveis de todos os arquivos (<see cref="FixLineRules.IsEligible"/>).</summary>
    public static IReadOnlyList<FixLine> Eligible(IReadOnlyDictionary<string, string> files) =>
        files.OrderBy(f => f.Key, StringComparer.Ordinal)
            .SelectMany(f => FixVariant.SplitLines(f.Value).Select((text, index) => new FixLine(f.Key, index + 1, text)))
            .Where(l => FixLineRules.IsEligible(l.Text))
            .ToList();
}
