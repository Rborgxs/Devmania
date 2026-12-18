using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Application.Features.Players;

/// <summary>Liga e divisão do jogador logado.</summary>
public sealed record DevLeagueDto(League League, int Division, IReadOnlyList<GameMode> UnlockedModes);

/// <summary>
/// Coloca o jogador numa divisão direto, para testar Fix (desde Safira) e Style (desde Rubi) sem
/// subir de liga. A Api só expõe no Development e no ambiente Testing.
/// </summary>
public sealed class DevLeagueService(IPlayerRepository players, IUnitOfWork unitOfWork)
{
    public async Task<DevLeagueDto> SetAsync(Guid userId, League league, int division, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(league))
        {
            throw AppException.Validation("invalid_league", "Liga desconhecida.");
        }

        if (division < 1 || division > LeagueRules.DivisionCount(league))
        {
            throw AppException.Validation("invalid_division", $"{league} tem divisões de 1 a {LeagueRules.DivisionCount(league)}.");
        }

        var playerLeague = await players.GetLeagueAsync(userId, cancellationToken)
            ?? throw AppException.NotFound("player_not_found", "Jogador não encontrado.");

        playerLeague.ForceDivision(league, division);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new DevLeagueDto(league, division, LeagueRules.UnlockedModes(league));
    }
}
