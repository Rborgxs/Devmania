using DevMania.Domain.Enums;

namespace DevMania.Domain.Rules;

/// <summary>
/// Regras do Fix (seções 4.2 e 10.4, Apêndice A.9): quantos bugs e arquivos cada dificuldade tem e
/// quais linhas de um projeto podem virar bug.
/// </summary>
public static class FixLineRules
{
    /// <summary>Estoque de variantes prontas por projeto (o job gera o que faltar).</summary>
    public const int VariantsPerProject = 3;

    /// <summary>Linhas removidas: fácil 2, médio 3, difícil 5.</summary>
    public static int BugCount(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => 2,
        Difficulty.Medium => 3,
        Difficulty.Hard => 5,
        _ => throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, "Dificuldade desconhecida.")
    };

    /// <summary>Mínimo de arquivos do projeto: fácil 1, médio 2, difícil 3 (em pastas).</summary>
    public static int MinFiles(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => 1,
        Difficulty.Medium => 2,
        Difficulty.Hard => 3,
        _ => throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, "Dificuldade desconhecida.")
    };

    private static readonly string[] IneligiblePrefixes =
    [
        "//", "/*", "*", "import ", "export ", "module.exports", "exports.", "'use strict'", "\"use strict\""
    ];

    private static readonly char[] DanglingEnds = ['(', '[', ',', '+', '-', '*', '/', '?', ':', '=', '&', '|'];
    private static readonly char[] DanglingStarts = [')', ']', '.', ',', '?', ':', '+'];

    /// <summary>
    /// Se a linha pode ser removida como bug. Ficam de fora (seção 10.4): linhas vazias, comentários,
    /// imports e exports, e também as que abrem ou fecham blocos e as continuações de uma expressão
    /// em várias linhas. Tirar uma dessas quebraria a sintaxe do arquivo inteiro, e o bug viraria
    /// "nada compila" em vez de uma linha a corrigir.
    /// </summary>
    public static bool IsEligible(string line)
    {
        var text = line.Trim();
        if (text.Length == 0)
        {
            return false;
        }

        if (IneligiblePrefixes.Any(p => text.StartsWith(p, StringComparison.Ordinal)))
        {
            return false;
        }

        if (text.Contains('{') || text.Contains('}') || text.Contains("require(", StringComparison.Ordinal))
        {
            return false;
        }

        if (text.StartsWith("else", StringComparison.Ordinal) || text.StartsWith("case ", StringComparison.Ordinal)
            || text.StartsWith("default:", StringComparison.Ordinal))
        {
            return false;
        }

        return !DanglingEnds.Contains(text[^1]) && !DanglingStarts.Contains(text[0]);
    }
}
