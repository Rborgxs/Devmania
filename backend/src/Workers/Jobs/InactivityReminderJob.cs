using DevMania.Application.Features.Mentor;
using Quartz;

namespace DevMania.Workers.Jobs;

[DisallowConcurrentExecution]
public sealed class InactivityReminderJob(IServiceScopeFactory scopes, ILogger<InactivityReminderJob> logger) : IJob
{
    public static readonly JobKey Key = new(" {Count} enviado(s):inactivity-reminder", "mentor");

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var count = await scope.ServiceProvider.GetRequiredService<MentorService>().SendInactivityRemindersAsync(cancellationToken);
        logger.LogInformation("Lembretes de inatividade", count);
    }
}
