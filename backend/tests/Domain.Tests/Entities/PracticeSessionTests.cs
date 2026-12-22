using DevMania.Domain.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Solutions;
using DevMania.Domain.Enums;

namespace DevMania.Domain.Tests.Entities;

public class QuestSessionTests
{
    private static readonly DateTime Start = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Pause_FreezesTheTime_AndResumeContinuesFromThere()
    {
        var session = new QuestSession(Guid.NewGuid(), 1, Start);
        Assert.True(session.Running);
        Assert.Equal(TimeSpan.FromMinutes(2), session.Elapsed(Start.AddMinutes(2)));

        session.Pause(Start.AddMinutes(2));
        Assert.False(session.Running);
        Assert.Equal(TimeSpan.FromMinutes(2), session.Elapsed(Start.AddMinutes(30)));

        session.Resume(Start.AddMinutes(30));
        Assert.Equal(TimeSpan.FromMinutes(3), session.Elapsed(Start.AddMinutes(31)));
    }

    [Fact]
    public void PauseAndResume_AreIdempotent()
    {
        var session = new QuestSession(Guid.NewGuid(), 1, Start);
        session.Pause(Start.AddMinutes(1));
        session.Pause(Start.AddMinutes(5));
        Assert.Equal(60_000, session.AccumulatedMs);

        session.Resume(Start.AddMinutes(6));
        session.Resume(Start.AddMinutes(8));
        Assert.Equal(TimeSpan.FromMinutes(5), session.Elapsed(Start.AddMinutes(10)));
    }
}

public class SolutionCommentTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyComment_IsRefused(string text) =>
        Assert.Equal("empty_comment", Assert.Throws<DomainException>(() => SolutionComment.Create(Guid.NewGuid(), Guid.NewGuid(), text, DateTime.UtcNow)).Code);

    [Fact]
    public void UpTo500Characters()
    {
        Assert.Equal(500, SolutionComment.Create(Guid.NewGuid(), Guid.NewGuid(), new string('a', 500), DateTime.UtcNow).Text.Length);
        Assert.Equal("comment_too_long",
            Assert.Throws<DomainException>(() => SolutionComment.Create(Guid.NewGuid(), Guid.NewGuid(), new string('a', 501), DateTime.UtcNow)).Code);
    }

    [Fact]
    public void Solution_KeepsTheFirstAttemptsAndTime_WhenReplaced()
    {
        var solution = new QuestSolution(Guid.NewGuid(), 1, ProgrammingLanguage.JavaScript, "a", new string('0', 64), 3, 90_000, DateTime.UtcNow);
        solution.Replace("b", new string('1', 64), DateTime.UtcNow.AddMinutes(1));
        Assert.Equal(("b", 3, 90_000L), (solution.Code, solution.Attempts, solution.DurationMs));
    }
}
