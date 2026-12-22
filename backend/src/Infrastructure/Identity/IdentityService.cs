using DevMania.Application.Abstractions;
using Microsoft.AspNetCore.Identity;

namespace DevMania.Infrastructure.Identity;

public sealed class IdentityService(UserManager<ApplicationUser> userManager, TimeProvider timeProvider) : IIdentityService
{
    public async Task<bool> EmailInUseAsync(string email, CancellationToken cancellationToken) =>
        await userManager.FindByEmailAsync(email) is not null;

    public async Task<bool> UserNameInUseAsync(string userName, CancellationToken cancellationToken) =>
        await userManager.FindByNameAsync(userName) is not null;

    public async Task<CreateUserResult> CreateUserAsync(string email, string userName, string password, CancellationToken cancellationToken)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = email,
            UserName = userName,
            EmailConfirmed = true,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };

        var result = await userManager.CreateAsync(user, password);
        if (result.Succeeded)
        {
            return new CreateUserResult(true, user.Id, new Dictionary<string, string[]>());
        }

        var errors = result.Errors
            .GroupBy(e => FieldFor(e.Code))
            .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
        return new CreateUserResult(false, Guid.Empty, errors);
    }

    public async Task<CredentialCheckResult> CheckCredentialsAsync(string login, string password, CancellationToken cancellationToken)
    {
        var user = login.Contains('@')
            ? await userManager.FindByEmailAsync(login)
            : await userManager.FindByNameAsync(login);

        if (user is null)
        {
            return new CredentialCheckResult(CredentialCheckStatus.InvalidCredentials, null);
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            return new CredentialCheckResult(CredentialCheckStatus.LockedOut, null);
        }

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            await userManager.AccessFailedAsync(user);
            var status = await userManager.IsLockedOutAsync(user)
                ? CredentialCheckStatus.LockedOut
                : CredentialCheckStatus.InvalidCredentials;
            return new CredentialCheckResult(status, null);
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return new CredentialCheckResult(CredentialCheckStatus.Success, ToAccount(user));
    }

    public async Task<UserAccount?> FindByIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        return user is null ? null : ToAccount(user);
    }

    public async Task<UserAccount?> FindByUserNameAsync(string userName, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByNameAsync(userName);
        return user is null ? null : ToAccount(user);
    }

    public async Task<string?> GetSecurityStampAsync(Guid userId, CancellationToken cancellationToken) =>
        (await userManager.FindByIdAsync(userId.ToString()))?.SecurityStamp;

    public async Task<PasswordChangeResult> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException("Usuário não encontrado.");
        if (!await userManager.CheckPasswordAsync(user, currentPassword))
        {
            return new PasswordChangeResult(PasswordChangeStatus.WrongPassword, new Dictionary<string, string[]>());
        }

        var result = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (result.Succeeded)
        {
            return new PasswordChangeResult(PasswordChangeStatus.Changed, new Dictionary<string, string[]>());
        }

        var errors = result.Errors.GroupBy(e => "newPassword").ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
        return new PasswordChangeResult(PasswordChangeStatus.Invalid, errors);
    }

    public async Task RevokeSessionsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is not null) await userManager.UpdateSecurityStampAsync(user);
    }

    public async Task AnonymizeAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return;

        var tag = user.Id.ToString("N")[..12];
        user.UserName = $"excluido-{tag}";
        user.Email = $"excluido-{tag}@devmania.invalid";
        user.EmailConfirmed = false;
        user.PasswordHash = null;
        user.LockoutEnabled = true;
        // Data distante, mas dentro da faixa do MySQL (DateTimeOffset.MaxValue estoura a coluna).
        user.LockoutEnd = new DateTimeOffset(9999, 1, 1, 0, 0, 0, TimeSpan.Zero);
        await userManager.UpdateNormalizedUserNameAsync(user);
        await userManager.UpdateNormalizedEmailAsync(user);
        await userManager.UpdateAsync(user);
        await userManager.UpdateSecurityStampAsync(user);
    }

    private static UserAccount ToAccount(ApplicationUser user) => new(user.Id, user.UserName!, user.Email!, user.SecurityStamp);

    private static string FieldFor(string code) => code switch
    {
        _ when code.StartsWith("Password", StringComparison.Ordinal) => "password",
        _ when code.Contains("Email", StringComparison.Ordinal) => "email",
        _ when code.Contains("UserName", StringComparison.Ordinal) => "userName",
        _ => "account"
    };
}
