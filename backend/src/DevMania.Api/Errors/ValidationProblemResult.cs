using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Errors;

/// <summary>
/// Resposta 400 de validação sempre como <c>application/problem+json</c>, como os outros erros
/// (o <see cref="GameExceptionHandler"/>). Escreve direto na resposta, sem passar pelos formatadores
/// do MVC.
/// </summary>
public sealed class ValidationProblemResult(ValidationProblemDetails problem) : IActionResult
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        // Acentos legíveis nas mensagens (a resposta é JSON, nunca HTML).
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public Task ExecuteResultAsync(ActionContext context)
    {
        var response = context.HttpContext.Response;
        response.StatusCode = problem.Status ?? StatusCodes.Status400BadRequest;
        return response.WriteAsJsonAsync(problem, Json, "application/problem+json", context.HttpContext.RequestAborted);
    }
}
