using DevMania.Application.Abstractions;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Tournaments;

namespace DevMania.Application.Features.Tournaments;

// Fim de um duelo do torneio: grava o vencedor na chave, na mesma transação do fechamento. Anulado, o par volta para o Pronto.
public sealed class TournamentMatchListener(ITournamentRepository tournaments) : IMatchFinishedListener
{
    public async Task MatchFinishedAsync(Match match, Guid? winnerId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        if (match.Kind != MatchKind.Tournament)
        {
            return;
        }

        var bracketMatch = await tournaments.GetByDuelAsync(match.Id, cancellationToken);
        if (bracketMatch is null || bracketMatch.IsResolved)
        {
            return;
        }

        if (winnerId is { } winner && bracketMatch.Has(winner))
        {
            bracketMatch.Resolve(TournamentMatchResult.Played, winner, nowUtc);
        }
        else
        {
            bracketMatch.ResetAfterAnnul();
        }
    }
}
