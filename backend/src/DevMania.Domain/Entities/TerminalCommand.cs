namespace DevMania.Domain.Entities;

/// <summary>
/// Comando aceito pelo CMD da Prática, com a resposta pronta (tabela TerminalCommands, seção 10.6).
/// O CMD não é um terminal de verdade: qualquer comando fora desta lista é recusado.
/// </summary>
public class TerminalCommand
{
    public const int MaxCommandLength = 200;

    private TerminalCommand()
    {
    }

    public TerminalCommand(int id, string command, string response, bool matchPrefix = false)
    {
        Id = id;
        Command = Normalize(command);
        Response = response;
        MatchPrefix = matchPrefix;
    }

    public int Id { get; private set; }

    /// <summary>Comando normalizado (sem espaços nas pontas e com espaços internos simples).</summary>
    public string Command { get; private set; } = string.Empty;

    public string Response { get; private set; } = string.Empty;

    /// <summary>
    /// Quando verdadeiro, aceita o comando seguido de argumentos livres
    /// (por exemplo <c>git commit -m "mensagem"</c>).
    /// </summary>
    public bool MatchPrefix { get; private set; }

    public bool Matches(string input)
    {
        var normalized = Normalize(input);
        return MatchPrefix
            ? normalized == Command || normalized.StartsWith(Command + " ", StringComparison.Ordinal)
            : normalized == Command;
    }

    public static string Normalize(string input) =>
        string.Join(' ', (input ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
}
