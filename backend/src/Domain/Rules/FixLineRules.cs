using DevMania.Domain.Enums;

namespace DevMania.Domain.Rules;

public static class FixLineRules
{
    public const int VariantsPerProject = 3;

    public static int BugCount(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => 2,
        Difficulty.Medium => 3,
        Difficulty.Hard => 5,
        _ => throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, "Dificuldade desconhecida.")
    };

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
