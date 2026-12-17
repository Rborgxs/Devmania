using DevMania.Domain.Rules;

namespace DevMania.Domain.Tests.Rules;

public class KFactorPolicyTests
{
    [Theory]
    [InlineData(0)] // 1ª partida ranqueada do modo
    [InlineData(1)]
    [InlineData(2)] // 3ª partida
    public void FirstThreeRankedMatches_UseK100(int playedBefore)
    {
        Assert.Equal(100, KFactorPolicy.Decide(playedBefore, null, 0).K);
    }

    [Theory]
    [InlineData(3)]  // 4ª partida
    [InlineData(14)] // 15ª partida
    public void Matches4To15_UseK40(int playedBefore)
    {
        Assert.Equal(40, KFactorPolicy.Decide(playedBefore, 1, 0).K);
    }

    [Fact]
    public void StablePlayer_UsesK16()
    {
        Assert.Equal(new KFactorDecision(16, 0), KFactorPolicy.Decide(15, 2, 0));
    }

    [Fact]
    public void ReturningAfter14Days_UsesK32AndStartsFiveMatchBoost()
    {
        var decision = KFactorPolicy.Decide(40, 14, 0);
        Assert.Equal(new KFactorDecision(32, 4), decision);
    }

    [Fact]
    public void ReturningBoost_LastsExactlyFiveMatches()
    {
        var boost = KFactorPolicy.Decide(40, 30, 0).InactivityBoostLeftAfter;
        var ks = new List<int> { 32 };

        for (var i = 0; i < 5; i++)
        {
            var decision = KFactorPolicy.Decide(41 + i, 0, boost);
            ks.Add(decision.K);
            boost = decision.InactivityBoostLeftAfter;
        }

        Assert.Equal([32, 32, 32, 32, 32, 16], ks);
    }

    [Fact]
    public void Inactivity13Days_DoesNotTriggerBoost()
    {
        Assert.Equal(16, KFactorPolicy.Decide(40, 13, 0).K);
    }

    [Fact]
    public void CalibrationIsCheckedBeforeInactivity()
    {
        Assert.Equal(40, KFactorPolicy.Decide(5, 60, 0).K);
    }

    [Fact]
    public void NegativeInputs_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => KFactorPolicy.Decide(-1, null, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => KFactorPolicy.Decide(0, null, -1));
    }
}
