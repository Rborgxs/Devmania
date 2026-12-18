using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Application.Features.Social;

// Chamado dentro da transação de quem registra a atividade (quest entregue, duelo ranqueado fechado).
public sealed class StreakService(ISocialRepository social, IPlayerRepository players, ILedgerRepository ledger, GameCalendar calendar)
{
    public async Task RecordActivityAsync(Guid userId, CancellationToken cancellationToken)
    {
        var streak = await social.GetStreakAsync(userId, cancellationToken);
        if (streak is null)
        {
            streak = PlayerStreak.Start(userId);
            social.Add(streak);
        }

        if (!streak.RecordActivity(calendar.Today))
        {
            return;
        }

        var profile = await players.GetProfileAsync(userId, cancellationToken);
        if (profile is not null)
        {
            ledger.Add(profile.Post(Currency.Gold, StreakRules.RewardGold, LedgerReason.StreakReward, "Streak", streak.Current.ToString(),
                calendar.UtcNow));
        }
    }
}
