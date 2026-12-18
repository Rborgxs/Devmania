namespace DevMania.Domain.Common;

public class DomainException(string message, string code) : Exception(message)
{
    public string Code { get; } = code;
}

public sealed class InsufficientFundsException(string message)
    : DomainException(message, "insufficient_funds");
