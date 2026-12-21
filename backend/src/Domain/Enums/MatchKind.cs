namespace DevMania.Domain.Enums;

public enum MatchKind
{
    Ranked = 1,
    Placement = 2,
    Tournament = 3,

    // Duelo entre membros da guilda: sem rating, bits nem ouro.
    Friendly = 4
}
