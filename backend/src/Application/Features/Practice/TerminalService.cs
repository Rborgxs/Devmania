using DevMania.Application.Abstractions;
using DevMania.Application.Dtos;
using DevMania.Domain.Entities;

namespace DevMania.Application.Features.Practice;

/// <summary>
/// CMD da Prática (seção 10.6): não é um terminal de verdade. Só aceita os comandos cadastrados e
/// devolve a resposta pronta; qualquer outro é recusado.
/// </summary>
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
