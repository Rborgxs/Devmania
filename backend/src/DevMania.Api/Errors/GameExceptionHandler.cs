using DevMania.Application.Common;
using DevMania.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Errors;
public sealed class GameExceptionHandler(IProblemDetailsService problemDetails, ILogger<GameExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, code, title, detail, errors) = exception switch
        {
            AppException app => (StatusFor(app.Kind), app.Code, TitleFor(app.Kind), app.Message, app.Errors),
            DomainException domain => (StatusCodes.Status422UnprocessableEntity, domain.Code, "Regra do jogo violada", domain.Message, null),
            BadHttpRequestException bad => (bad.StatusCode, "bad_request", "Requisição inválida", "A requisição não pôde ser lida.", null),
            OperationCanceledException when httpContext.RequestAborted.IsCancellationRequested =>
                (499, "client_closed", "Requisição cancelada", "A requisição foi cancelada.", null),
            _ => (StatusCodes.Status500InternalServerError, "internal_error", "Erro interno",
                "Algo deu errado do nosso lado. Tente de novo em instantes.", (IReadOnlyDictionary<string, string[]>?)null)
        };

        if (status >= 500)
        {
            logger.LogError(exception, "Erro não tratado em {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }

        var problem = errors is { Count: > 0 }
            ? new ValidationProblemDetails(errors.ToDictionary(e => e.Key, e => e.Value))
            : new ProblemDetails();

        problem.Status = status;
        problem.Title = title;
        problem.Detail = detail;
        problem.Extensions["code"] = code;

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }

    private static int StatusFor(AppErrorKind kind) => kind switch
    {
        AppErrorKind.Validation => StatusCodes.Status400BadRequest,
        AppErrorKind.Unauthorized => StatusCodes.Status401Unauthorized,
        AppErrorKind.Forbidden => StatusCodes.Status403Forbidden,
        AppErrorKind.NotFound => StatusCodes.Status404NotFound,
        AppErrorKind.Conflict => StatusCodes.Status409Conflict,
        AppErrorKind.TooManyRequests => StatusCodes.Status429TooManyRequests,
        AppErrorKind.Unavailable => StatusCodes.Status503ServiceUnavailable,
        _ => StatusCodes.Status500InternalServerError
    };

    private static string TitleFor(AppErrorKind kind) => kind switch
    {
        AppErrorKind.Validation => "Dados inválidos",
        AppErrorKind.Unauthorized => "Não autenticado",
        AppErrorKind.Forbidden => "Acesso negado",
        AppErrorKind.NotFound => "Não encontrado",
        AppErrorKind.Conflict => "Conflito",
        AppErrorKind.TooManyRequests => "Muitas requisições",
        AppErrorKind.Unavailable => "Serviço indisponível",
        _ => "Erro"
    };
}
