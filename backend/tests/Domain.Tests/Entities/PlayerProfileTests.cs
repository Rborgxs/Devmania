using DevMania.Domain.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Domain.Tests.Entities;

public class PlayerProfileTests
{
    private static readonly DateTime Now = new(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);

    private static PlayerProfile NewProfile() => PlayerProfile.Create(Guid.NewGuid(), "Arthur", 1, Now);

    [Fact]
    public void NewProfile_StartsWithZeroAndVersionZero()
    {
        var profile = NewProfile();
        Assert.Equal(0, profile.GoldBalance);
        Assert.Equal(0, profile.Version);
        Assert.Equal(ProgrammingLanguage.JavaScript, profile.PreferredLanguage);
    }

    [Fact]
    public void SignupBonus_Credits50GoldThroughTheLedger()
    {
        var profile = NewProfile();
        var entry = profile.GrantSignupBonus(Now);

        Assert.Equal(50, profile.GoldBalance);
        Assert.Equal(50, entry.Amount);
        Assert.Equal(50, entry.BalanceAfter);
        Assert.Equal(LedgerReason.SignupBonus, entry.Reason);
        Assert.Equal(profile.UserId, entry.UserId);
        Assert.Equal(1, profile.Version);
    }

    [Fact]
    public void Debit_ReducesBalanceAndBumpsVersion()
    {
        var profile = NewProfile();
        profile.GrantSignupBonus(Now);

        var entry = profile.Post(Currency.Gold, -5, LedgerReason.HintPurchase, "Quest", "7", Now);

        Assert.Equal(45, profile.GoldBalance);
        Assert.Equal(-5, entry.Amount);
        Assert.Equal(45, entry.BalanceAfter);
        Assert.Equal(2, profile.Version);
    }

    [Fact]
    public void Debit_BeyondBalance_IsRefusedAndChangesNothing()
    {
        var profile = NewProfile();
        profile.GrantSignupBonus(Now);

        var ex = Assert.Throws<InsufficientFundsException>(() =>
            profile.Post(Currency.Gold, -51, LedgerReason.HintPurchase, null, null, Now));

        Assert.Equal("insufficient_funds", ex.Code);
        Assert.Equal(50, profile.GoldBalance);
        Assert.Equal(1, profile.Version);
    }

    [Fact]
    public void JewelsAndGold_HaveSeparateBalances()
    {
        var profile = NewProfile();
        profile.GrantSignupBonus(Now);
        Assert.Throws<InsufficientFundsException>(() =>
            profile.Post(Currency.Jewel, -1, LedgerReason.HintPurchase, null, null, Now));
        Assert.Equal(0, profile.JewelBalance);
    }

    [Fact]
    public void ZeroAmount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            NewProfile().Post(Currency.Gold, 0, LedgerReason.QuestReward, null, null, Now));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12345678901234567890123456789012345678901")] // 41 caracteres
    public void Rename_InvalidName_Throws(string name)
    {
        Assert.Throws<DomainException>(() => NewProfile().Rename(name));
    }

    [Fact]
    public void UpdateBio_TrimsAndClearsBlank()
    {
        var profile = NewProfile();
        profile.UpdateBio("  Dev de dia, mago à noite  ");
        Assert.Equal("Dev de dia, mago à noite", profile.Bio);
        profile.UpdateBio("   ");
        Assert.Null(profile.Bio);
    }
}
