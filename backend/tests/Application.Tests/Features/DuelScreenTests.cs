using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Duels;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Tests.Features;

// Dados que a tela nova do duelo usa: Testar, progresso do oponente, skin e liga no placar.
public class DuelScreenTests
{
    private readonly DuelTestBed bed = new();

    private const string Passing = "function f(x) { return x; } // PASS";

    // ---------- Testar ----------

    [Fact]
    public async Task Test_RunsOnlyPublicTests_WithoutTouchingTheRound()
    {
        var (a, b, matchId) = await bed.StartRankedAsync();

        var result = await bed.Coordinator.TestAsync(a, matchId, Passing, CancellationToken.None);

        Assert.True(result.Passed);
        Assert.Equal((1, 1), (result.PassedTests, result.TotalTests));
        Assert.All(result.Tests, t => Assert.False(t.Hidden));

        var request = Assert.Single(bed.Sandbox.Requests);
        Assert.All(request.Tests, t => Assert.True(t.Debug));
        Assert.Single(request.Tests);

        // Nada de rodada ganha, fila, submissão ou resultado para o jogador.
        Assert.Equal(0, bed.Notifier.Count(DuelEvents.RoundWon));
        Assert.Equal(0, bed.Notifier.Count(DuelEvents.ValidationResult));
        Assert.Empty(bed.Submissions.All);
        var live = bed.Registry.Get(matchId)!;
        Assert.Null(live.Match.Validating);
        Assert.Equal(1, live.Match.Round);
        Assert.All(live.Match.Score().Values, won => Assert.Equal(0, won));
    }

    [Fact]
    public async Task Test_OncePerThreeSeconds()
    {
        var (a, b, matchId) = await bed.StartRankedAsync();
        await bed.Coordinator.TestAsync(a, matchId, Passing, CancellationToken.None);

        var ex = await Assert.ThrowsAsync<AppException>(() => bed.Coordinator.TestAsync(a, matchId, Passing, CancellationToken.None));
        Assert.Equal((AppErrorKind.TooManyRequests, "test_too_fast"), (ex.Kind, ex.Code));

        // O limite é por jogador: o oponente testa à vontade.
        await bed.Coordinator.TestAsync(b, matchId, Passing, CancellationToken.None);

        bed.Time.Advance(TimeSpan.FromSeconds(3));
        await bed.Coordinator.TestAsync(a, matchId, Passing, CancellationToken.None);
        Assert.Equal(3, bed.Sandbox.Requests.Count);
    }

    [Fact]
    public async Task Test_NotAvailableInStyle()
    {
        var (a, _, matchId) = await bed.StartStyleAsync();

        var ex = await Assert.ThrowsAsync<AppException>(() => bed.Coordinator.TestAsync(a, matchId, "<div></div>", CancellationToken.None));
        Assert.Equal("test_not_available", ex.Code);
        Assert.Empty(bed.Sandbox.Requests);
    }

    [Fact]
    public async Task Test_InFix_RunsProjectTestsWithoutProgress()
    {
        var (a, _, matchId) = await bed.StartFixAsync();
        var live = bed.Registry.Get(matchId)!;
        var files = live.CurrentFix!.Files.ToDictionary(f => f.Key, f => f.Value + "\n// T101 T102");

        var result = await bed.Coordinator.TestAsync(a, matchId, System.Text.Json.JsonSerializer.Serialize(files), CancellationToken.None);

        Assert.True(result.TotalTests > 0);
        Assert.Equal(0, bed.Notifier.Count(DuelEvents.FixProgress));
        Assert.Equal(0, bed.Notifier.Count(DuelEvents.OpponentProgress));
        Assert.Equal(0, live.Match.FixSolved(a));
    }

    // ---------- Progresso do oponente ----------

    [Fact]
    public async Task OpponentProgress_CarriesOnlyTheCounts()
    {
        var (a, _, matchId) = await bed.StartRankedAsync();

        await bed.Coordinator.TestAsync(a, matchId, "function f(x) { return 0; }", CancellationToken.None);
        await bed.SubmitAsync(a, matchId, passes: true);

        var progress = bed.Notifier.Payloads<OpponentProgressDto>(DuelEvents.OpponentProgress).ToList();
        Assert.Equal(2, progress.Count);
        Assert.Equal(new OpponentProgressDto(a, 0, 1), progress[0]); // Testar falhando
        Assert.Equal(new OpponentProgressDto(a, 1, 1), progress[1]); // Enviar: só os públicos entram na conta

        // O evento vai para a partida, sem o código.
        Assert.All(bed.Notifier.All.Where(s => s.Event == DuelEvents.OpponentProgress), s => Assert.Equal(matchId, s.Id));
        Assert.DoesNotContain(typeof(OpponentProgressDto).GetProperties(), p => p.PropertyType == typeof(string));
    }

    // ---------- Placar ----------

    [Fact]
    public async Task Players_CarrySkinAndLeague_RatingHiddenBelowSafira()
    {
        var (a, _, matchId) = await bed.StartRankedAsync();
        var state = await bed.Coordinator.JoinAsync(a, matchId, CancellationToken.None);
        var me = state.Players.Single(p => p.UserId == a);
        Assert.Equal("cavaleiro-1", me.Skin);
        Assert.Equal(League.Pedra, me.League);
        Assert.Null(me.Rating);

        // A skin equipada é lida quando a partida começa.
        var skin = Item.CreateStarter(29, "Vampiro", "", ItemSlot.Skin, "monstro-1");
        var other = new DuelTestBed();
        var x = other.AddPlayer("Lancelot", league: League.Safira);
        var y = other.AddPlayer("Viviane", league: League.Safira);
        other.Shop.Items.Add(skin);
        other.Shop.Equipped.Add(EquippedItem.Equip(y, skin));
        var otherMatch = await StartFitAsync(other, x, y);

        var safira = await other.Coordinator.JoinAsync(x, otherMatch, CancellationToken.None);
        var opponent = safira.Players.Single(p => p.UserId == y);
        Assert.Equal(("monstro-1", League.Safira, 4, 500), (opponent.Skin, opponent.League, opponent.Division, opponent.Rating));
    }

    [Fact]
    public async Task Bot_HasTheSilhouetteSkin()
    {
        var player = bed.AddPlayer("Novato", placed: false);
        var found = await bed.Placement.StartAsync(player, CancellationToken.None);

        var state = await bed.Coordinator.JoinAsync(player, found.MatchId, CancellationToken.None);
        var bot = state.Players.Single(p => p.IsBot);
        Assert.Equal(DuelPersistence.BotSkin, bot.Skin);
        Assert.Null(bot.Rating);
    }

    [Fact]
    public async Task Reward_CarriesTheOpponentDelta_OnlyWhenRatingIsVisible()
    {
        var (a, b, matchId) = await bed.StartRankedAsync();
        await bed.SubmitAsync(a, matchId, passes: true);
        await bed.SubmitAsync(a, matchId, passes: true);

        var hidden = bed.Notifier.ToPlayer<MatchRewardDto>(a, DuelEvents.MatchEnded).Single();
        Assert.Equal(b, hidden.OpponentId);
        Assert.Null(hidden.OpponentRatingDelta); // Pedra: rating oculto

        var other = new DuelTestBed();
        var x = other.AddPlayer("Lancelot", league: League.Safira);
        var y = other.AddPlayer("Viviane", league: League.Safira);
        var otherMatch = await StartFitAsync(other, x, y);
        await other.SubmitAsync(x, otherMatch, passes: true);
        await other.SubmitAsync(x, otherMatch, passes: true);

        var winner = other.Notifier.ToPlayer<MatchRewardDto>(x, DuelEvents.MatchEnded).Single();
        var loser = other.Notifier.ToPlayer<MatchRewardDto>(y, DuelEvents.MatchEnded).Single();
        Assert.Equal((y, 50, -50), (winner.OpponentId, winner.RatingDelta, winner.OpponentRatingDelta));
        Assert.Equal((x, -50, 50), (loser.OpponentId, loser.RatingDelta, loser.OpponentRatingDelta));
    }

    private static async Task<Guid> StartFitAsync(DuelTestBed bed, Guid a, Guid b)
    {
        await bed.Matchmaking.EnterAsync(a, GameMode.Fit, CancellationToken.None);
        await bed.Matchmaking.EnterAsync(b, GameMode.Fit, CancellationToken.None);
        await bed.Matchmaking.TickAsync(CancellationToken.None);
        var matchId = bed.Registry.ActiveMatchOf(a)!.Match.Id;
        await bed.JoinAllAsync(matchId, a, b);
        return matchId;
    }
}
