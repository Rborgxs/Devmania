namespace DevMania.Domain.Enums;

/// <summary>Destino do jogador no fim da semana (seção 5.4).</summary>
public enum WeeklyOutcome
{
    /// <summary>Jogou menos que o mínimo de duelos: fica fora do ranking e permanece na divisão.</summary>
    NotRanked = 0,
    Promoted = 1,
    Stays = 2,
    Relegated = 3
}
