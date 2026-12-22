using DevMania.Domain.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Tests.Rules;

public class StreakRulesTests
{
    private static readonly DateOnly Day = new(2026, 12, 17);

    [Fact]
    public void FirstActivity_StartsAtOne()
    {
        var streak = PlayerStreak.Start(Guid.NewGuid());
        Assert.False(streak.RecordActivity(Day));
        Assert.Equal((1, 1, Day), (streak.Current, streak.Best, streak.LastActiveDate));
    }

    [Fact]
    public void SameDay_CountsOnce()
    {
        var streak = PlayerStreak.Start(Guid.NewGuid());
        streak.RecordActivity(Day);
        streak.RecordActivity(Day);
        Assert.Equal(1, streak.Current);
    }

    [Fact]
    public void NextDay_Grows_SkippedDay_Resets_BestStays()
    {
        var streak = PlayerStreak.Start(Guid.NewGuid());
        streak.RecordActivity(Day);
        streak.RecordActivity(Day.AddDays(1));
        streak.RecordActivity(Day.AddDays(2));
        Assert.Equal(3, streak.Current);

        streak.RecordActivity(Day.AddDays(4));
        Assert.Equal((1, 3), (streak.Current, streak.Best));
    }

    [Fact]
    public void Reward_OnThe7thAnd14thDay_Only()
    {
        var streak = PlayerStreak.Start(Guid.NewGuid());
        var rewarded = Enumerable.Range(0, 15).Where(i => streak.RecordActivity(Day.AddDays(i))).Select(i => i + 1).ToList();
        Assert.Equal([7, 14], rewarded);

        // O 7º dia repetido não paga de novo.
        var again = PlayerStreak.Start(Guid.NewGuid());
        for (var i = 0; i < 7; i++) again.RecordActivity(Day.AddDays(i));
        Assert.False(again.RecordActivity(Day.AddDays(6)));
    }

    [Theory]
    [InlineData(0, 4)]
    [InlineData(1, 4)]
    [InlineData(2, 0)]
    public void Visible_DropsToZero_AfterAMissedDay(int daysLater, int expected)
    {
        var streak = PlayerStreak.Start(Guid.NewGuid());
        for (var i = 0; i < 4; i++) streak.RecordActivity(Day.AddDays(i));
        Assert.Equal(expected, streak.CurrentOn(Day.AddDays(3 + daysLater)));
    }
    // ---------- Próxima recompensa ----------

    [Theory]
    [InlineData(1, 6)]   // dia 1 hoje: faltam 6 para o dia 7
    [InlineData(5, 2)]
    [InlineData(6, 1)]
    [InlineData(7, 7)]   // acabou de ganhar hoje: a próxima é no dia 14
    [InlineData(12, 2)]
    public void NextReward_PlayedToday(int current, int daysAhead)
    {
        Assert.Equal(Day.AddDays(daysAhead), StreakRules.NextRewardDate(current, Day, Day));
    }

    [Theory]
    [InlineData(6, 0)]   // jogar hoje fecha o dia 7: a recompensa é hoje
    [InlineData(12, 1)]
    [InlineData(7, 6)]
    public void NextReward_PlayedYesterday_CountsTodayAsTheNextDay(int current, int daysAhead)
    {
        Assert.Equal(Day.AddDays(daysAhead), StreakRules.NextRewardDate(current, Day.AddDays(-1), Day));
    }

    [Fact]
    public void NextReward_BrokenStreak_StartsOverToday()
    {
        Assert.Equal(Day.AddDays(6), StreakRules.NextRewardDate(20, Day.AddDays(-3), Day));
        Assert.Equal(Day.AddDays(6), StreakRules.NextRewardDate(0, null, Day));
    }

    [Fact]
    public void NextReward_CrossesTheMonth()
    {
        var lastDay = new DateOnly(2026, 12, 30);
        Assert.Equal(new DateOnly(2027, 1, 2), StreakRules.NextRewardDate(4, lastDay, lastDay));
    }

}

public class SocialEntitiesTests
{
    private static readonly DateTime Now = new(2026, 12, 17, 15, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Friendship_PairIsOrdered_InBothDirections()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var ab = Friendship.Invite(a, b, Now);
        var ba = Friendship.Invite(b, a, Now);
        Assert.Equal((ab.UserLow, ab.UserHigh), (ba.UserLow, ba.UserHigh));
        Assert.Equal(FriendshipStatus.Pending, ab.Status);
    }

    [Fact]
    public void Friendship_SelfInvite_IsRejected()
    {
        var a = Guid.NewGuid();
        var ex = Assert.Throws<DomainException>(() => Friendship.Invite(a, a, Now));
        Assert.Equal("friend_self", ex.Code);
    }

    [Fact]
    public void Friendship_OnlyTheAddresseeAccepts_Once()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var invite = Friendship.Invite(a, b, Now);

        Assert.Equal("friend_invite_closed", Assert.Throws<DomainException>(() => invite.Accept(a, Now)).Code);
        invite.Accept(b, Now);
        Assert.Equal((FriendshipStatus.Accepted, (DateTime?)Now), (invite.Status, invite.RespondedAt));
        Assert.Throws<DomainException>(() => invite.Accept(b, Now));
    }

    [Fact]
    public void InboxMessage_TrimsLongText_AndMarksReadOnce()
    {
        var message = InboxMessage.Create(Guid.NewGuid(), InboxKind.Welcome, new string('t', 200), new string('b', 2000), Now);
        Assert.Equal((InboxMessage.TitleMaxLength, InboxMessage.BodyMaxLength), (message.Title.Length, message.Body.Length));

        message.MarkRead(Now);
        message.MarkRead(Now.AddHours(1));
        Assert.Equal(Now, message.ReadAt);
    }

    [Fact]
    public void Pet_CareNotice_AtMostOncePerGameDay()
    {
        var pet = PetState.Adopt(Guid.NewGuid(), 19, Now);
        var later = Now.AddHours(36);
        static DateOnly ToDay(DateTime utc) => DateOnly.FromDateTime(utc.AddHours(-3));

        Assert.False(pet.NeedsCareNotice(Now, ToDay(Now), ToDay));
        Assert.True(pet.NeedsCareNotice(later, ToDay(later), ToDay));

        pet.CareNoticeSent(later);
        Assert.False(pet.NeedsCareNotice(later.AddHours(2), ToDay(later.AddHours(2)), ToDay));
        Assert.True(pet.NeedsCareNotice(later.AddDays(1), ToDay(later.AddDays(1)), ToDay));
    }

}
