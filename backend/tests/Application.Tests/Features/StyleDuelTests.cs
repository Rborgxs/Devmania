using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Duels;
using DevMania.Domain.Enums;

namespace DevMania.Application.Tests.Features;

public class StyleDuelTests
{
    private readonly DuelTestBed bed = new();

    private Task Submit(Guid player, Guid matchId, int percent) =>
        bed.Coordinator.SubmitAsync(player, matchId, $"<div>BLOCO:{percent}</div>", CancellationToken.None);

    [Fact]
    public async Task Round_SendsTheReferenceScreen_RenderedOnTheSpot()
    {
        var (a, _, matchId) = await bed.StartStyleAsync();

        var started = bed.Notifier.Payloads<RoundStartedDto>(DuelEvents.RoundStarted).Last();
        Assert.Null(started.Problem);
        Assert.Null(started.Fix);
        Assert.NotNull(started.Style);
        Assert.Equal($"/api/v1/style-templates/{started.Style!.TemplateId}/image", started.Style.ImageUrl);
        Assert.Equal(started.StartedAt.AddMinutes(12), started.Deadline);

        // Sem imagem no banco: a partida renderizou a referência antes de começar.
        Assert.True(bed.StyleTemplates.Templates.Single(t => t.Id == started.Style.TemplateId).IsRendered);

        var state = await bed.Coordinator.JoinAsync(a, matchId, CancellationToken.None);
        Assert.Equal(GameMode.Style, state.Mode);
        Assert.Equal(started.Style.TemplateId, state.Style!.TemplateId);
    }

    [Fact]
    public async Task BothSubmit_TheMostSimilarWins()
    {
        var (a, b, matchId) = await bed.StartStyleAsync();

        await Submit(a, matchId, 60);
        await Submit(b, matchId, 90);

        var scores = bed.Notifier.Payloads<StyleScoresDto>(DuelEvents.StyleScores).Single();
        Assert.Equal(60, scores.Scores[a]);
        Assert.Equal(90, scores.Scores[b]);
        // Uma rodada decide o Style: a partida termina com a vitória de quem ficou mais parecido.
        Assert.Equal(DuelResult.Victory, bed.Notifier.ToPlayer<MatchRewardDto>(b, DuelEvents.MatchEnded).Single().Result);
        Assert.Equal(DuelResult.Defeat, bed.Notifier.ToPlayer<MatchRewardDto>(a, DuelEvents.MatchEnded).Single().Result);
        Assert.DoesNotContain(bed.Notifier.Payloads<RoundStartedDto>(DuelEvents.RoundStarted), r => r.Round == 2);
    }

    [Fact]
    public async Task AfterSubmitting_ThePlayerWatchesTheOpponent()
    {
        var (a, b, matchId) = await bed.StartStyleAsync();
        await bed.Coordinator.SaveDraftAsync(b, matchId, "<div>BLOCO:30</div>");

        await Submit(a, matchId, 80);
        var first = bed.Notifier.Payloads<SpectateSnapshotDto>(DuelEvents.SpectateSnapshot).Single();
        Assert.Equal((b, "<div>BLOCO:30</div>"), (first.PlayerId, first.Html));

        await bed.Coordinator.SaveDraftAsync(b, matchId, "<div>BLOCO:45</div>");
        var second = bed.Notifier.Payloads<SpectateSnapshotDto>(DuelEvents.SpectateSnapshot).Last();
        Assert.Equal("<div>BLOCO:45</div>", second.Html);

        var state = await bed.Coordinator.JoinAsync(a, matchId, CancellationToken.None);
        Assert.Equal("<div>BLOCO:45</div>", state.SpectateHtml);
        Assert.True(state.Players.Single(p => p.UserId == a).StyleSubmitted);

        // Quem ainda não entregou não vê o adversário.
        Assert.Null((await bed.Coordinator.JoinAsync(b, matchId, CancellationToken.None)).SpectateHtml);
    }

    [Fact]
    public async Task OnlyOneSubmitted_FiftyOrMoreWins()
    {
        var (a, _, matchId) = await bed.StartStyleAsync();
        await Submit(a, matchId, 70);

        bed.Time.Advance(TimeSpan.FromMinutes(12));
        await bed.Coordinator.TickAsync(CancellationToken.None);

        Assert.Equal(DuelResult.Victory, bed.Notifier.ToPlayer<MatchRewardDto>(a, DuelEvents.MatchEnded).Single().Result);
    }

    [Fact]
    public async Task OnlyOneSubmitted_BelowFifty_TheScreenIsReplaced()
    {
        var (a, _, matchId) = await bed.StartStyleAsync();
        var first = bed.Notifier.Payloads<RoundStartedDto>(DuelEvents.RoundStarted).Last().Style!.TemplateId;
        await Submit(a, matchId, 20);

        bed.Time.Advance(TimeSpan.FromMinutes(12));
        await bed.Coordinator.TickAsync(CancellationToken.None);

        var next = bed.Notifier.Payloads<RoundStartedDto>(DuelEvents.RoundStarted).Last();
        Assert.Equal(("TimeUp", 1), (next.Reason, next.Round));
        Assert.NotEqual(first, next.Style!.TemplateId);
        Assert.Equal(0, bed.Registry.Get(matchId)!.Match.RoundsWon(a));
    }

    [Fact]
    public async Task EvaluatorDown_TheScreenIsReplaced()
    {
        var (a, b, matchId) = await bed.StartStyleAsync();

        await bed.Coordinator.SubmitAsync(a, matchId, "<div>FALHA</div>", CancellationToken.None);
        await Submit(b, matchId, 90);

        Assert.Empty(bed.Notifier.Payloads<object>(DuelEvents.RoundWon));
        Assert.Equal("TimeUp", bed.Notifier.Payloads<RoundStartedDto>(DuelEvents.RoundStarted).Last().Reason);
    }

    [Fact]
    public async Task SubmittingTwice_IsRefused()
    {
        var (a, _, matchId) = await bed.StartStyleAsync();
        await Submit(a, matchId, 50);

        var ex = await Assert.ThrowsAsync<Domain.Common.DomainException>(() => Submit(a, matchId, 90));
        Assert.Equal("style_already_submitted", ex.Code);
    }

    [Fact]
    public async Task Style_IsLockedBelowRubi()
    {
        var player = bed.AddPlayer("Arthur", league: League.Safira);
        var ex = await Assert.ThrowsAsync<AppException>(() => bed.Matchmaking.EnterAsync(player, GameMode.Style, CancellationToken.None));
        Assert.Equal("mode_locked", ex.Code);
    }
}
