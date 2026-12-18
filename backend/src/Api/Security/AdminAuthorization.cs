using DevMania.Application.Abstractions;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DevMania.Api.Security;

/// <summary>Política "Admin": o e-mail do token precisa estar em <c>Admin:Emails</c>.</summary>
public static class AdminAuthorization
{
    public const string Policy = "Admin";

    public static IServiceCollection AddGameAuthorization(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(Policy, policy => policy
                .RequireAuthenticatedUser()
                .RequireAssertion(context =>
                {
                    var admins = (context.Resource as HttpContext)?.RequestServices.GetRequiredService<IAdminPolicy>();
                    return admins?.IsAdmin(context.User.FindFirst(JwtRegisteredClaimNames.Email)?.Value) == true;
                }));

        return services;
    }
}
