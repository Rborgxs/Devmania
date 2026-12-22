using DevMania.Application.Common;
using DevMania.Application.Features.Tournaments;
using DevMania.Application.Tests.Fakes;
using DevMania.Domain.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Tournaments;
using Microsoft.Extensions.Logging.Abstractions;

namespace DevMania.Application.Tests.Features;

public class TournamentTests
{
    // Segunda, 4/1/2027: janeiro é mês de Fit. A sexta da semana é 8/1; inscrições até 18h (21h UTC), quartas às 20h (23h UTC).
    private static readonly DateTimeOffset Monday = new(2027, 1, 4, 15, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Friday = new(2027, 1, 8);
    private static readonly DateTime RegistrationCloses = new(2027, 1, 8, 21, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Quarter = new(2027, 1, 8, 23, 0, 0, DateTimeKind.Utc);

    private readonly DuelTestBed bed = new();
    private readonly InMemoryTournaments tournaments = new();
    private readonly TournamentScheduler scheduler;
    private readonly TournamentService service;
    private readonly CancellationToken ct = CancellationToken.None;

    public TournamentTests()
    {
        bed.Time.Now = Monday;
        var calendar = new GameCalendar(bed.Time);
        scheduler = new TournamentScheduler(tournaments, bed.Players, bed.Ledger, bed.Social, bed.UnitOfWork, calendar,
            NullLogger<TournamentScheduler>.Instance);
        service = new TournamentService(tournaments, bed.Players, bed.UnitOfWork, scheduler, bed.Coordinator, bed.Registry, calendar,
            NullLogger<TournamentService>.Instance);
        bed.Listeners.Add(new TournamentMatchListener(tournaments));
    }

    private Tournament Current => tournaments.Tournaments.Single(t => t.FridayDate == Friday);

    private IReadOnlyList<TournamentMatch> Bracket => tournaments.Matches.Where(m => m.TournamentId == Current.Id)
        .OrderBy(m => m.Round).ThenBy(m => m.Slot).ToList();

    private TournamentMatch Match(int round, int slot) => Bracket.Single(m => m.Round == round && m.Slot == slot);

    private int Jewels(Guid userId) => bed.Players.Profiles.Single(p => p.UserId == userId).JewelBalance;

    private void At(DateTime utc) => bed.Time.Now = new DateTimeOffset(utc);

    // Jogadores de Safira com ratings decrescentes: o primeiro é a semente 1.
    private async Task<List<Guid>> RegisterAsync(int count)
    {
        var board = await service.GetBoardAsync(Guid.NewGuid(), ct);
        var players = new List<Guid>();
        for (var i = 0; i < count; i++)
        {
            var id = bed.AddPlayer($"Jogador {i + 1}", league: League.Safira);
            bed.Players.Ratings.Single(r => r.UserId == id && r.Mode == GameMode.Fit).ApplyRankedResult(400, true, bed.Now.AddDays(-30));
            for (var w = 0; w < count - i; w++)
            {
                bed.Players.Ratings.Single(r => r.UserId == id && r.Mode == GameMode.Fit).ApplyRankedResult(400, true, bed.Now.AddDays(-30));
            }

            await service.RegisterAsync(id, board.Upcoming!.Id, ct);
            players.Add(id);
        }

        return players;
    }

    private async Task<List<Guid>> StartBracketAsync(int count)
    {
        var players = await RegisterAsync(count);
        At(RegistrationCloses);
        await scheduler.TickAsync(ct);
        return players;
    }

    [Fact]
    public async Task TheJob_CreatesTheTournamentOfTheWeek_InTheModeOfTheSeason_Once()
    {
        var first = await scheduler.TickAsync(ct);
        var second = await scheduler.TickAsync(ct);

        Assert.Equal((1, 0), (first.Created, second.Created));
        Assert.Equal((GameMode.Fit, TournamentStatus.Open, RegistrationCloses, Quarter),
            (Current.Mode, Current.Status, Current.RegistrationClosesAt, Current.QuarterStartsAt));
    }

    [Fact]
    public async Task Board_ShowsTheSeason_AndTheOpenTournament()
    {
        var player = bed.AddPlayer("Arthur", league: League.Safira);
        var board = await service.GetBoardAsync(player, ct);

        Assert.Equal((GameMode.Fit, "2027-01"), (board.Season.Mode, board.Season.Key));
        Assert.Null(board.Live);
        Assert.True(board.Upcoming!.CanRegister);
        Assert.Equal((50, 25, 10), (board.FirstPrize, board.SecondPrize, board.SemifinalPrize));
    }

    [Fact]
    public async Task OnlyFromSafira_WithTheModeUnlocked()
    {
        var board = await service.GetBoardAsync(Guid.NewGuid(), ct);
        var pedra = bed.AddPlayer("Arthur", league: League.Pedra);

        var error = await Assert.ThrowsAsync<AppException>(() => service.RegisterAsync(pedra, board.Upcoming!.Id, ct));
        Assert.Equal("tournament_locked", error.Code);
        Assert.Contains("Safira", (await service.GetBoardAsync(pedra, ct)).Upcoming!.BlockedReason);
    }

    [Fact]
    public async Task Registration_LimitedTo8_InOrderOfArrival_NoDuplicates()
    {
        var players = await RegisterAsync(8);
        var ninth = bed.AddPlayer("Nono", league: League.Rubi);

        Assert.Equal("tournament_full", (await Assert.ThrowsAsync<DomainException>(() => service.RegisterAsync(ninth, Current.Id, ct))).Code);
        Assert.Equal("already_registered",
            (await Assert.ThrowsAsync<AppException>(() => service.RegisterAsync(players[0], Current.Id, ct))).Code);

        var board = await service.UnregisterAsync(players[0], Current.Id, ct);
        Assert.Equal(7, board.Upcoming!.Entries);
        await service.RegisterAsync(ninth, Current.Id, ct);
        Assert.Equal(8, Current.EntryCount);
    }

    [Fact]
    public async Task RegistrationCloses_FridayAt18h()
    {
        var players = await RegisterAsync(2);
        At(RegistrationCloses);

        Assert.Equal("tournament_closed", (await Assert.ThrowsAsync<DomainException>(() => service.UnregisterAsync(players[0], Current.Id, ct))).Code);
    }

    [Fact]
    public async Task LessThan4_CancelsAndWarnsEveryoneInTheInbox()
    {
        var players = await RegisterAsync(3);
        At(RegistrationCloses);

        var report = await scheduler.TickAsync(ct);

        Assert.Equal(1, report.Cancelled);
        Assert.Equal(TournamentStatus.Cancelled, Current.Status);
        Assert.Equal(3, bed.Social.Messages.Count(m => m.Kind == InboxKind.TournamentCancelled && players.Contains(m.UserId)));
        Assert.Empty(Bracket);
    }

    [Fact]
    public async Task FiveEntries_BracketByRating_WithThreeByes()
    {
        var players = await StartBracketAsync(5);

        Assert.Equal(TournamentStatus.Running, Current.Status);
        Assert.Equal(7, Bracket.Count);
        Assert.Equal([1, 2, 3, 4, 5], tournaments.Entries.OrderBy(e => e.Seed).Select(e => e.Seed!.Value));
        Assert.Equal(players, tournaments.Entries.OrderBy(e => e.Seed).Select(e => e.UserId));

        // 1×8, 4×5, 3×6, 2×7: só a semente 4 joga nas quartas.
        Assert.Equal((TournamentMatchResult.Bye, players[0]), (Match(1, 0).Result, Match(1, 0).WinnerId));
        Assert.Equal((players[3], players[4]), (Match(1, 1).PlayerAId, Match(1, 1).PlayerBId));
        Assert.Equal(TournamentMatchResult.Bye, Match(1, 2).Result);
        Assert.Equal(TournamentMatchResult.Bye, Match(1, 3).Result);

        // Os byes já sobem para a semifinal.
        Assert.Equal(players[0], Match(2, 0).PlayerAId);
        Assert.Equal((players[2], players[1]), (Match(2, 1).PlayerAId, Match(2, 1).PlayerBId));
    }

    [Fact]
    public async Task At21h_WhoClickedReadyWins_AndNobodyMeansBothOut()
    {
        var p = await StartBracketAsync(8);
        At(Quarter.AddMinutes(10));
        await service.ReadyAsync(p[3], Match(1, 1).Id, ct);

        At(Quarter.AddHours(1));
        await scheduler.TickAsync(ct);

        Assert.Equal((TournamentMatchResult.WalkOver, p[3]), (Match(1, 1).Result, Match(1, 1).WinnerId));
        Assert.All(Bracket.Where(m => m.Round == 1 && m.Slot != 1), m => Assert.Equal(TournamentMatchResult.NoShow, m.Result));

        // Na semifinal, a semente 4 enfrentaria quem saiu do 1×8: passa por W.O. sem jogar; a outra semifinal não tem ninguém.
        Assert.Equal((TournamentMatchResult.WalkOver, p[3]), (Match(2, 0).Result, Match(2, 0).WinnerId));
        Assert.Equal(TournamentMatchResult.NoShow, Match(2, 1).Result);
        Assert.Equal((TournamentMatchResult.WalkOver, p[3]), (Match(3, 0).Result, Match(3, 0).WinnerId));
    }

    [Fact]
    public async Task BothReady_StartsATournamentDuel_OnlyOnce()
    {
        var p = await StartBracketAsync(5);
        var match = Match(1, 1);
        At(Quarter.AddMinutes(-1));
        Assert.Equal("tournament_not_ready_time", (await Assert.ThrowsAsync<DomainException>(() => service.ReadyAsync(p[3], match.Id, ct))).Code);
        Assert.Equal("tournament_not_player", (await Assert.ThrowsAsync<AppException>(() => service.ReadyAsync(p[0], match.Id, ct))).Code);

        At(Quarter.AddMinutes(5));
        var first = await service.ReadyAsync(p[3], match.Id, ct);
        var second = await service.ReadyAsync(p[4], match.Id, ct);
        var again = await service.ReadyAsync(p[3], match.Id, ct);

        Assert.Equal((false, (Guid?)null), (first.BothReady, first.MatchId));
        Assert.NotNull(second.MatchId);
        Assert.Equal(second.MatchId, again.MatchId);
        Assert.Single(bed.Registry.All());

        var live = bed.Registry.Get(second.MatchId!.Value)!;
        Assert.Equal(MatchKind.Tournament, live.Match.Kind);
        Assert.Equal(second.MatchId, (await service.GetBoardAsync(p[3], ct)).Live!.MyMatchId);

        // Duelo começado não leva W.O. às 21h.
        At(Quarter.AddHours(1));
        await scheduler.TickAsync(ct);
        Assert.Equal(TournamentMatchResult.Pending, match.Result);
    }

    [Fact]
    public async Task TheEndOfTheDuel_AdvancesTheBracket_WithoutRatingNorGold()
    {
        var p = await StartBracketAsync(5);
        var match = Match(1, 1);
        At(Quarter.AddMinutes(5));
        await service.ReadyAsync(p[3], match.Id, ct);
        var duel = (await service.ReadyAsync(p[4], match.Id, ct)).MatchId!.Value;
        await bed.JoinAllAsync(duel, p[3], p[4]);
        var gold = bed.Gold(p[4]);
        var rating = bed.FitRating(p[4]);

        await bed.Coordinator.ForfeitAsync(p[3], duel, ct);

        Assert.Equal((TournamentMatchResult.Played, p[4]), (match.Result, match.WinnerId));
        Assert.Equal((gold, rating), (bed.Gold(p[4]), bed.FitRating(p[4])));

        await scheduler.TickAsync(ct);
        Assert.Equal(p[4], Match(2, 0).PlayerBId);
    }

    [Fact]
    public async Task AnnulledDuel_BringsThePairBackToReady()
    {
        var p = await StartBracketAsync(5);
        var match = Match(1, 1);
        match.MarkReady(p[3], Quarter, Current.Window(1));
        match.MarkReady(p[4], Quarter, Current.Window(1));
        match.AttachMatch(Guid.NewGuid());
        var duel = new Match(match.MatchId!.Value, GameMode.Fit, MatchKind.Tournament, League.Madeira, "madeira", Quarter);

        await new TournamentMatchListener(tournaments).MatchFinishedAsync(duel, null, Quarter.AddMinutes(30), ct);

        Assert.Equal((TournamentMatchResult.Pending, (Guid?)null, true), (match.Result, match.MatchId, match.Rematch));
    }

    [Fact]
    public async Task TheFinal_PaysJewelsOnce_ThroughTheLedger()
    {
        var p = await StartBracketAsync(4);

        // Semifinais: 1 vence 4 e 2 vence 3; final: 2 vence 1.
        Match(2, 0).Resolve(TournamentMatchResult.Played, p[0], Quarter.AddDays(1));
        Match(2, 1).Resolve(TournamentMatchResult.Played, p[1], Quarter.AddDays(1));
        At(Quarter.AddDays(1).AddHours(3));
        await scheduler.TickAsync(ct);
        Match(3, 0).Resolve(TournamentMatchResult.Played, p[1], Quarter.AddDays(2));

        var report = await scheduler.TickAsync(ct);
        var again = await scheduler.TickAsync(ct);

        Assert.Equal((4, 0), (report.Paid, again.Paid));
        Assert.Equal(TournamentStatus.Finished, Current.Status);
        Assert.Equal((25, 50, 10, 10), (Jewels(p[0]), Jewels(p[1]), Jewels(p[2]), Jewels(p[3])));

        var entries = bed.Ledger.Entries.Where(e => e.Reason == LedgerReason.TournamentPrize).ToList();
        Assert.Equal(4, entries.Count);
        Assert.All(entries, e => Assert.Equal((Currency.Jewel, "Tournament", Current.Id.ToString()), (e.Currency, e.RefType, e.RefId)));
        var prizes = bed.Social.Messages.Where(m => m.Kind == InboxKind.TournamentPrize).ToList();
        Assert.Equal(4, prizes.Count);
        Assert.All(prizes, m => Assert.Equal(Currency.Jewel, m.Currency));
        Assert.Equal(50, prizes.Single(m => m.UserId == p[1]).Amount);
        Assert.Equal(25, prizes.Single(m => m.UserId == p[0]).Amount);

        var board = await service.GetBoardAsync(p[1], ct);
        Assert.Equal([1, 2, 3, 3], board.Live!.Prizes.Select(x => x.Place));
    }

    [Fact]
    public async Task APrizeAlreadyPaid_IsNotPaidAgain()
    {
        var p = await StartBracketAsync(4);
        tournaments.Prizes.Add(new TournamentPrize(Current.Id, p[0], 1, 50, Quarter));
        Match(2, 0).Resolve(TournamentMatchResult.Played, p[0], Quarter.AddDays(1));
        Match(2, 1).Resolve(TournamentMatchResult.Played, p[1], Quarter.AddDays(1));
        await scheduler.TickAsync(ct);
        Match(3, 0).Resolve(TournamentMatchResult.Played, p[0], Quarter.AddDays(2));

        await scheduler.TickAsync(ct);

        Assert.Equal(0, Jewels(p[0]));
        Assert.Equal(25, Jewels(p[1]));
    }

    [Fact]
    public async Task NobodyInTheFinal_NoChampion_FinalistsGetTheSemifinalPrize()
    {
        var p = await StartBracketAsync(4);
        Match(2, 0).Resolve(TournamentMatchResult.Played, p[0], Quarter.AddDays(1));
        Match(2, 1).Resolve(TournamentMatchResult.Played, p[1], Quarter.AddDays(1));
        await scheduler.TickAsync(ct);

        At(Quarter.AddDays(2).AddHours(1));
        await scheduler.TickAsync(ct);

        Assert.Equal(TournamentMatchResult.NoShow, Match(3, 0).Result);
        Assert.All(p, id => Assert.Equal(10, Jewels(id)));
    }

    [Fact]
    public async Task DevClock_GoesFromRegistrationToThePrize()
    {
        var p = await RegisterAsync(4);

        await scheduler.AdvanceClockAsync(ct);
        Assert.Equal(TournamentStatus.Running, Current.Status);

        await scheduler.AdvanceClockAsync(ct);
        Assert.Equal(bed.Now, Current.Window(2).StartsAt);

        // Ninguém clicou Pronto: às 21h os dois de cada semifinal saem e a final fica sem ninguém.
        await scheduler.AdvanceClockAsync(ct);
        Assert.Equal(TournamentStatus.Finished, Current.Status);
        Assert.All(p, id => Assert.Equal(10, Jewels(id)));
    }
}
