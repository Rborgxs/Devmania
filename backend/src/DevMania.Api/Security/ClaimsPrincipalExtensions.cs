using System.Security.Claims;
using DevMania.Application.Common;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DevMania.Api.Security;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Id do jogador, lido do claim <c>sub</c> do JWT.</summary>
    public static Guid GetUserId(this ClaimsPrincipal user)
    {
        var sub = user.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(sub, out var id)
            ? id
            : throw new AppException(AppErrorKind.Unauthorized, "invalid_token", "Sessão inválida. Entre de novo.");
    }
}
