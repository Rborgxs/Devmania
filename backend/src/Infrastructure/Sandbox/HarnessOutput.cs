using System.Text;
using System.Text.Json;
using DevMania.Application.Abstractions;
using DevMania.Domain.Enums;

namespace DevMania.Infrastructure.Sandbox;

/// <summary>
/// Protocolo dos harnesses (seção 10.2), comum aos dois sandboxes (local e Piston): a entrada vai
/// pelo stdin em JSON e a saída é uma linha JSON por teste, ou uma linha "fatal".
/// </summary>
internal static class HarnessOutput
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Linha impressa pelo harness: um teste ou um erro fatal.</summary>
    internal sealed record HarnessLine(string? Fatal, string? Msg, int? Id, bool Pass, long Ms, string? Err, string? Out, List<string>? Logs);

    /// <summary>Entrada do harness: função, limites e testes, com entrada e esperado em JSON.</summary>
    public static string BuildStdin(SandboxRequest request, SandboxOptions settings)
    {
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("fn", request.FunctionName);
            writer.WriteNumber("timeoutMs", settings.PerTestTimeoutMs);
            writer.WriteNumber("maxValue", settings.MaxValueChars);
            writer.WriteNumber("maxLogs", settings.MaxLogChars);
            if (request.Files is { } files)
            {
                // Modo projeto (Fix): os arquivos vão pelo stdin, junto com os testes.
                writer.WriteStartObject("files");
                foreach (var (path, content) in files)
                {
                    writer.WriteString(path, content);
                }

                writer.WriteEndObject();
            }

            writer.WriteStartArray("tests");
            foreach (var test in request.Tests)
            {
                writer.WriteStartObject();
                writer.WriteNumber("id", test.Id);
                writer.WritePropertyName("input");
                writer.WriteRawValue(test.InputJson);
                writer.WritePropertyName("expected");
                writer.WriteRawValue(test.ExpectedJson);
                writer.WriteBoolean("debug", test.Debug);
                if (test.Module is not null)
                {
                    writer.WriteString("module", test.Module);
                }

                if (test.FunctionName is not null)
                {
                    writer.WriteString("fn", test.FunctionName);
                }

                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    /// <summary>
    /// Converte a saída do harness no resultado da seção 10.1.
    /// </summary>
    /// <param name="interrupted">A execução foi morta (tempo total, memória ou saída grande demais).</param>
    public static SandboxResult Parse(SandboxRequest request, string? stdout, string? stderr, bool interrupted)
    {
        var results = new Dictionary<int, SandboxTestResult>();

        foreach (var line in (stdout ?? string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            HarnessLine? parsed;
            try
            {
                parsed = JsonSerializer.Deserialize<HarnessLine>(line, Json);
            }
            catch (JsonException)
            {
                continue; // Linha cortada pelo limite de saída.
            }

            if (parsed is null)
            {
                continue;
            }

            if (parsed.Fatal is not null)
            {
                var message = parsed.Msg ?? "Erro ao carregar o código.";
                if (parsed.Fatal is "syntax" or "missing_function")
                {
                    return new SandboxResult(SandboxStatus.CompileError, [], message);
                }

                // Erro ao carregar o código: todos os testes falham com a mesma exceção.
                return new SandboxResult(SandboxStatus.Completed,
                    request.Tests.Select(t => new SandboxTestResult(t.Id, false, 0, ErrorType.Runtime, message, null, [])).ToList(), null);
            }

            if (parsed.Id is { } id)
            {
                results[id] = new SandboxTestResult(id, parsed.Pass, parsed.Ms, ToErrorType(parsed.Err, parsed.Pass), parsed.Msg,
                    parsed.Out, parsed.Logs ?? []);
            }
        }

        // Testes sem linha: a execução foi interrompida ou a saída foi cortada.
        var missingMessage = interrupted
            ? "A execução foi interrompida (tempo total, memória ou saída grande demais)."
            : FirstLine(stderr) ?? "O teste não terminou.";

        var tests = request.Tests.Select(t => results.TryGetValue(t.Id, out var found)
            ? found
            : new SandboxTestResult(t.Id, false, 0, interrupted ? ErrorType.Timeout : ErrorType.Runtime, missingMessage, null, [])).ToList();

        return new SandboxResult(SandboxStatus.Completed, tests, null);
    }

    public static string? FirstLine(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : Truncate(text.Split('\n', StringSplitOptions.RemoveEmptyEntries)[0].Trim(), 300);

    public static string Truncate(string text, int max) => text.Length > max ? text[..max] + "…" : text;

    private static ErrorType ToErrorType(string? error, bool passed) => error switch
    {
        _ when passed => ErrorType.None,
        "wrong" => ErrorType.WrongAnswer,
        "timeout" => ErrorType.Timeout,
        _ => ErrorType.Runtime
    };
}
