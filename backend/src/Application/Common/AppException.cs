namespace DevMania.Application.Common;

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

public class AppException(AppErrorKind kind, string code, string message, IReadOnlyDictionary<string, string[]>? errors = null)
    : Exception(message)
{
    public AppErrorKind Kind { get; } = kind;
    public string Code { get; } = code;

    public IReadOnlyDictionary<string, string[]>? Errors { get; } = errors;

    public static AppException NotFound(string code, string message) => new(AppErrorKind.NotFound, code, message);
    public static AppException Conflict(string code, string message) => new(AppErrorKind.Conflict, code, message);
    public static AppException Forbidden(string code, string message) => new(AppErrorKind.Forbidden, code, message);
    public static AppException Validation(string code, string message, IReadOnlyDictionary<string, string[]>? errors = null) =>
        new(AppErrorKind.Validation, code, message, errors);
}

public sealed class UniqueConstraintViolationException(Exception inner)
    : Exception("Registro duplicado.", inner);

public sealed class ConcurrencyConflictException()
    : AppException(AppErrorKind.Conflict, "concurrency_conflict", "Outra operação alterou seus dados ao mesmo tempo. Tente de novo.");
