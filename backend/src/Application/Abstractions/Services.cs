namespace DevMania.Application.Abstractions;

// SecurityStamp vai no token: muda ao trocar a senha ou ao sair de todos os dispositivos, e os tokens antigos deixam de valer.
public sealed record UserAccount(Guid Id, string UserName, string Email, string? SecurityStamp = null);

public enum PasswordChangeStatus
{
    Changed = 1,
    WrongPassword = 2,
    Invalid = 3
}

public sealed record PasswordChangeResult(PasswordChangeStatus Status, IReadOnlyDictionary<string, string[]> Errors);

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

    Task<string?> GetSecurityStampAsync(Guid userId, CancellationToken cancellationToken);

    // Mesma política de senha do cadastro; troca o SecurityStamp (os outros tokens caem).
    Task<PasswordChangeResult> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken);

    Task RevokeSessionsAsync(Guid userId, CancellationToken cancellationToken);

    // Exclusão de conta: anonimiza o login (nome, e-mail, senha), trava a entrada e derruba as sessões.
    Task AnonymizeAsync(Guid userId, CancellationToken cancellationToken);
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
