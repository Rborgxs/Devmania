namespace DevMania.Domain.Common;

/// <summary>
/// Violação de uma regra do jogo. A mensagem é em português e pode ser mostrada ao jogador.
/// </summary>
public class DomainException(string message, string code) : Exception(message)
{
    /// <summary>Identificador estável do erro, para o front tratar sem depender do texto.</summary>
    public string Code { get; } = code;
}

public sealed class InsufficientFundsException(string message)
    : DomainException(message, "insufficient_funds");
