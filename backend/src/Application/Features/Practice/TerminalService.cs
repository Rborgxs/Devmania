using DevMania.Application.Abstractions;
using DevMania.Application.Dtos;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Features.Practice;

// Terminal da Prática: só os comandos da lista branca (nunca um shell de verdade). ls e cat olham a quest aberta.
public sealed class TerminalService(ITerminalCommandRepository commands, IQuestRepository quests)
{
    public const string NotAllowed = "comando não permitido nesta prática";

    public async Task<TerminalCommandResponse> RunAsync(Guid userId, TerminalCommandRequest request, CancellationToken cancellationToken)
    {
        var input = TerminalCommand.Normalize(request.Command);

        if (request.QuestId is { } questId && (input == "ls" || input.StartsWith("cat ", StringComparison.Ordinal)))
        {
            var files = await QuestFilesAsync(questId, cancellationToken);
            if (files is not null)
            {
                if (input == "ls")
                {
                    return new TerminalCommandResponse(input, true, string.Join("  ", files.Keys.Order(StringComparer.Ordinal)));
                }

                var name = input[4..].Trim().TrimStart('.', '/');
                return files.TryGetValue(name, out var content)
                    ? new TerminalCommandResponse(input, true, content.TrimEnd())
                    : new TerminalCommandResponse(input, false, $"cat: {name}: arquivo não encontrado");
            }
        }

        var known = await commands.ListAsync(cancellationToken);

        // Comando exato tem prioridade sobre comando com argumentos livres.
        var match = known.FirstOrDefault(c => !c.MatchPrefix && c.Matches(input))
            ?? known.FirstOrDefault(c => c.MatchPrefix && c.Matches(input));

        return match is null
            ? new TerminalCommandResponse(input, false, NotAllowed)
            : new TerminalCommandResponse(input, true, match.Response);
    }

    // Os arquivos originais da quest: os do projeto, ou "solucao.<ext>" com o código inicial em JavaScript.
    private async Task<IReadOnlyDictionary<string, string>?> QuestFilesAsync(int questId, CancellationToken cancellationToken)
    {
        var problem = (await quests.GetWithProblemAsync(questId, cancellationToken))?.Problem;
        if (problem is null)
        {
            return null;
        }

        if (problem.IsProject)
        {
            return problem.Files.ToDictionary(f => f.Path, f => f.Content);
        }

        var starter = problem.Starters.FirstOrDefault(s => s.Language == ProgrammingLanguage.JavaScript) ?? problem.Starters.FirstOrDefault();
        return starter is null ? new Dictionary<string, string>() : new Dictionary<string, string> { ["solucao.js"] = starter.StarterCode };
    }
}
