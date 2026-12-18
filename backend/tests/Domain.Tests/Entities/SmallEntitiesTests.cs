using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Domain.Tests.Entities;

public class TerminalCommandTests
{
    [Theory]
    [InlineData("git status", true)]
    [InlineData("  git   status  ", true)]
    [InlineData("git status --short", false)]
    [InlineData("rm -rf /", false)]
    public void ExactCommand(string input, bool matches)
    {
        Assert.Equal(matches, new TerminalCommand(1, "git status", "ok").Matches(input));
    }

    [Theory]
    [InlineData("git commit -m \"feat: nova\"", true)]
    [InlineData("git commit -m", true)]
    [InlineData("git commit -mx", false)]
    public void PrefixCommand(string input, bool matches)
    {
        Assert.Equal(matches, new TerminalCommand(2, "git commit -m", "ok", matchPrefix: true).Matches(input));
    }
}

public class EmailVerificationCodeTests
{
    private static readonly DateTime Now = new(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void ExpiresAfter15Minutes()
    {
        var code = new EmailVerificationCode(Guid.NewGuid(), "a@b.com", "hash", Now);
        Assert.True(code.CanBeTried(Now.AddMinutes(14)));
        Assert.False(code.CanBeTried(Now.AddMinutes(15)));
    }

    [Fact]
    public void AllowsFiveAttempts()
    {
        var code = new EmailVerificationCode(Guid.NewGuid(), "a@b.com", "hash", Now);
        for (var i = 0; i < 5; i++)
        {
            Assert.True(code.CanBeTried(Now));
            code.RegisterFailedAttempt();
        }

        Assert.False(code.CanBeTried(Now));
    }

    [Fact]
    public void ConsumedCode_CannotBeUsedAgain()
    {
        var code = new EmailVerificationCode(Guid.NewGuid(), "a@b.com", "hash", Now);
        code.Consume(Now);
        Assert.NotNull(code.ConsumedAt);
        Assert.False(code.CanBeTried(Now));
    }
}

public class PlayerModeRatingTests
{
    private static readonly DateTime Now = new(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void NewPlayer_Has500InEachMode()
    {
        var ratings = PlayerModeRating.CreateInitial(Guid.NewGuid()).ToList();
        Assert.Equal(3, ratings.Count);
        Assert.All(ratings, r => Assert.Equal(500, r.Rating));
        Assert.Equal([GameMode.Fit, GameMode.Fix, GameMode.Style], ratings.Select(r => r.Mode));
    }

    [Fact]
    public void FirstRankedWin_UsesK100()
    {
        var rating = PlayerModeRating.CreateInitial(Guid.NewGuid()).First();
        var delta = rating.ApplyRankedResult(500, won: true, Now);

        Assert.Equal(50, delta);
        Assert.Equal(550, rating.Rating);
        Assert.Equal(1, rating.MatchesPlayed);
        Assert.Equal(Now, rating.LastPlayedAt);
    }
}
