namespace DevMania.Domain.Enums;

/// <summary>Como a partida terminou.</summary>
public enum MatchEndReason
{
    /// <summary>Alguém venceu 2 rodadas.</summary>
    RoundsWon = 1,

    /// <summary>Um jogador desistiu.</summary>
    Forfeit = 2,

    /// <summary>Um jogador caiu e não voltou em 30 segundos (conta como desistência).</summary>
    Disconnected = 3,

    /// <summary>Partida anulada, sem vencedor.</summary>
    Annulled = 4,

    /// <summary>Colocação: as 3 rodadas foram jogadas.</summary>
    PlacementCompleted = 5
}
