using DevMania.Application.Features.Social;
using Quartz;

namespace DevMania.Workers.Jobs;

[DisallowConcurrentExecution]
public sealed class PetCareReminderJob(IServiceScopeFactory scopes, ILogger<PetCareReminderJob> logger) : IJob
{
    public static readonly JobKey Key = new("pet-care-reminder", "pets");

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var sent = await scope.ServiceProvider.GetRequiredService<PetCareReminderService>().SendAsync(cancellationToken);
        logger.LogInformation("Lembrete dos pets: {Sent} aviso(s) enviado(s)", sent);
    }
}
