using DevMania.Application.Abstractions;
using Microsoft.Extensions.Configuration;

namespace DevMania.Infrastructure.Identity;

/// <summary>
/// Admins definidos por e-mail na configuração (<c>Admin:Emails</c>, uma lista). No desenvolvimento,
/// pelo user-secrets; fora dele, pela variável <c>Admin__Emails__0</c>. Sem a lista, ninguém é admin.
/// </summary>
public sealed class AdminPolicy : IAdminPolicy
{
    private readonly HashSet<string> emails;

    public AdminPolicy(IConfiguration configuration)
    {
        emails = (configuration.GetSection("Admin:Emails").Get<string[]>() ?? [])
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Select(e => e.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public bool IsAdmin(string? email) => !string.IsNullOrWhiteSpace(email) && emails.Contains(email.Trim());
}
