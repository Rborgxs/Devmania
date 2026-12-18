namespace DevMania.Domain.Entities;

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

    public string Command { get; private set; } = string.Empty;

    public string Response { get; private set; } = string.Empty;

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
