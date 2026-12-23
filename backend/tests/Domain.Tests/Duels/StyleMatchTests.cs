using DevMania.Domain.Common;
using DevMania.Domain.Duels;
using DevMania.Domain.Enums;

namespace DevMania.Domain.Tests.Duels;

public class StyleMatchTests
{
    private static readonly DateTime T0 = new(2026, 12, 17, 15, 0, 0, DateTimeKind.Utc);
    private static readonly Guid A = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid B = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");

    private int nextTemplate = 1;

    private List<DuelEvent> Feed(DuelMatch match, IEnumerable<DuelEvent> events, DateTime now)
    {
        var all = events.ToList();
        var needed = all.OfType<ProblemNeeded>().LastOrDefault();
        if (needed is not null && !match.IsFinished)
        {
            all.AddRange(match.StartRound(nextTemplate++, now, needed.Reason));
        }

        return all;
    }

    private DuelMatch Started(int rating = 500)
    {
        var match = DuelMatch.CreateRanked(Guid.NewGuid(), new DuelParticipant(A, "Arthur", rating), new DuelParticipant(B, "Morgana", rating),
            GameMode.Style);
        Feed(match, match.Begin(), T0);
        return match;
    }

    [Fact]
    public void StyleLeague_NeverBelowRubi_AndTimeByLeague()
    {
        var match = Started();
        Assert.Equal(League.Rubi, match.League);
        Assert.Equal(T0.AddMinutes(12), match.RoundDeadline);

        var cristal = Started(1100);
        Assert.Equal(League.Cristal, cristal.League);
        Assert.Equal(T0.AddMinutes(25), cristal.RoundDeadline);
    }

    [Fact]
    public void BothSubmit_AskForTheEvaluation()
    {
        var match = Started();

        var first = match.SubmitStyle(A, "<p>a</p>", T0.AddMinutes(1));
        Assert.Single(first.OfType<StyleSubmitted>());
        Assert.Empty(first.OfType<StyleEvaluationNeeded>());

        var second = match.SubmitStyle(B, "<p>b</p>", T0.AddMinutes(2));
        var needed = Assert.Single(second.OfType<StyleEvaluationNeeded>());
        Assert.Equal([A, B], needed.Submissions.Select(s => s.PlayerId));
        Assert.True(match.StyleEvaluating);
    }

    [Fact]
    public void HigherScore_WinsTheMatch_InASingleRound()
    {
        var match = Started();
        match.SubmitStyle(A, "a", T0.AddMinutes(1));
        match.SubmitStyle(B, "b", T0.AddMinutes(2));

        var events = Feed(match, match.CompleteStyleEvaluation(match.RoundToken, new Dictionary<Guid, int> { [A] = 70, [B] = 88 }, T0.AddMinutes(3)),
            T0.AddMinutes(3));

        Assert.Equal(B, Assert.Single(events.OfType<RoundWon>()).WinnerId);
        Assert.Equal(88, Assert.Single(events.OfType<StyleScored>()).Scores[B]);
        // O Style se decide numa rodada só.
        Assert.True(match.IsFinished);
        Assert.Equal(B, Assert.Single(events.OfType<MatchFinished>()).Outcome.WinnerId);
        Assert.Equal(1, match.Round);
    }

    [Fact]
    public void Tie_GoesToASecondRound_WithANewScreen()
    {
        var match = Started();
        match.SubmitStyle(B, "b", T0.AddMinutes(1));
        match.SubmitStyle(A, "a", T0.AddMinutes(2));

        var events = match.CompleteStyleEvaluation(match.RoundToken, new Dictionary<Guid, int> { [A] = 75, [B] = 75 }, T0.AddMinutes(3));

        Assert.Empty(events.OfType<RoundWon>());
        Assert.False(match.IsFinished);
        var next = Assert.Single(events.OfType<ProblemNeeded>());
        Assert.Equal((2, ProblemChangeReason.NewRound), (next.Round, next.Reason));
        Assert.Equal(0, match.RoundsWon(A) + match.RoundsWon(B));
    }

    [Fact]
    public void Tie_InTheSecondRound_IsDecidedThere_AndOnTheLastRound_WhoSubmittedFirstWins()
    {
        var match = Started();
        // Cada rodada começa quando a anterior empata: o relógio anda 3 minutos por rodada.
        var start = T0;
        for (var round = 1; round < DevMania.Domain.Rules.DuelRules.MaxRounds; round++)
        {
            match.SubmitStyle(A, "a", start.AddMinutes(1));
            match.SubmitStyle(B, "b", start.AddMinutes(2));
            start = start.AddMinutes(3);
            Feed(match, match.CompleteStyleEvaluation(match.RoundToken, new Dictionary<Guid, int> { [A] = 60, [B] = 60 }, start), start);
        }

        Assert.Equal(DevMania.Domain.Rules.DuelRules.MaxRounds, match.Round);
        match.SubmitStyle(B, "b", start.AddMinutes(1));
        match.SubmitStyle(A, "a", start.AddMinutes(2));
        var events = match.CompleteStyleEvaluation(match.RoundToken, new Dictionary<Guid, int> { [A] = 70, [B] = 70 }, start.AddMinutes(3));

        Assert.Equal(B, Assert.Single(events.OfType<RoundWon>()).WinnerId);
        Assert.True(match.IsFinished);
    }

    [Fact]
    public void TimeUp_WithOneSubmission_EvaluatesIt_AndFiftyWins()
    {
        var match = Started();
        match.SubmitStyle(A, "a", T0.AddMinutes(5));

        var tick = match.Tick(T0.AddMinutes(12));
        var needed = Assert.Single(tick.OfType<StyleEvaluationNeeded>());
        Assert.Single(needed.Submissions);

        var events = match.CompleteStyleEvaluation(match.RoundToken, new Dictionary<Guid, int> { [A] = 50 }, T0.AddMinutes(12).AddSeconds(5));
        Assert.Equal(A, Assert.Single(events.OfType<RoundWon>()).WinnerId);
    }

    [Fact]
    public void TimeUp_WithOneSubmissionBelowFifty_ReplacesTheScreen()
    {
        var match = Started();
        match.SubmitStyle(A, "a", T0.AddMinutes(5));
        match.Tick(T0.AddMinutes(12));

        var events = match.CompleteStyleEvaluation(match.RoundToken, new Dictionary<Guid, int> { [A] = 49 }, T0.AddMinutes(12).AddSeconds(5));

        Assert.Empty(events.OfType<RoundWon>());
        Assert.Equal(ProblemChangeReason.TimeUp, Assert.Single(events.OfType<ProblemNeeded>()).Reason);
        Assert.Equal(0, match.RoundsWon(A));
    }

    [Fact]
    public void TimeUp_WithoutSubmissions_ReplacesTheScreen()
    {
        var match = Started();

        var needed = Assert.Single(match.Tick(T0.AddMinutes(12)).OfType<ProblemNeeded>());

        Assert.Equal(ProblemChangeReason.TimeUp, needed.Reason);
        Assert.Equal(1, needed.Round);
    }

    [Fact]
    public void FailedEvaluation_WithoutScores_ReplacesTheScreen()
    {
        var match = Started();
        match.SubmitStyle(A, "a", T0.AddMinutes(1));
        match.SubmitStyle(B, "b", T0.AddMinutes(2));

        var events = match.CompleteStyleEvaluation(match.RoundToken, new Dictionary<Guid, int>(), T0.AddMinutes(3));

        Assert.Single(events.OfType<ProblemNeeded>());
        Assert.Empty(events.OfType<RoundWon>());
    }

    [Fact]
    public void SubmittingTwice_IsRefused()
    {
        var match = Started();
        match.SubmitStyle(A, "a", T0.AddMinutes(1));

        Assert.Equal("style_already_submitted", Assert.Throws<DomainException>(() => match.SubmitStyle(A, "a2", T0.AddMinutes(2))).Code);
    }

    [Fact]
    public void DuringTheEvaluation_NobodySkips()
    {
        var match = Started();
        match.SubmitStyle(A, "a", T0.AddMinutes(1));
        match.SubmitStyle(B, "b", T0.AddMinutes(2));

        Assert.Equal("style_evaluating", Assert.Throws<DomainException>(() => match.RequestSkip(A, T0.AddMinutes(3))).Code);
    }

    [Fact]
    public void StaleEvaluation_IsIgnored()
    {
        var match = Started();
        match.SubmitStyle(A, "a", T0.AddMinutes(1));
        match.SubmitStyle(B, "b", T0.AddMinutes(2));

        Assert.Empty(match.CompleteStyleEvaluation(match.RoundToken - 1, new Dictionary<Guid, int> { [A] = 90 }, T0.AddMinutes(3)));
        Assert.True(match.StyleEvaluating);
    }

    [Fact]
    public void AfterSubmitting_TheDraftStopsChanging()
    {
        var match = Started();
        match.SubmitStyle(A, "<p>final</p>", T0.AddMinutes(1));

        match.SaveDraft(A, "<p>depois</p>");

        Assert.Equal("<p>final</p>", match.Draft(A));
    }
}
