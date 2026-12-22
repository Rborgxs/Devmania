using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Domain.Tests.Entities;

public class InboxMessageTests
{
    private static readonly DateTime Now = new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void PlainMessage_HasNoDetails()
    {
        var message = InboxMessage.Create(Guid.NewGuid(), InboxKind.Welcome, "Oi", "Bem-vindo.", Now);

        Assert.Equal((null, null, null, null), ((int?)message.Amount, message.Currency, message.WeekOutcome, message.ItemId));
    }

    [Fact]
    public void WithReward_KeepsAmountAndCurrency()
    {
        var message = InboxMessage.Create(Guid.NewGuid(), InboxKind.TournamentPrize, "Torneio", "Prêmio.", Now).WithReward(25, Currency.Jewel);

        Assert.Equal((25, Currency.Jewel), (message.Amount, message.Currency));
    }

    [Fact]
    public void WithOutcomeAndItem_KeepTheirValues()
    {
        var week = InboxMessage.Create(Guid.NewGuid(), InboxKind.WeekResult, "Semana", "Subiu.", Now).WithOutcome(WeeklyOutcome.Promoted);
        var pet = InboxMessage.Create(Guid.NewGuid(), InboxKind.PetCare, "Pet", "Triste.", Now).WithItem(19);

        Assert.Equal(WeeklyOutcome.Promoted, week.WeekOutcome);
        Assert.Equal(19, pet.ItemId);
    }
}
