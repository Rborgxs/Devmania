using DevMania.Application.Common;
using DevMania.Application.Features.Auth;
using DevMania.Application.Features.Duels;
using DevMania.Application.Features.Fix;
using DevMania.Application.Features.Style;
using DevMania.Application.Features.Leagues;
using DevMania.Application.Features.Pets;
using DevMania.Application.Features.World;
using DevMania.Application.Features.Players;
using DevMania.Application.Features.Practice;
using DevMania.Application.Features.Shop;
using DevMania.Application.Features.Social;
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

        // Fix (fase 5a): geração de variantes, usada pelo job do Workers e pela partida.
        services.AddScoped<FixVariantGenerator>();
        services.AddScoped<FixStockService>();

        // Style (fase 5b): imagens de referência, usadas pelo job do Workers e pela partida.
        services.AddScoped<StyleReferenceService>();

        // Ligas e economia (fase 4).
        services.AddScoped<LeagueService>();
        services.AddScoped<WeeklyCloseService>();
        services.AddScoped<ShopService>();
        services.AddScoped<DevWalletService>();
        services.AddScoped<DevLeagueService>();

        // Mundo (fase 5c): Veterinário.
        services.AddScoped<PetService>();
        services.AddScoped<AvatarAppearanceService>();

        services.AddScoped<StreakService>();
        services.AddScoped<InboxService>();
        services.AddScoped<FriendService>();
        services.AddScoped<PetCareReminderService>();

        return services;
    }

    /// <summary>
    /// Duelos ao vivo: estado em memória (singletons), fila e colocação. Dependem das abstrações de
    /// tempo real (<c>IDuelNotifier</c>, <c>IMatchmakingNotifier</c>, <c>IValidationScheduler</c>),
    /// que só a Api implementa (SignalR). Por isso o Workers não chama este método.
    /// </summary>
    public static IServiceCollection AddLiveDuels(this IServiceCollection services)
    {
        // Taberna (fase 5c): presença em memória, como as partidas.
        services.AddSingleton<TavernPresence>();

        services.AddSingleton<MatchRegistry>();
        services.AddSingleton<MatchmakingQueue>();
        services.AddSingleton<DuelCoordinator>();
        services.AddSingleton<MatchmakingService>();
        services.AddScoped<PlacementService>();

        return services;
    }
}
