namespace DevMania.Domain.Entities;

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

    public void RegisterFailedAttempt() => Attempts++;

    public void Consume(DateTime nowUtc) => ConsumedAt = nowUtc;
}
