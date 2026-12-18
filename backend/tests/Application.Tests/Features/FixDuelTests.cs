using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Duels;
using DevMania.Application.Features.Fix;
using DevMania.Application.Tests.Fakes;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;
using Microsoft.Extensions.Logging.Abstractions;

namespace DevMania.Application.Tests.Features;

/// <summary>Geração de variantes do Fix (seção 10.4) com o sandbox falso de marcas.</summary>
public class FixVariantGeneratorTests
{
    private readonly DuelTestBed bed = new();

    [Fact]
    public async Task Variant_RemovesTheBugCount_AndMapsEachBugToTheTestItBreaks()
    {
        var project = bed.Fixes.AddProject(1, Difficulty.Easy, League.Safira, DuelTestBed.FixFiles, 101, 102, 103, 104, 105, 106);

        var variant = await bed.FixGenerator.BuildAsync(project, CancellationToken.None);

        var bugs = variant!.Bugs();
        Assert.Equal(FixLineRules.BugCount(Difficulty.Easy), bugs.Count);
        foreach (var bug in bugs)
        {
            // Cada linha marcada "Tn" quebra só o teste n.
            var marker = int.Parse(System.Text.RegularExpressions.Regex.Match(bug.Text, @"T(\d+)").Groups[1].Value);
            Assert.Equal([marker], bug.TestIds);
        }
    }

    [Fact]
    public async Task LinesThatBreakNothing_AreSkipped()
    {
        var files = new Dictionary<string, string>
        {
            ["app.js"] = "function a() {\n  let enfeite = 0;\n  const x = 1; // T1\n  let outro = 2;\n  return x; // T2\n}"
        };
        var project = bed.Fixes.AddProject(1, Difficulty.Easy, League.Safira, files, 1, 2);

        var variant = await bed.FixGenerator.BuildAsync(project, CancellationToken.None);

        Assert.Equal([3, 5], variant!.Bugs().Select(b => b.Line).Order().ToArray());
    }

    [Fact]
    public async Task ProjectThatFailsItsOwnTests_HasNoVariant()
    {
        var files = new Dictionary<string, string> { ["app.js"] = "const x = 1; // T1\nconst y = 2;" };
        var project = bed.Fixes.AddProject(1, Difficulty.Easy, League.Safira, files, 1, 2);

        Assert.Null(await bed.FixGenerator.BuildAsync(project, CancellationToken.None));
    }

    [Fact]
    public async Task ProjectWithTooFewBugLines_HasNoVariant()
    {
        var project = bed.Fixes.AddProject(1, Difficulty.Hard, League.Safira,
            new Dictionary<string, string> { ["app.js"] = "const x = 1; // T1\nconst y = 2; // T2" }, 1, 2);

        Assert.Null(await bed.FixGenerator.BuildAsync(project, CancellationToken.None));
    }

    [Fact]
    public async Task Stock_FillsThreeVariantsPerProject_AndThenStops()
    {
        bed.Fixes.AddProject(1, Difficulty.Easy, League.Safira, DuelTestBed.FixFiles, 101, 102, 103, 104, 105, 106);
        bed.Fixes.AddProject(2, Difficulty.Medium, League.Safira, DuelTestBed.FixFiles, 101, 102, 103, 104, 105, 106);
        var stock = new FixStockService(bed.Fixes, bed.FixGenerator, NullLogger<FixStockService>.Instance);

        Assert.Equal(6, await stock.RefillAsync(CancellationToken.None));
        Assert.Equal(0, await stock.RefillAsync(CancellationToken.None));
        Assert.All(bed.Fixes.Projects, p => Assert.Equal(3, bed.Fixes.Variants.Count(v => v.ProjectId == p.Id)));
    }
}

/// <summary>Partida do Fix de ponta a ponta no coordenador (seções 4.2 e 9.2).</summary>
public class FixDuelTests
{
    private readonly DuelTestBed bed = new();

    [Fact]
    public async Task Round_SendsTheProjectWithoutTheBugLines()
    {
        var (a, _, matchId) = await bed.StartFixAsync();

        var started = bed.Notifier.Payloads<RoundStartedDto>(DuelEvents.RoundStarted).Last();
        var live = bed.Registry.Get(matchId)!;

        Assert.Null(started.Problem);
        Assert.NotNull(started.Fix);
        Assert.Equal(League.Safira, live.Match.League);
        Assert.Equal(FixLineRules.BugCount(Difficulty.Easy), started.Fix!.TotalBugs);
        foreach (var bug in live.CurrentFix!.Bugs)
        {
            Assert.DoesNotContain(bug.Text, started.Fix.Files.Single().Content);
        }

        var state = await bed.Coordinator.JoinAsync(a, matchId, CancellationToken.None);
        Assert.Equal(GameMode.Fix, state.Mode);
        Assert.Equal(started.Fix.VariantId, state.Fix!.VariantId);
    }

    [Fact]
    public async Task EmptyStock_GeneratesTheVariantOnTheSpot()
    {
        await bed.StartFixAsync();
        Assert.Single(bed.Fixes.Variants);
    }

    [Fact]
    public async Task PartialFix_ShowsTheProgressToBoth_WithoutWinning()
    {
        var (a, _, matchId) = await bed.StartFixAsync();
        var firstBug = bed.Registry.Get(matchId)!.CurrentFix!.Bugs[0];

        await bed.SubmitFixAsync(a, matchId, firstBug.Text);

        var progress = bed.Notifier.Payloads<FixProgressDto>(DuelEvents.FixProgress).Single();
        Assert.Equal((a, 1, 2), (progress.PlayerId, progress.Solved, progress.Total));
        Assert.Empty(bed.Notifier.Payloads<object>(DuelEvents.RoundWon));
        Assert.False(bed.Notifier.Payloads<DuelValidationResultDto>(DuelEvents.ValidationResult).Single().Passed);
    }

    [Fact]
    public async Task FullFix_WinsTheRound_AndTheNextProjectIsHarder()
    {
        var (a, _, matchId) = await bed.StartFixAsync();
        var bugs = bed.Registry.Get(matchId)!.CurrentFix!.Bugs;

        await bed.SubmitFixAsync(a, matchId, bugs.Select(b => b.Text).ToArray());

        Assert.True(bed.Notifier.Payloads<DuelValidationResultDto>(DuelEvents.ValidationResult).Single().Passed);
        var next = bed.Notifier.Payloads<RoundStartedDto>(DuelEvents.RoundStarted).Last();
        Assert.Equal(2, next.Round);
        Assert.Equal(Difficulty.Medium, next.Fix!.Difficulty);
        Assert.Equal(FixLineRules.BugCount(Difficulty.Medium), next.Fix.TotalBugs);
    }

    [Fact]
    public async Task BothPlayers_AreValidatedWithoutWaitingForEachOther()
    {
        var (a, b, matchId) = await bed.StartFixAsync();
        var bugs = bed.Registry.Get(matchId)!.CurrentFix!.Bugs;
        bed.Scheduler.Inline = false;

        await bed.SubmitFixAsync(a, matchId, bugs[0].Text);
        await bed.SubmitFixAsync(b, matchId, bugs[1].Text);
        await bed.Scheduler.RunPendingAsync();

        var progress = bed.Notifier.Payloads<FixProgressDto>(DuelEvents.FixProgress).ToList();
        Assert.Equal(2, progress.Count);
        Assert.Contains(progress, p => p.PlayerId == a && p.Solved == 1);
        Assert.Contains(progress, p => p.PlayerId == b && p.Solved == 1);
    }

    [Fact]
    public async Task SubmissionWithTheWrongFiles_IsRefused()
    {
        var (a, _, matchId) = await bed.StartFixAsync();

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            bed.Coordinator.SubmitAsync(a, matchId, "{\"outro.js\":\"x\"}", CancellationToken.None));
        Assert.Equal("invalid_project", ex.Code);
    }

    [Fact]
    public async Task WinningTwoRounds_EndsTheMatch_AndRemembersTheProjects()
    {
        var (a, _, matchId) = await bed.StartFixAsync();

        for (var round = 0; round < 2; round++)
        {
            var bugs = bed.Registry.Get(matchId)!.CurrentFix!.Bugs;
            await bed.SubmitFixAsync(a, matchId, bugs.Select(b => b.Text).ToArray());
        }

        Assert.Null(bed.Registry.Get(matchId));
        Assert.Equal(GameMode.Fix, bed.Matches.Matches.Single().Mode);
        Assert.All(bed.Matches.Matches.Single().Rounds, r => Assert.NotNull(r.FixVariantId));
        var recentFix = await bed.Recent.GetRecentProblemIdsAsync([a], 3, CancellationToken.None, GameMode.Fix);
        Assert.Equal(new[] { 1, 2 }, recentFix.Order().ToArray());
        Assert.Empty(await bed.Recent.GetRecentProblemIdsAsync([a], 3, CancellationToken.None, GameMode.Fit));
    }
}
