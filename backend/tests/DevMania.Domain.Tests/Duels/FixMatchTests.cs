using DevMania.Domain.Common;
using DevMania.Domain.Duels;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Tests.Duels;

/// <summary>Rodadas do Fix no <see cref="DuelMatch"/> (seção 4.2 e Apêndice A.9).</summary>
public class FixMatchTests
{
    private static readonly DateTime T0 = new(2026, 12, 17, 15, 0, 0, DateTimeKind.Utc);
    private static readonly Guid A = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid B = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");

    private int nextVariant = 1;

    private static DuelMatch Ranked(int ratingA = 500, int ratingB = 500) => DuelMatch.CreateRanked(Guid.NewGuid(),
        new DuelParticipant(A, "Arthur", ratingA), new DuelParticipant(B, "Morgana", ratingB), GameMode.Fix);

    private List<DuelEvent> Feed(DuelMatch match, IEnumerable<DuelEvent> events, DateTime now)
    {
        var all = events.ToList();
        var needed = all.OfType<ProblemNeeded>().LastOrDefault();
        if (needed is not null && !match.IsFinished)
        {
            all.AddRange(match.StartRound(nextVariant++, now, needed.Reason));
        }

        return all;
    }

    private DuelMatch Started()
    {
        var match = Ranked();
        Feed(match, match.Begin(), T0);
        return match;
    }

    [Fact]
    public void FixLeague_NeverBelowSafira_AndTenMinutesPerProject()
    {
        var match = Started();

        Assert.Equal(GameMode.Fix, match.Mode);
        Assert.Equal(League.Safira, match.League);
        Assert.Equal(Difficulty.Easy, match.DifficultyFor(1));
        Assert.Equal(Difficulty.Hard, match.DifficultyFor(3));
        Assert.Equal(T0.AddMinutes(10), match.RoundDeadline);
    }

    [Fact]
    public void BothPlayers_ValidateAtTheSameTime()
    {
        var match = Started();

        var (ticketA, eventsA) = match.StartFixValidation(A, "{}", T0.AddMinutes(1));
        var (ticketB, _) = match.StartFixValidation(B, "{}", T0.AddMinutes(1));

        Assert.IsType<ValidationStarted>(Assert.Single(eventsA));
        Assert.Equal(0, match.QueuePosition(A));
        Assert.Equal(0, match.QueuePosition(B));
        Assert.NotEqual(ticketA.PlayerId, ticketB.PlayerId);
    }

    [Fact]
    public void SecondSubmission_WhileValidating_IsRefused()
    {
        var match = Started();
        match.StartFixValidation(A, "{}", T0.AddMinutes(1));

        var ex = Assert.Throws<DomainException>(() => match.StartFixValidation(A, "{}", T0.AddMinutes(1)));
        Assert.Equal("already_queued", ex.Code);
    }

    [Fact]
    public void PartialFix_UpdatesProgress_WithoutWinning()
    {
        var match = Started();
        var (ticket, _) = match.StartFixValidation(A, "{}", T0.AddMinutes(1));

        var events = match.CompleteFixValidation(ticket, solved: 1, total: 2, allPassed: false, T0.AddMinutes(2));

        var progress = Assert.Single(events.OfType<FixProgressChanged>());
        Assert.Equal((A, 1, 2), (progress.PlayerId, progress.Solved, progress.Total));
        Assert.Single(events.OfType<ValidationFailed>());
        Assert.Empty(events.OfType<RoundWon>());
        Assert.Equal(1, match.FixSolved(A));
        Assert.Null(match.QueuePosition(A));
    }

    [Fact]
    public void AllTestsPassing_WinsTheRound_AndResetsProgress()
    {
        var match = Started();
        var (ticket, _) = match.StartFixValidation(A, "{}", T0.AddMinutes(1));

        var events = Feed(match, match.CompleteFixValidation(ticket, 2, 2, allPassed: true, T0.AddMinutes(2)), T0.AddMinutes(2));

        Assert.Equal(A, Assert.Single(events.OfType<RoundWon>()).WinnerId);
        Assert.Equal(2, match.Round);
        Assert.Equal(0, match.FixSolved(A));
    }

    [Fact]
    public void ResultOfAReplacedProject_IsDiscarded()
    {
        var match = Started();
        var (old, _) = match.StartFixValidation(A, "{}", T0.AddMinutes(1));

        // A rodada termina com a vitória de B enquanto o envio de A ainda está no sandbox.
        var (ticketB, _) = match.StartFixValidation(B, "{}", T0.AddMinutes(1));
        Feed(match, match.CompleteFixValidation(ticketB, 2, 2, true, T0.AddMinutes(2)), T0.AddMinutes(2));

        var late = match.CompleteFixValidation(old, 2, 2, true, T0.AddMinutes(3));

        Assert.IsType<ValidationDiscarded>(Assert.Single(late));
        Assert.Equal(0, match.RoundsWon(A));
        Assert.Equal(1, match.RoundsWon(B));
    }

    [Fact]
    public void TimeUp_WaitsForTheValidationInProgress_ThenReplacesTheProject()
    {
        var match = Started();
        var (ticket, _) = match.StartFixValidation(A, "{}", T0.AddMinutes(9));

        Assert.Empty(match.Tick(T0.AddMinutes(10)).OfType<ProblemNeeded>());

        match.CompleteFixValidation(ticket, 1, 2, false, T0.AddMinutes(10).AddSeconds(2));
        var needed = Assert.Single(match.Tick(T0.AddMinutes(10).AddSeconds(3)).OfType<ProblemNeeded>());
        Assert.Equal(ProblemChangeReason.TimeUp, needed.Reason);
        Assert.Equal(1, needed.Round);
    }

    [Fact]
    public void FitQueue_IsNotUsedInFix()
    {
        var match = Started();
        Assert.Throws<InvalidOperationException>(() => match.Enqueue(A, "code", T0.AddMinutes(1)));
    }

    [Fact]
    public void FixValidation_IsNotUsedInFit()
    {
        var fit = DuelMatch.CreateRanked(Guid.NewGuid(), new DuelParticipant(A, "Arthur", 500), new DuelParticipant(B, "Morgana", 500));
        fit.Begin();
        fit.StartRound(1, T0, ProblemChangeReason.NewRound);
        Assert.Throws<InvalidOperationException>(() => fit.StartFixValidation(A, "{}", T0.AddMinutes(1)));
    }

    [Theory]
    [InlineData(GameMode.Fit, 500, 500, League.Madeira)]
    [InlineData(GameMode.Fix, 500, 500, League.Safira)]
    [InlineData(GameMode.Fix, 800, 820, League.Rubi)]
    [InlineData(GameMode.Style, 500, 500, League.Rubi)]
    [InlineData(GameMode.Style, 1000, 1000, League.Diamante)]
    public void MatchLeague_HasAFloorPerMode(GameMode mode, int a, int b, League expected) =>
        Assert.Equal(expected, DuelRules.MatchLeague(mode, a, b));

    [Theory]
    [InlineData(GameMode.Fit, League.Cristal, 10)]
    [InlineData(GameMode.Fix, League.Safira, 10)]
    [InlineData(GameMode.Style, League.Rubi, 12)]
    [InlineData(GameMode.Style, League.Cristal, 25)]
    public void RoundTime_PerMode(GameMode mode, League league, int minutes) =>
        Assert.Equal(TimeSpan.FromMinutes(minutes), DuelRules.RoundTimeFor(mode, league));
}
