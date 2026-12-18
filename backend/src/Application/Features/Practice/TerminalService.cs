using DevMania.Application.Abstractions;
using DevMania.Application.Dtos;
using DevMania.Domain.Entities;

namespace DevMania.Application.Features.Practice;

public sealed class TerminalService(ITerminalCommandRepository commands)
{
    public async Task<TerminalCommandResponse> RunAsync(TerminalCommandRequest request, CancellationToken cancellationToken)
    {
        var input = TerminalCommand.Normalize(request.Command);
        var known = await commands.ListAsync(cancellationToken);

        // Comando exato tem prioridade sobre comando com argumentos livres.
        var match = known.FirstOrDefault(c => !c.MatchPrefix && c.Matches(input))
            ?? known.FirstOrDefault(c => c.MatchPrefix && c.Matches(input));

        return match is null
            ? new TerminalCommandResponse(input, false, $"Comando não reconhecido: {input}. Digite \"ajuda\" para ver os comandos disponíveis.")
            : new TerminalCommandResponse(input, true, match.Response);
    }
}
