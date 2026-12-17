using DevMania.Application.Common;
using DevMania.Application.Features.Duels;
using DevMania.Application.Features.Leagues;
using DevMania.Application.Tests.Fakes;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace DevMania.Application.Tests.Features;

/// <summary>
/// Monta o duelo inteiro em memória: coordenador, matchmaking e colocação com repositórios,
/// sandbox, notificador e relógio falsos. Nenhum banco, hub ou Piston.
/// </summary>
public sealed class DuelTestBed
{
    public static readonly DateTimeOffset Start = new(2026, 12, 17, 15, 0, 0, TimeSpan.Zero);

    public FakeTimeProvider Time { get; } = new(Start);
    public InMemoryPlayers Players { get; } = new();
    public InMemoryMasters Masters { get; } = new();
    public InMemoryDuelProblems Problems { get; } = new();
    public InMemoryMatches Matches { get; } = new();
    public InMemoryRecentChallenges Recent { get; } = new();
    public InMemoryReports Reports { get; } = new();
    public InMemorySubmissions Submissions { get; } = new();
    public InMemoryLedger Ledger { get; } = new();
    public InMemoryLeagues Leagues { get; } = new();
    public FakeUnitOfWork UnitOfWork { get; } = new();
    public RecordingNotifier Notifier { get; } = new();
    public CodeMarkerSandbox Sandbox { get; } = new();
    public ManualValidationScheduler Scheduler { get; } = new();
    public FixedRandom Random { get; } = new(value: 0.0);
    public MatchRegistry Registry { get; } = new();
    public MatchmakingQueue Queue { get; } = new();

    public DuelCoordinator Coordinator { get; }
    public MatchmakingService Matchmaking { get; }
    public PlacementService Placement { get; }

    public DuelTestBed()
    {
        var calendar = new GameCalendar(Time);
        var scopes = new FakeScopeFactory(() => new DuelPersistence(Players, Masters, Matches, Problems, Recent, Reports, Submissions, Ledger,
            new LeagueService(Leagues, Players, UnitOfWork), UnitOfWork));
        Coordinator = new DuelCoordinator(Registry, scopes, Notifier, Sandbox, Scheduler, Random, calendar, NullLogger<DuelCoordinator>.Instance);
        Matchmaking = new MatchmakingService(Queue, Registry, Coordinator, scopes, Notifier, calendar, NullLogger<MatchmakingService>.Instance);
        Placement = new PlacementService(Players, Problems, Registry, Coordinator);

        // Madeira: 4 fáceis e 2 médias; Pedra: 2 fáceis (para testar a liga mais próxima).
        foreach (var id in new[] { 1, 2, 3, 4 }) Problems.AddProblem(id, League.Madeira, Difficulty.Easy);
        foreach (var id in new[] { 11, 12 }) Problems.AddProblem(id, League.Madeira, Difficulty.Medium);
        foreach (var id in new[] { 21, 22 }) Problems.AddProblem(id, League.Pedra, Difficulty.Easy);

        // Colocação: 3 problemas reservados.
        Problems.AddProblem(901, League.Madeira, Difficulty.Easy, placement: true);
        Problems.AddProblem(902, League.Madeira, Difficulty.Medium, placement: true);
        Problems.AddProblem(903, League.Madeira, Difficulty.Hard, placement: true);
        Problems.Placement.AddRange([new PlacementChallenge(1, Difficulty.Easy, 901), new PlacementChallenge(2, Difficulty.Medium, 902),
            new PlacementChallenge(3, Difficulty.Hard, 903)]);
    }

    public DateTime Now => Time.Now.UtcDateTime;

    /// <summary>Jogador com perfil (50 de ouro), ratings em 500 e, se pedido, colocação feita (Pedra 3).</summary>
    public Guid AddPlayer(string name, bool placed = true, int? fitRating = null)
    {
        var id = Guid.NewGuid();
        var profile = PlayerProfile.Create(id, name, 1, Now);
        profile.GrantSignupBonus(Now);
        Players.Add(profile);

        foreach (var rating in PlayerModeRating.CreateInitial(id))
        {
            if (fitRating is { } target && rating.Mode == GameMode.Fit)
            {
                // Ajusta o rating jogando partidas "de mentira" até chegar perto do alvo.
                while (rating.Rating < target) rating.ApplyRankedResult(rating.Rating, true, Now.AddDays(-30));
            }

            Players.Ratings.Add(rating);
        }

        var league = PlayerLeague.CreateUnplaced(id);
        if (placed) league.CompletePlacement(150);
        Players.Add(league);
        return id;
    }

    public int Gold(Guid userId) => Players.Profiles.Single(p => p.UserId == userId).GoldBalance;
    public int FitRating(Guid userId) => Players.Ratings.Single(r => r.UserId == userId && r.Mode == GameMode.Fit).Rating;

    /// <summary>Dois jogadores entram na fila e são pareados.</summary>
    public async Task<(Guid A, Guid B, Guid MatchId)> StartRankedAsync()
    {
        var a = AddPlayer("Arthur");
        var b = AddPlayer("Morgana");
        await Matchmaking.EnterAsync(a, GameMode.Fit, CancellationToken.None);
        await Matchmaking.EnterAsync(b, GameMode.Fit, CancellationToken.None);
        await Matchmaking.TickAsync(CancellationToken.None);
        var matchId = Registry.ActiveMatchOf(a)!.Match.Id;

        // Os dois abrem a tela do duelo (sem isso, perdem por abandono em 30 s).
        await JoinAllAsync(matchId, a, b);
        return (a, b, matchId);
    }

    /// <summary>Os jogadores entram na partida; o aviso de "adversário entrou" da primeira entrada é descartado.</summary>
    public async Task JoinAllAsync(Guid matchId, params Guid[] players)
    {
        foreach (var player in players)
        {
            await Coordinator.JoinAsync(player, matchId, CancellationToken.None);
        }

        Notifier.All.RemoveAll(s => s.Event == DuelEvents.OpponentReconnected);
    }

    public Task SubmitAsync(Guid userId, Guid matchId, bool passes) =>
        Coordinator.SubmitAsync(userId, matchId, passes ? "function f(x) { return x; } // PASS" : "function f(x) { return 0; }", CancellationToken.None);

    private sealed class FakeScopeFactory(Func<DuelPersistence> create) : IServiceScopeFactory
    {
        public IServiceScope CreateScope() => new Scope(create);

        private sealed class Scope(Func<DuelPersistence> create) : IServiceScope, IServiceProvider
        {
            public IServiceProvider ServiceProvider => this;
            public object? GetService(Type serviceType) => serviceType == typeof(DuelPersistence) ? create() : null;
            public void Dispose() { }
        }
    }
}
