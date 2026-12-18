using DevMania.Application.Common;
using DevMania.Application.Features.Leagues;
using Quartz;

namespace DevMania.Workers.Jobs;

/// <summary>
/// Virada da semana das ligas (seção 5.4): domingo à 0h em São Paulo e uma vez ao iniciar o
/// Workers, para pegar uma virada perdida enquanto ele estava fora do ar. O fechamento é
/// idempotente: rodar sem semana vencida não muda nada.
/// </summary>
[DisallowConcurrentExecution]
public sealed class WeeklyLeagueJob(IServiceScopeFactory scopes, GameCalendar calendar, ILogger<WeeklyLeagueJob> logger) : IJob
{
    public static readonly JobKey Key = new("weekly-league-close", "leagues");

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var close = scope.ServiceProvider.GetRequiredService<WeeklyCloseService>();

        var report = await close.CloseDueWeeksAsync(calendar.UtcNow, cancellationToken);

        logger.LogInformation(
            "Virada das ligas: {Closed} semana(s) fechada(s); semana atual {WeekId} ({StartsAt:u} a {EndsAt:u}); {Placed} jogador(es) colocados em grupos",
            report.ClosedWeeks.Count, report.CurrentWeekId, report.CurrentWeekStartsAt, report.CurrentWeekEndsAt, report.PlacedInGroups);
    }
}
