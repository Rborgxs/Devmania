namespace DevMania.Domain.Entities;

/// <summary>
/// Código de verificação de e-mail do cadastro (tabela EmailVerificationCodes, Apêndice A.2).
/// Só o hash do código é guardado. Vale 15 minutos e aceita até 5 tentativas.
/// </summary>
public class EmailVerificationCode
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);
    public const int MaxAttempts = 5;
    public const int CodeLength = 6;

    private EmailVerificationCode()
    {
    }

    public EmailVerificationCode(Guid id, string normalizedEmail, string codeHash, DateTime nowUtc)
    {
        Id = id;
        Email = normalizedEmail;
        CodeHash = codeHash;
        CreatedAt = nowUtc;
        ExpiresAt = nowUtc + Lifetime;
    }

    public Guid Id { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string CodeHash { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public int Attempts { get; private set; }
    public DateTime? ConsumedAt { get; private set; }

    public bool CanBeTried(DateTime nowUtc) => ConsumedAt is null && nowUtc < ExpiresAt && Attempts < MaxAttempts;

    /// <summary>Conta uma tentativa errada; depois de 5, o código deixa de valer.</summary>
    public void RegisterFailedAttempt() => Attempts++;

    /// <summary>
    /// Marca o código como usado. A etapa de verificação do cadastro só confere o código;
    /// quem consome é o registro, no fim do fluxo.
    /// </summary>
    public void Consume(DateTime nowUtc) => ConsumedAt = nowUtc;
}
