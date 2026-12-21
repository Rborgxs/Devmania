using DevMania.Domain.Enums;
using DevMania.Domain.Mentor;

namespace DevMania.Domain.Tests.Rules;

public class MentorRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);

    private static PlayerTopicStat Stat(Topic topic, int attempts, int successes, DateTime? last = null, int syntax = 0, int runtime = 0,
        int timeout = 0, int wrong = 0, long avgMs = 60000)
    {
        var stat = new PlayerTopicStat(Guid.NewGuid(), topic);
        stat.Apply(new TopicAggregate(topic, attempts, successes, avgMs, last ?? Now, syntax, runtime, timeout, wrong), Now);
        return stat;
    }

    [Fact]
    public void Aggregate_CountsOnlyTheLast30Days_ButKeepsTheLastPractice()
    {
        var samples = new[]
        {
            new AttemptSample(Topic.Arrays, true, ErrorType.None, 1000, Now.AddDays(-1)),
            new AttemptSample(Topic.Arrays, false, ErrorType.Syntax, 3000, Now.AddDays(-2)),
            new AttemptSample(Topic.Arrays, false, ErrorType.Timeout, 5000, Now.AddDays(-40)),
            new AttemptSample(Topic.Strings, false, ErrorType.WrongAnswer, 2000, Now.AddDays(-60))
        };

        var aggregates = MentorRules.Aggregate(samples, Now);

        var arrays = aggregates.Single(a => a.Topic == Topic.Arrays);
        Assert.Equal((2, 1, 2000L, 1, 0), (arrays.Attempts, arrays.Successes, arrays.AvgDurationMs, arrays.SyntaxErrors, arrays.TimeoutErrors));
        Assert.Equal(Now.AddDays(-1), arrays.LastPracticedAt);

        var strings = aggregates.Single(a => a.Topic == Topic.Strings);
        Assert.Equal((0, 0L, Now.AddDays(-60)), (strings.Attempts, strings.AvgDurationMs, strings.LastPracticedAt));
    }

    [Fact]
    public void WithoutPractice_TheOnlyAdviceIsToStart()
    {
        Assert.Equal([new MentorAdvice(AdviceKind.Start, null)], MentorRules.Advise([], Now));
    }

    [Fact]
    public void WeakTopics_ComeFirst_FromTheWorstAccuracy()
    {
        var advice = MentorRules.Advise([Stat(Topic.Arrays, 10, 5), Stat(Topic.Recursion, 10, 2), Stat(Topic.Math, 10, 9)], Now);

        Assert.Equal(new MentorAdvice(AdviceKind.Train, Topic.Recursion), advice[0]);
        Assert.Equal(new MentorAdvice(AdviceKind.Train, Topic.Arrays), advice[1]);
    }

    [Fact]
    public void FewAttempts_DoNotMakeATopicWeak()
    {
        var advice = MentorRules.Advise([Stat(Topic.Arrays, 4, 0)], Now);
        Assert.DoesNotContain(advice, a => a.Kind == AdviceKind.Train);
    }

    [Fact]
    public void StaleTopics_AreReviewed_OldestFirst_WithoutRepeatingWeakOnes()
    {
        var advice = MentorRules.Advise(
        [
            Stat(Topic.Arrays, 10, 2, Now.AddDays(-10)),
            Stat(Topic.Strings, 10, 9, Now.AddDays(-4)),
            Stat(Topic.Math, 10, 9, Now.AddDays(-8))
        ], Now);

        Assert.Equal(
        [
            new MentorAdvice(AdviceKind.Train, Topic.Arrays),
            new MentorAdvice(AdviceKind.Review, Topic.Math),
            new MentorAdvice(AdviceKind.Review, Topic.Strings)
        ], advice);
    }

    [Fact]
    public void Timeouts_AdviseComplexity_SyntaxErrors_AdviseRunningFirst()
    {
        var timeouts = MentorRules.Advise([Stat(Topic.Arrays, 10, 9, timeout: 3, wrong: 1)], Now);
        Assert.Contains(new MentorAdvice(AdviceKind.Complexity, Topic.Arrays), timeouts);

        var syntax = MentorRules.Advise([Stat(Topic.Strings, 10, 9, syntax: 4, timeout: 1)], Now);
        Assert.Contains(new MentorAdvice(AdviceKind.RunFirst, Topic.Strings), syntax);
    }

    [Fact]
    public void HighAccuracyEverywhere_AdvisesLevelUp()
    {
        var advice = MentorRules.Advise([Stat(Topic.Arrays, 10, 9), Stat(Topic.Math, 10, 10)], Now);
        Assert.Contains(new MentorAdvice(AdviceKind.LevelUp, null), advice);
    }

    [Fact]
    public void AtMostThreeAdvicesADay()
    {
        var stats = Enum.GetValues<Topic>().Select(t => Stat(t, 10, 1)).ToList();
        Assert.Equal(MentorRules.MaxAdvicePerDay, MentorRules.Advise(stats, Now).Count);
    }

    [Theory]
    [InlineData(null, null, false)]
    [InlineData(2, null, false)]
    [InlineData(3, null, true)]
    [InlineData(5, 2, false)]
    [InlineData(6, 3, true)]
    public void Reminder_After3DaysAway_AtMostEvery3Days(int? daysAway, int? daysSinceReminder, bool expected)
    {
        DateTime? last = daysAway is { } d ? Now.AddDays(-d) : null;
        DateTime? reminder = daysSinceReminder is { } r ? Now.AddDays(-r) : null;
        Assert.Equal(expected, MentorRules.ShouldRemind(last, reminder, Now));
    }

    [Fact]
    public void Answer_WhyFailed_UsesTheLastAttempt()
    {
        Assert.Null(MentorRules.Answer(MentorQuestion.WhyFailed, null, null, null, null, Now).Link);
        Assert.Contains("sintaxe",
            MentorRules.Answer(MentorQuestion.WhyFailed, new LastAttempt(Topic.Arrays, 0, 5, ErrorType.Syntax, 100), null, null, null, Now).Text);
        Assert.Contains("todos os testes",
            MentorRules.Answer(MentorQuestion.WhyFailed, new LastAttempt(Topic.Arrays, 5, 5, ErrorType.None, 100), null, null, null, Now).Text);
        Assert.Contains("3 de 5",
            MentorRules.Answer(MentorQuestion.WhyFailed, new LastAttempt(Topic.Arrays, 3, 5, ErrorType.WrongAnswer, 100), null, null, null, Now).Text);
    }

    [Fact]
    public void Answer_ImproveTime_PointsToTheAcademyOfTheTopic()
    {
        var answer = MentorRules.Answer(MentorQuestion.ImproveTime, null, Stat(Topic.Recursion, 5, 3, timeout: 2), null, null, Now);
        Assert.Equal("/academia?assunto=Recursion", answer.Link);
    }

    [Fact]
    public void Answer_WhatNext_FollowsTheTopAdvice()
    {
        var advice = new MentorAdvice(AdviceKind.RunFirst, Topic.Strings);
        var answer = MentorRules.Answer(MentorQuestion.WhatNext, null, null, advice, null, Now);
        Assert.Equal("/masmorra", answer.Link);
        Assert.Equal("/masmorra", MentorRules.Answer(MentorQuestion.WhatNext, null, null, null, null, Now).Link);
    }
}
