using DevMania.Application.Common;
using DevMania.Application.Features.Academy;
using DevMania.Application.Features.Auth;
using DevMania.Application.Features.Duels;

using DevMania.Application.Features.Fix;
using DevMania.Application.Features.Guilds;

using DevMania.Application.Features.Style;
using DevMania.Application.Features.Leagues;
using DevMania.Application.Features.Mentor;
using DevMania.Application.Features.Pets;
using DevMania.Application.Features.World;
using DevMania.Application.Features.Players;
using DevMania.Application.Features.Practice;
using DevMania.Application.Features.Shop;
using DevMania.Application.Features.Social;
using DevMania.Application.Features.Solutions;
using DevMania.Application.Features.Tournaments;
using DevMania.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DevMania.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<GameCalendar>();

        services.AddScoped<AuthService>();
        services.AddScoped<PlayerService>();
        services.AddScoped<PlayerOverviewService>();
        services.AddScoped<PlayerLookupService>();
        services.AddScoped<AccountService>();
        services.AddScoped<DevSeedService>();
        services.AddScoped<LedgerDescriber>();
        services.AddScoped<QuestScheduler>();
        services.AddScoped<PracticeService>();
        services.AddScoped<TerminalService>();

        // Duelos: gravações e consultas por escopo. O estado ao vivo fica em AddLiveDuels.
        services.AddScoped<DuelPersistence>();
        services.AddScoped<MatchQueryService>();
        services.AddScoped<DuelProblemAdminService>();

        // Fix: geração de variantes, usada pelo job do Workers e pela partida.
        services.AddScoped<FixVariantGenerator>();
        services.AddScoped<FixStockService>();

        // Style: imagens de referência, usadas pelo job do Workers e pela partida.
        services.AddScoped<StyleReferenceService>();

        // Ligas e economia.
        services.AddScoped<LeagueService>();
        services.AddScoped<WeeklyCloseService>();
        services.AddScoped<ShopService>();
        services.AddScoped<DevWalletService>();
        services.AddScoped<DevLeagueService>();

        // Mundo: Veterinário.
        services.AddScoped<PetService>();
        services.AddScoped<AvatarAppearanceService>();

        services.AddScoped<StreakService>();
        services.AddScoped<InboxService>();
        services.AddScoped<FriendService>();
        services.AddScoped<PetCareReminderService>();
        services.AddScoped<HouseService>();

        // Mestre por regras.
        services.AddScoped<MentorService>();
        services.AddScoped<AcademyService>();
        services.AddScoped<TopicStatsRecomputer>();

        // Soluções da Prática.
        services.AddSingleton<CommentThrottle>();
        services.AddScoped<SolutionRecorder>();
        services.AddScoped<SolutionService>();

        // Taberna e guildas (o GuildService fala com o hub: fica em AddLiveDuels).
        services.AddSingleton<ChatThrottle>();
        services.AddScoped<ChatService>();
        services.AddScoped<GuildActivityRecorder>();
        services.AddScoped<GuildEventService>();

        // Torneios: o relógio roda no Workers; o fim do duelo grava o vencedor na chave.
        services.AddScoped<TournamentScheduler>();
        services.AddScoped<IMatchFinishedListener, TournamentMatchListener>();

        return services;
    }

    public static IServiceCollection AddLiveDuels(this IServiceCollection services)
    {
        // Taberna: presença em memória, como as partidas.
        services.AddSingleton<WorldPresence>();
        services.AddSingleton<HouseChatStore>();

        services.AddSingleton<MatchRegistry>();
        services.AddSingleton<MatchmakingQueue>();
        services.AddSingleton<DuelCoordinator>();
        services.AddSingleton<MatchmakingService>();
        services.AddScoped<PlacementService>();

        services.AddSingleton<FriendlyDuelBoard>();
        services.AddSingleton<OnlinePresence>();
        services.AddScoped<PresenceService>();
        services.AddScoped<FriendDuelService>();
        services.AddScoped<FriendlyDuelService>();
        services.AddScoped<GuildService>();

        // O Pronto do torneio cria o duelo ao vivo.
        services.AddScoped<TournamentService>();

        return services;
    }
}
