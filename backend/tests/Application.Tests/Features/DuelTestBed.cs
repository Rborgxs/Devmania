using DevMania.Application.Common;
using DevMania.Application.Abstractions;
using DevMania.Application.Features.Duels;
using DevMania.Application.Features.Fix;
using DevMania.Application.Features.Style;
using DevMania.Application.Features.Leagues;
using DevMania.Application.Features.Social;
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
    public InMemoryFixes Fixes { get; } = new();
    public InMemoryStyleTemplates StyleTemplates { get; } = new();
    public FakeStyleRenderer StyleRenderer { get; } = new();
    public InMemorySocial Social { get; } = new();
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
    public FixVariantGenerator FixGenerator { get; }

    public DuelTestBed()
    {
        var calendar = new GameCalendar(Time);
        FixGenerator = new FixVariantGenerator(Fixes, Sandbox, Random, UnitOfWork, calendar, NullLogger<FixVariantGenerator>.Instance);
        var scopes = new FakeScopeFactory(new Dictionary<Type, Func<object>>
        {
            [typeof(DuelPersistence)] = () => new DuelPersistence(Players, Masters, Matches, Problems, Recent, Reports, Submissions, Ledger,
                new LeagueService(Leagues, Players, UnitOfWork), new StreakService(Social, Players, Ledger, calendar), UnitOfWork),
            [typeof(IFixRepository)] = () => Fixes,
            [typeof(FixVariantGenerator)] = () => FixGenerator,
            [typeof(IStyleRenderer)] = () => StyleRenderer,
            [typeof(IStyleTemplateRepository)] = () => StyleTemplates,
            [typeof(StyleReferenceService)] = () => new StyleReferenceService(StyleTemplates, StyleRenderer, UnitOfWork, calendar,
                NullLogger<StyleReferenceService>.Instance)
        });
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
    public Guid AddPlayer(string name, bool placed = true, int? fitRating = null, League? league = null)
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

        var playerLeague = PlayerLeague.CreateUnplaced(id);
        if (placed) playerLeague.CompletePlacement(150);
        if (league is { } forced) playerLeague.ForceDivision(forced, 4);
        Players.Add(playerLeague);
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

    /// <summary>
    /// Projeto do Fix com 6 linhas que viram bug, cada uma com a marca de um teste
    /// (o <see cref="CodeMarkerSandbox"/> passa o teste n se a marca "Tn" estiver no código).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> FixFiles = new Dictionary<string, string>
    {
        ["app.js"] = string.Join("\n",
            "function a() {",
            "  const x = 1; // T101",
            "  return x; // T102",
            "}",
            "function b() {",
            "  const y = 2; // T103",
            "  return y; // T104",
            "}",
            "function c() {",
            "  const z = 3; // T105",
            "  return z; // T106",
            "}",
            "module.exports = { a, b, c };")
    };

    /// <summary>Dois jogadores de Safira entram na fila do Fix e são pareados; o projeto da rodada já está no ar.</summary>
    public async Task<(Guid A, Guid B, Guid MatchId)> StartFixAsync()
    {
        foreach (var difficulty in new[] { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard })
        {
            Fixes.AddProject((int)difficulty, difficulty, League.Safira, FixFiles, 101, 102, 103, 104, 105, 106);
        }

        var a = AddPlayer("Arthur", league: League.Safira);
        var b = AddPlayer("Morgana", league: League.Safira);
        await Matchmaking.EnterAsync(a, GameMode.Fix, CancellationToken.None);
        await Matchmaking.EnterAsync(b, GameMode.Fix, CancellationToken.None);
        await Matchmaking.TickAsync(CancellationToken.None);
        var matchId = Registry.ActiveMatchOf(a)!.Match.Id;
        await JoinAllAsync(matchId, a, b);
        return (a, b, matchId);
    }

    /// <summary>Duas telas por dificuldade de Rubi (sem imagem: a partida renderiza na hora) e dois jogadores de Rubi pareados no Style.</summary>
    public async Task<(Guid A, Guid B, Guid MatchId)> StartStyleAsync()
    {
        var id = 1;
        foreach (var difficulty in new[] { Difficulty.Medium, Difficulty.Medium, Difficulty.Hard, Difficulty.Hard })
        {
            StyleTemplates.Templates.Add(new StyleTemplate(id++, $"Tela {id}", "Copie a tela.", League.Rubi, difficulty,
                "<div>BLOCO:100</div>", 200, 150));
        }

        var a = AddPlayer("Arthur", league: League.Rubi);
        var b = AddPlayer("Morgana", league: League.Rubi);
        await Matchmaking.EnterAsync(a, GameMode.Style, CancellationToken.None);
        await Matchmaking.EnterAsync(b, GameMode.Style, CancellationToken.None);
        await Matchmaking.TickAsync(CancellationToken.None);
        var matchId = Registry.ActiveMatchOf(a)!.Match.Id;
        await JoinAllAsync(matchId, a, b);
        return (a, b, matchId);
    }

    /// <summary>Envio do Fix: os arquivos da rodada com as linhas de <paramref name="restoredLines"/> devolvidas.</summary>
    public Task SubmitFixAsync(Guid userId, Guid matchId, params string[] restoredLines)
    {
        var live = Registry.Get(matchId)!;
        var files = live.CurrentFix!.Files.ToDictionary(f => f.Key, f => f.Value + "\n" + string.Join("\n", restoredLines));
        return Coordinator.SubmitAsync(userId, matchId, System.Text.Json.JsonSerializer.Serialize(files), CancellationToken.None);
    }

    public Task SubmitAsync(Guid userId, Guid matchId, bool passes) =>
        Coordinator.SubmitAsync(userId, matchId, passes ? "function f(x) { return x; } // PASS" : "function f(x) { return 0; }", CancellationToken.None);

    private sealed class FakeScopeFactory(IReadOnlyDictionary<Type, Func<object>> services) : IServiceScopeFactory
    {
        public IServiceScope CreateScope() => new Scope(services);

        private sealed class Scope(IReadOnlyDictionary<Type, Func<object>> services) : IServiceScope, IServiceProvider
        {
            public IServiceProvider ServiceProvider => this;
            public object? GetService(Type serviceType) => services.TryGetValue(serviceType, out var create) ? create() : null;
            public void Dispose() { }
        }
    }
}
