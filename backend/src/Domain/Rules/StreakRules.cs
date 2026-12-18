namespace DevMania.Domain.Rules;

// Ofensiva: dias seguidos (fuso do jogo) com quest resolvida ou duelo ranqueado. 20 de ouro a cada 7 dias.
public static class StreakRules
{
    public const int RewardEvery = 7;
    public const int RewardGold = 20;

    public static int Advance(int current, DateOnly? lastActive, DateOnly today)
    {
        if (lastActive == today) return current;
        return lastActive == today.AddDays(-1) ? current + 1 : 1;
    }

    // Quem pulou um dia aparece com 0 até jogar de novo.
    public static int Visible(int current, DateOnly? lastActive, DateOnly today) =>
        lastActive is { } last && last >= today.AddDays(-1) ? current : 0;

    public static bool EarnsReward(int previous, int current) => current != previous && current % RewardEvery == 0;
}
