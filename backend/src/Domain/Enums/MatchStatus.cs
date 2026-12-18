namespace DevMania.Domain.Enums;

public enum MatchStatus
{
    InProgress = 1,
    Finished = 2,

    /// <summary>Partida sem efeito no rating (por exemplo, os dois sumiram depois de um reinício do servidor).</summary>
    Annulled = 3
}
