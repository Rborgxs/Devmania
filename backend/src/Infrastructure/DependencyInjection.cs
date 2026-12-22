using DevMania.Application.Abstractions;
using DevMania.Infrastructure.Common;
using DevMania.Infrastructure.Data;
using DevMania.Infrastructure.Email;
using DevMania.Infrastructure.Identity;
using DevMania.Infrastructure.Sandbox;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DevMania.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration, bool isDevelopment)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection não configurada. Use dotnet user-secrets ou a variável ConnectionStrings__DefaultConnection.");
        }

        services.AddDbContext<DevManiaDbContext>(options => options.UseMySQL(connectionString));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IPlayerRepository, PlayerRepository>();
        services.AddScoped<ILedgerRepository, LedgerRepository>();
        services.AddScoped<IPlayerOverviewQueries, PlayerOverviewQueries>();
        services.AddScoped<IMasterRepository, MasterRepository>();
        services.AddScoped<IEmailVerificationRepository, EmailVerificationRepository>();
        services.AddScoped<IQuestRepository, QuestRepository>();
        services.AddScoped<IQuestProgressRepository, QuestProgressRepository>();
        services.AddScoped<ISubmissionRepository, SubmissionRepository>();
        services.AddScoped<ITerminalCommandRepository, TerminalCommandRepository>();
        services.AddScoped<IDuelProblemRepository, DuelProblemRepository>();
        services.AddScoped<IMatchRepository, MatchRepository>();
        services.AddScoped<IRecentChallengeRepository, RecentChallengeRepository>();
        services.AddScoped<IPlayerReportRepository, PlayerReportRepository>();
        services.AddScoped<ILeagueRepository, LeagueRepository>();
        services.AddScoped<IShopRepository, ShopRepository>();
        services.AddScoped<ISocialRepository, SocialRepository>();
        services.AddScoped<IMentorRepository, MentorRepository>();
        services.AddScoped<IAcademyRepository, AcademyRepository>();
        services.AddScoped<IGuildRepository, GuildRepository>();
        services.AddScoped<IChatRepository, ChatRepository>();
        services.AddScoped<ISolutionRepository, SolutionRepository>();
        services.AddScoped<ITournamentRepository, TournamentRepository>();
        services.AddScoped<IFixRepository, FixRepository>();
        services.AddScoped<IStyleTemplateRepository, Style.StyleTemplateRepository>();

        // Um Chromium por processo, aberto na primeira tela renderizada.
        services.AddSingleton<IStyleRenderer, Style.PlaywrightStyleRenderer>();
        services.AddSingleton<IAdminPolicy, AdminPolicy>();

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789_.-";
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<DevManiaDbContext>()
            .AddErrorDescriber<PortugueseIdentityErrorDescriber>();

        services.AddScoped<IIdentityService, IdentityService>();

        services.AddOptions<JwtOptions>().Bind(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<IJwtTokenService, JwtTokenService>();

        services.AddOptions<SmtpOptions>().Bind(configuration.GetSection(SmtpOptions.SectionName));
        var smtpConfigured = configuration.GetSection(SmtpOptions.SectionName).Get<SmtpOptions>()?.IsConfigured == true;
        if (smtpConfigured || !isDevelopment)
        {
            services.AddScoped<IEmailSender, SmtpEmailSender>();
        }
        else
        {
            services.AddScoped<IEmailSender, LogEmailSender>();
        }

        services.AddOptions<SandboxOptions>().Bind(configuration.GetSection(SandboxOptions.SectionName));
        var sandbox = configuration.GetSection(SandboxOptions.SectionName).Get<SandboxOptions>() ?? new SandboxOptions();
        if (sandbox.Provider == SandboxProvider.Local)
        {
            // O executor local roda o código do jogador direto na máquina, sem isolamento.
            if (!isDevelopment)
            {
                throw new InvalidOperationException(
                    "Sandbox:Provider = Local só é permitido no ambiente Development: ele roda o código do jogador sem isolamento. " +
                    "Use Sandbox:Provider = Piston.");
            }

            services.AddSingleton<ISandboxClient, LocalNodeSandboxClient>();
        }
        else
        {
            services.AddHttpClient<ISandboxClient, PistonSandboxClient>((provider, client) =>
            {
                var options = provider.GetRequiredService<IOptions<SandboxOptions>>().Value;
                client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(options.HttpTimeoutSeconds);
            });
        }

        services.AddSingleton<IRandomSource, RandomSource>();

        return services;
    }
}
