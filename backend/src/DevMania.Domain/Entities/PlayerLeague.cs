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
}
