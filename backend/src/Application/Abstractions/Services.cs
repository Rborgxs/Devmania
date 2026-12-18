namespace DevMania.Application.Abstractions;

/// <summary>Conta de usuário do ASP.NET Identity, sem expor o Identity à Application.</summary>
public sealed record UserAccount(Guid Id, string UserName, string Email);

public sealed record CreateUserResult(bool Succeeded, Guid UserId, IReadOnlyDictionary<string, string[]> Errors);

public enum CredentialCheckStatus
{
    Success,
    InvalidCredentials,
    LockedOut
}

public sealed record CredentialCheckResult(CredentialCheckStatus Status, UserAccount? User);

/// <summary>Operações de conta implementadas com o ASP.NET Identity na Infrastructure.</summary>
public interface IIdentityService
{
    Task<bool> EmailInUseAsync(string email, CancellationToken cancellationToken);
    Task<bool> UserNameInUseAsync(string userName, CancellationToken cancellationToken);

    /// <summary>Cria o usuário com o e-mail já confirmado (o código foi verificado antes).</summary>
    Task<CreateUserResult> CreateUserAsync(string email, string userName, string password, CancellationToken cancellationToken);

    /// <summary>Confere a senha pelo e-mail ou pelo nome de usuário, aplicando o bloqueio por tentativas.</summary>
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

/// <summary>Fonte de aleatoriedade substituível nos testes (sorteio do treino grátis, códigos).</summary>
public interface IRandomSource
{
    /// <summary>Número em [0, 1).</summary>
    double NextDouble();

    /// <summary>Código numérico com a quantidade de dígitos pedida, gerado de forma criptograficamente segura.</summary>
    string NumericCode(int digits);
}
