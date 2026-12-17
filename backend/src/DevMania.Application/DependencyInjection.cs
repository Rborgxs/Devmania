using DevMania.Application.Common;
using DevMania.Application.Features.Auth;
using DevMania.Application.Features.Players;
using DevMania.Application.Features.Practice;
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

        return services;
    }
}
