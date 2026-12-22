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

    // Dia em que a sequência fecha o próximo múltiplo de 7, jogando todo dia a partir de hoje.
    public static DateOnly NextRewardDate(int current, DateOnly? lastActive, DateOnly today)
    {
        if (lastActive == today)
        {
            var left = RewardEvery - current % RewardEvery;
            return today.AddDays(left);
        }

        // Ontem ou sequência quebrada: jogar hoje vira o dia current + 1 (ou o dia 1).
        var todayCount = lastActive == today.AddDays(-1) ? current + 1 : 1;
        return today.AddDays((RewardEvery - todayCount % RewardEvery) % RewardEvery);
    }
}
