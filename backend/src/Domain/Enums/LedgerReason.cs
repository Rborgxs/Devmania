namespace DevMania.Domain.Enums;

/// <summary>Motivo de um lançamento no livro-razão.</summary>
public enum LedgerReason
{
    SignupBonus = 1,
    QuestReward = 2,
    HintPurchase = 3,
    DuelReward = 4,
    ItemPurchase = 5,

    /// <summary>Crédito manual, só no ambiente Development (teste da loja).</summary>
    DevGrant = 6,

    /// <summary>Alimentar o pet no Veterinário (5 de ouro, Apêndice A.9).</summary>
    PetFood = 7,

    StreakReward = 8
}
