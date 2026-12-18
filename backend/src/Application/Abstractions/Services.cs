namespace DevMania.Application.Abstractions;

public sealed record UserAccount(Guid Id, string UserName, string Email);

public sealed record CreateUserResult(bool Succeeded, Guid UserId, IReadOnlyDictionary<string, string[]> Errors);

public enum CredentialCheckStatus
{
    Success,
    InvalidCredentials,
    LockedOut
}

public sealed record CredentialCheckResult(CredentialCheckStatus Status, UserAccount? User);

public interface IIdentityService
{
    Task<bool> EmailInUseAsync(string email, CancellationToken cancellationToken);
    Task<bool> UserNameInUseAsync(string userName, CancellationToken cancellationToken);

    Task<CreateUserResult> CreateUserAsync(string email, string userName, string password, CancellationToken cancellationToken);

    Task<CredentialCheckResult> CheckCredentialsAsync(string login, string password, CancellationToken cancellationToken);

    Task<UserAccount?> FindByIdAsync(Guid userId, CancellationToken cancellationToken);

    Task<UserAccount?> FindByUserNameAsync(string userName, CancellationToken cancellationToken);
}

public sealed record AccessToken(string Token, DateTime ExpiresAt);

public interface IJwtTokenService
{
    AccessToken Create(UserAccount user);
}

public sealed record EmailMessage(string To, string Subject, string TextBody, string? HtmlBody = null);

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}

public interface IRandomSource
{
    double NextDouble();

    string NumericCode(int digits);
}
