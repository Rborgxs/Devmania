using DevMania.Application.Abstractions;
using Microsoft.Extensions.Configuration;

namespace DevMania.Infrastructure.Identity;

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
