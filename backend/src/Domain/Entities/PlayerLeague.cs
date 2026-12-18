using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Entities;

/// <summary>
/// Liga e divisão do jogador (tabela PlayerLeagues). O jogador novo começa sem liga até
/// terminar a colocação (seção 5.2).
/// </summary>
public class PlayerLeague
{
    private PlayerLeague()
    {
    }

    public Guid UserId { get; private set; }
    public League? League { get; private set; }
    public int? Division { get; private set; }
    public bool PlacementDone { get; private set; }

    public static PlayerLeague CreateUnplaced(Guid userId) => new() { UserId = userId };

    public void CompletePlacement(int points)
    {
        if (PlacementDone)
        {
            throw new InvalidOperationException("A colocação já foi concluída.");
        }

        (League, Division) = PlacementMapper.InitialDivision(points);
        PlacementDone = true;
    }

    /// <summary>
    /// Coloca o jogador numa divisão direto, sem colocação nem virada de semana. Só para a rota de
    /// teste do Development (<c>/dev/players/league</c>), que libera Fix e Style localmente.
    /// </summary>
    public void ForceDivision(League league, int division)
    {
        LeagueRules.EnsureValid(league, division);
        League = league;
        Division = division;
        PlacementDone = true;
    }

    /// <summary>
    /// Aplica o destino do fechamento da semana (seção 5.4): sobe ou desce uma divisão;
    /// <see cref="WeeklyOutcome.Stays"/> e <see cref="WeeklyOutcome.NotRanked"/> não mudam nada.
    /// Madeira 4 nunca desce (não há zona de rebaixamento em Madeira).
    /// </summary>
    public void ApplyWeeklyOutcome(WeeklyOutcome outcome)
    {
        if (League is not { } league || Division is not { } division)
        {
            throw new InvalidOperationException("O jogador ainda não tem liga.");
        }

        (League, Division) = outcome switch
        {
            WeeklyOutcome.Promoted => LeagueRules.Promote(league, division),
            WeeklyOutcome.Relegated => LeagueRules.Relegate(league, division),
            _ => (league, division)
        };
    }
}
