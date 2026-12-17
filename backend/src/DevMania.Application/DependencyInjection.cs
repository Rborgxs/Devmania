using DevMania.Application.Common;
using DevMania.Application.Features.Auth;
using DevMania.Application.Features.Duels;
using DevMania.Application.Features.Leagues;
using DevMania.Application.Features.Players;
using DevMania.Application.Features.Practice;
using DevMania.Application.Features.Shop;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DevMania.Application;

public static class DependencyInjection
{
    /// <summary>Registra os casos de uso. As implementações das abstrações vêm da Infrastructure.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<GameCalendar>();

        services.AddScoped<AuthService>();
        services.AddScoped<PlayerService>();
        services.AddScoped<QuestScheduler>();
        services.AddScoped<PracticeService>();
        services.AddScoped<TerminalService>();

        // Duelos (fase 3): gravações e consultas por escopo. O estado ao vivo fica em AddLiveDuels.
        services.AddScoped<DuelPersistence>();
        services.AddScoped<MatchQueryService>();
        services.AddScoped<DuelProblemAdminService>();

        // Ligas e economia (fase 4).
        services.AddScoped<LeagueService>();
        services.AddScoped<WeeklyCloseService>();
        services.AddScoped<ShopService>();
        services.AddScoped<DevWalletService>();

        return services;
    }

    /// <summary>
    /// Duelos ao vivo: estado em memória (singletons), fila e colocação. Dependem das abstrações de
    /// tempo real (<c>IDuelNotifier</c>, <c>IMatchmakingNotifier</c>, <c>IValidationScheduler</c>),
    /// que só a Api implementa (SignalR). Por isso o Workers não chama este método.
    /// </summary>
    public static IServiceCollection AddLiveDuels(this IServiceCollection services)
    {
        services.AddSingleton<MatchRegistry>();
        services.AddSingleton<MatchmakingQueue>();
        services.AddSingleton<DuelCoordinator>();
        services.AddSingleton<MatchmakingService>();
        services.AddScoped<PlacementService>();

        return services;
    }
}
