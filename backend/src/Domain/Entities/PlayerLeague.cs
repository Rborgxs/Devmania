using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Entities;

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

    public void ForceDivision(League league, int division)
    {
        LeagueRules.EnsureValid(league, division);
        League = league;
        Division = division;
        PlacementDone = true;
    }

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
