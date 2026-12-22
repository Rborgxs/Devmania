using DevMania.Application.Features.Social;
using System.Collections.Concurrent;
using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Domain.Common;
using Microsoft.AspNetCore.SignalR;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DevMania.Api.Realtime;

public sealed class SubUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) => connection.User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
}

public sealed class GameHubFilter(ILogger<GameHubFilter> logger) : IHubFilter
{
    // Presença dos amigos: qualquer hub conectado conta como online; a última conexão que cai grava o "visto por último".
    public async Task OnConnectedAsync(HubLifetimeContext context, Func<HubLifetimeContext, Task> next)
    {
        if (UserIdOf(context) is { } userId)
        {
            context.ServiceProvider.GetRequiredService<PresenceService>().Connected(userId);
        }

        await next(context);
    }

    public async Task OnDisconnectedAsync(HubLifetimeContext context, Exception? exception, Func<HubLifetimeContext, Exception?, Task> next)
    {
        try
        {
            await next(context, exception);
        }
        finally
        {
            if (UserIdOf(context) is { } userId)
            {
                try
                {
                    await context.ServiceProvider.GetRequiredService<PresenceService>().DisconnectedAsync(userId, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Não foi possível gravar o visto por último de {UserId}", userId);
                }
            }
        }
    }

    private static Guid? UserIdOf(HubLifetimeContext context) =>
        Guid.TryParse(context.Context.UserIdentifier, out var id) ? id : null;

    public async ValueTask<object?> InvokeMethodAsync(HubInvocationContext context, Func<HubInvocationContext, ValueTask<object?>> next)
    {
        try
        {
            return await next(context);
        }
        catch (AppException ex)
        {
            throw new HubException(ex.Message);
        }
        catch (DomainException ex)
        {
            throw new HubException(ex.Message);
        }
        catch (Exception ex) when (ex is not HubException and not OperationCanceledException)
        {
            logger.LogError(ex, "Erro no hub {Hub}.{Method}", context.Hub.GetType().Name, context.HubMethodName);
            throw new HubException("Algo deu errado do nosso lado. Tente de novo em instantes.");
        }
    }
}

public sealed class DuelConnectionTracker
{
    private readonly ConcurrentDictionary<Guid, int> counts = new();

    public void Connected(Guid userId) => counts.AddOrUpdate(userId, 1, (_, n) => n + 1);

    public bool Disconnected(Guid userId)
    {
        while (true)
        {
            if (!counts.TryGetValue(userId, out var n))
            {
                return true;
            }

            if (n <= 1 ? counts.TryRemove(new KeyValuePair<Guid, int>(userId, n)) : counts.TryUpdate(userId, n - 1, n))
            {
                return n <= 1;
            }
        }
    }
}

public sealed class DuelHubNotifier(IHubContext<DuelHub> hub) : IDuelNotifier
{
    public Task ToMatchAsync(Guid matchId, string eventName, object payload) =>
        hub.Clients.Group(DuelHub.GroupOf(matchId)).SendAsync(eventName, payload);

    public Task ToPlayerAsync(Guid userId, string eventName, object payload) =>
        hub.Clients.User(userId.ToString()).SendAsync(eventName, payload);
}

public sealed class MatchmakingHubNotifier(IHubContext<MatchmakingHub> hub) : IMatchmakingNotifier
{
    public Task ToPlayerAsync(Guid userId, string eventName, object payload) =>
        hub.Clients.User(userId.ToString()).SendAsync(eventName, payload);
}

public sealed class BackgroundValidationScheduler(ILogger<BackgroundValidationScheduler> logger) : IValidationScheduler
{
    public void Schedule(Guid matchId, Func<Task> drain) =>
        _ = Task.Run(async () =>
        {
            try
            {
                await drain();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Erro ao validar os envios da partida {MatchId}", matchId);
            }
        });
}
