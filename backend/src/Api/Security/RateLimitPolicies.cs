using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DevMania.Api.Security;

/// <summary>Limites por IP nos endpoints de conta, contra força bruta e abuso do envio de e-mail.</summary>
public static class RateLimitPolicies
{
    public const string Auth = "auth";
    public const string EmailCode = "email-code";

    /// <summary>
    /// <c>RateLimiting:Enabled</c> = false desliga os limites (usado só nos testes de integração,
    /// que fazem muitas chamadas do mesmo "IP").
    /// </summary>
    public static IServiceCollection AddGameRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var enabled = configuration.GetValue("RateLimiting:Enabled", true);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(Auth, context => enabled
                ? RateLimitPartition.GetFixedWindowLimiter(
                    PartitionKey(context),
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 })
                : RateLimitPartition.GetNoLimiter(PartitionKey(context)));

            options.AddPolicy(EmailCode, context => enabled
                ? RateLimitPartition.GetFixedWindowLimiter(
                    PartitionKey(context),
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 })
                : RateLimitPartition.GetNoLimiter(PartitionKey(context)));

            options.OnRejected = async (context, cancellationToken) =>
            {
                var problem = new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = "Muitas requisições",
                    Detail = "Você fez muitas tentativas em pouco tempo. Aguarde alguns minutos."
                };
                problem.Extensions["code"] = "rate_limited";
                await context.HttpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
            };
        });

        return services;
    }

    private static string PartitionKey(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "desconhecido";
}
