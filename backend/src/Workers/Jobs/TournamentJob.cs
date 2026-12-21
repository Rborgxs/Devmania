using DevMania.Application.Features.Tournaments;
using Quartz;

namespace DevMania.Workers.Jobs;

[DisallowConcurrentExecution]
public sealed class TournamentJob(IServiceScopeFactory scopes, ILogger<TournamentJob> logger) : IJob
{
    public static readonly JobKey Key = new("tournament", "tournaments");

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var report = await scope.ServiceProvider.GetRequiredService<TournamentScheduler>().TickAsync(cancellationToken);
        if (report.Created + report.Started + report.Cancelled + report.Resolved + report.Paid > 0)
        {
            logger.LogInformation("Torneio: {Created} criado(s), {Started} começado(s), {Cancelled} cancelado(s), " +
                "{Resolved} partida(s) resolvida(s), {Paid} prêmio(s) pago(s)",
                report.Created, report.Started, report.Cancelled, report.Resolved, report.Paid);
        }
    }
}
