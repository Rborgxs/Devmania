using System.Security.Claims;
using DevMania.Application.Abstractions;
using DevMania.Infrastructure.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DevMania.Api.Security;

// Confere o SecurityStamp do token com o do usuário. Guarda o valor por alguns segundos para não ir ao banco
// em toda requisição: uma sessão encerrada cai em até StampCacheSeconds.
public static class SessionStamp
{
    public const int StampCacheSeconds = 15;

    public static async Task<bool> IsCurrentAsync(ClaimsPrincipal? principal, IServiceProvider services, CancellationToken cancellationToken)
    {
        var sub = principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        var stamp = principal?.FindFirst(JwtTokenService.StampClaim)?.Value;
        if (!Guid.TryParse(sub, out var userId) || string.IsNullOrEmpty(stamp))
        {
            return false;
        }

        var cache = services.GetRequiredService<IMemoryCache>();
        var key = $"stamp:{userId}";
        if (!cache.TryGetValue(key, out string? current))
        {
            current = await services.GetRequiredService<IIdentityService>().GetSecurityStampAsync(userId, cancellationToken);
            cache.Set(key, current, TimeSpan.FromSeconds(StampCacheSeconds));
        }

        return current is not null && string.Equals(current, stamp, StringComparison.Ordinal);
    }

    public static void Forget(IServiceProvider services, Guid userId) =>
        services.GetRequiredService<IMemoryCache>().Remove($"stamp:{userId}");
}
