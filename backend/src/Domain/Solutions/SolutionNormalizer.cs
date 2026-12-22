using System.Security.Cryptography;
using System.Text;
using DevMania.Domain.Enums;

namespace DevMania.Domain.Solutions;

public sealed record CodeShape(string Normalized, string Hash, int Lines, bool NestedLoop, bool UsesFunctional);

// "Usuários fizeram semelhante": duas soluções são do mesmo grupo quando ficam iguais depois de tirar comentários e
// espaços e de trocar os nomes (variáveis, parâmetros, funções auxiliares) por v1, v2… na ordem em que aparecem.
// Ficam como estão: palavras reservadas, o nome da função pedida e o que vem depois de um ponto (propriedades e métodos).
public static class SolutionNormalizer
{
    private static readonly HashSet<string> JsKeywords =
    [
        "break", "case", "catch", "class", "const", "continue", "debugger", "default", "delete", "do", "else", "export", "extends",
        "false", "finally", "for", "function", "if", "import", "in", "instanceof", "let", "new", "null", "of", "return", "super",
        "switch", "this", "throw", "true", "try", "typeof", "undefined", "var", "void", "while", "yield", "async", "await", "static"
    ];

    private static readonly HashSet<string> PyKeywords =
    [
        "False", "None", "True", "and", "as", "assert", "async", "await", "break", "class", "continue", "def", "del", "elif", "else",
        "except", "finally", "for", "from", "global", "if", "import", "in", "is", "lambda", "nonlocal", "not", "or", "pass", "raise",
        "return", "try", "while", "with", "yield"
    ];

    private static readonly HashSet<string> CsKeywords =
    [
        "abstract", "as", "base", "bool", "break", "case", "catch", "char", "class", "const", "continue", "decimal", "default",
        "do", "double", "else", "enum", "false", "finally", "float", "for", "foreach", "if", "in", "int", "interface", "internal",
        "is", "long", "new", "null", "object", "out", "override", "private", "protected", "public", "readonly", "ref", "return",
        "sealed", "static", "string", "struct", "switch", "this", "throw", "true", "try", "typeof", "using", "var", "virtual", "void",
        "while", "var", "yield", "namespace", "params", "uint", "ulong", "byte", "short"
    ];

    private static readonly HashSet<string> LoopWords = ["for", "foreach", "while", "do"];
    private static readonly HashSet<string> FunctionalWords = ["map", "filter", "reduce", "flatMap", "some", "every", "Select", "Where", "Aggregate"];

    public static CodeShape Analyze(string code, ProgrammingLanguage language, string functionName)
    {
        var keywords = language switch
        {
            ProgrammingLanguage.Python => PyKeywords,
            ProgrammingLanguage.CSharp => CsKeywords,
            _ => JsKeywords
        };

        var tokens = Tokenize(code ?? string.Empty, language);
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        var output = new List<string>(tokens.Count);
        var usesFunctional = false;
        string? previous = null;

        foreach (var token in tokens)
        {
            var text = token.Text;
            if (token.Kind == TokenKind.Identifier)
            {
                var afterDot = previous == ".";
                if (afterDot && FunctionalWords.Contains(text))
                {
                    usesFunctional = true;
                }

                if (!afterDot && !keywords.Contains(text) && text != functionName)
                {
                    if (!names.TryGetValue(text, out var renamed))
                    {
                        renamed = $"v{names.Count + 1}";
                        names[text] = renamed;
                    }

                    text = renamed;
                }
            }

            output.Add(text);
            previous = token.Text;
        }

        var normalized = string.Join(' ', output);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized))).ToLowerInvariant();
        var lines = (code ?? string.Empty).Split('\n').Count(l => l.Trim().Length > 0);
        return new CodeShape(normalized, hash, lines, HasNestedLoop(tokens, language), usesFunctional);
    }

    // Um laço que começa dentro do corpo de outro (pelas chaves, ou pela indentação no Python).
    private static bool HasNestedLoop(IReadOnlyList<Token> tokens, ProgrammingLanguage language)
    {
        var loopDepths = new Stack<int>();
        var depth = 0;
        var pendingLoop = false;

        foreach (var token in tokens)
        {
            if (language == ProgrammingLanguage.Python)
            {
                if (token.Kind == TokenKind.Indent)
                {
                    depth = token.Text.Length;
                    while (loopDepths.Count > 0 && depth <= loopDepths.Peek()) loopDepths.Pop();
                }
                else if (token.Kind == TokenKind.Identifier && LoopWords.Contains(token.Text))
                {
                    if (loopDepths.Count > 0) return true;
                    loopDepths.Push(depth);
                }

                continue;
            }

            if (token.Kind == TokenKind.Identifier && LoopWords.Contains(token.Text))
            {
                if (loopDepths.Count > 0) return true;
                pendingLoop = true;
            }
            else if (token.Text == "{")
            {
                depth++;
                if (pendingLoop)
                {
                    loopDepths.Push(depth);
                    pendingLoop = false;
                }
            }
            else if (token.Text == "}")
            {
                if (loopDepths.Count > 0 && loopDepths.Peek() == depth) loopDepths.Pop();
                depth--;
            }
        }

        return false;
    }

    private enum TokenKind
    {
        Identifier,
        Number,
        String,
        Symbol,
        Indent
    }

    private sealed record Token(TokenKind Kind, string Text);

    private static List<Token> Tokenize(string code, ProgrammingLanguage language)
    {
        var tokens = new List<Token>();
        var python = language == ProgrammingLanguage.Python;
        var lineStart = true;
        var i = 0;

        while (i < code.Length)
        {
            var c = code[i];

            if (c == '\n')
            {
                lineStart = true;
                i++;
                continue;
            }

            if (lineStart && python)
            {
                var start = i;
                while (i < code.Length && (code[i] == ' ' || code[i] == '\t')) i++;
                if (i < code.Length && code[i] != '\n' && code[i] != '#' && code[i] != '\r')
                {
                    tokens.Add(new Token(TokenKind.Indent, new string(' ', code[start..i].Replace("\t", "    ").Length)));
                }

                lineStart = false;
                continue;
            }

            lineStart = false;

            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }

            // Comentários.
            if (python && c == '#')
            {
                while (i < code.Length && code[i] != '\n') i++;
                continue;
            }

            if (!python && c == '/' && i + 1 < code.Length && code[i + 1] == '/')
            {
                while (i < code.Length && code[i] != '\n') i++;
                continue;
            }

            if (!python && c == '/' && i + 1 < code.Length && code[i + 1] == '*')
            {
                var end = code.IndexOf("*/", i + 2, StringComparison.Ordinal);
                i = end < 0 ? code.Length : end + 2;
                continue;
            }

            // Textos ficam como estão.
            if (c is '"' or '\'' or '`')
            {
                var start = i++;
                while (i < code.Length && code[i] != c)
                {
                    if (code[i] == '\\') i++;
                    i++;
                }

                i = Math.Min(code.Length, i + 1);
                tokens.Add(new Token(TokenKind.String, code[start..i]));
                continue;
            }

            if (char.IsLetter(c) || c is '_' or '$')
            {
                var start = i;
                while (i < code.Length && (char.IsLetterOrDigit(code[i]) || code[i] is '_' or '$')) i++;
                tokens.Add(new Token(TokenKind.Identifier, code[start..i]));
                continue;
            }

            if (char.IsDigit(c))
            {
                var start = i;
                while (i < code.Length && (char.IsLetterOrDigit(code[i]) || code[i] == '.')) i++;
                tokens.Add(new Token(TokenKind.Number, code[start..i]));
                continue;
            }

            tokens.Add(new Token(TokenKind.Symbol, c.ToString()));
            i++;
        }

        return tokens;
    }
}
