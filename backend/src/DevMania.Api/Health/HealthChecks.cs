using System.Text.Json;
using DevMania.Application.Abstractions;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DevMania.Api.Health;

/// <summary>Verifica se o sandbox responde: o Node.js local no desenvolvimento ou o Piston no deploy (seção 15.7).</summary>
public sealed class SandboxHealthCheck(ISandboxClient sandbox) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await sandbox.IsHealthyAsync(cancellationToken)
            ? HealthCheckResult.Healthy($"Sandbox respondeu ({string.Join(", ", sandbox.SupportedLanguages)}).")
            : new HealthCheckResult(context.Registration.FailureStatus,
                "Sandbox não respondeu. No sandbox local, confira se o Node.js está instalado; no Piston, o túnel SSH ou o container.");
}

/// <summary>Resposta JSON do /health, com o estado de cada dependência.</summary>
public static class HealthResponseWriter
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public static Task WriteAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json; charset=utf-8";

        var body = new
        {
            status = report.Status.ToString(),
            totalDurationMs = Math.Round(report.TotalDuration.TotalMilliseconds),
            checks = report.Entries.ToDictionary(
                e => e.Key,
                e => new
                {
                    status = e.Value.Status.ToString(),
                    description = e.Value.Description,
                    durationMs = Math.Round(e.Value.Duration.TotalMilliseconds)
                })
        };

        return context.Response.WriteAsync(JsonSerializer.Serialize(body, Options));
    }
}
