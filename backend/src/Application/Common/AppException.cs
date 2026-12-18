namespace DevMania.Application.Common;

/// <summary>Categoria do erro, que a Api converte em status HTTP.</summary>
public enum AppErrorKind
{
    Validation,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
    TooManyRequests,
    Unavailable
}

/// <summary>
/// Erro de um caso de uso. A mensagem é em português e vai para o jogador;
/// <see cref="Code"/> é estável para o front tratar.
/// </summary>
public class AppException(AppErrorKind kind, string code, string message, IReadOnlyDictionary<string, string[]>? errors = null)
    : Exception(message)
{
    public AppErrorKind Kind { get; } = kind;
    public string Code { get; } = code;

    /// <summary>Erros por campo, quando houver (por exemplo, regras de senha).</summary>
    public IReadOnlyDictionary<string, string[]>? Errors { get; } = errors;

    public static AppException NotFound(string code, string message) => new(AppErrorKind.NotFound, code, message);
    public static AppException Conflict(string code, string message) => new(AppErrorKind.Conflict, code, message);
    public static AppException Validation(string code, string message, IReadOnlyDictionary<string, string[]>? errors = null) =>
        new(AppErrorKind.Validation, code, message, errors);
}

/// <summary>A gravação violou um índice único (por exemplo, duas requisições criando a mesma quest do dia).</summary>
public sealed class UniqueConstraintViolationException(Exception inner)
    : Exception("Registro duplicado.", inner);

/// <summary>Duas requisições alteraram o mesmo registro ao mesmo tempo e as novas tentativas se esgotaram.</summary>
public sealed class ConcurrencyConflictException()
    : AppException(AppErrorKind.Conflict, "concurrency_conflict", "Outra operação alterou seus dados ao mesmo tempo. Tente de novo.");
