using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using DevMania.Application.Abstractions;
using DevMania.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DevMania.Infrastructure.Sandbox;

/// <summary>
/// Sandbox do deploy (<c>Sandbox:Provider = Piston</c>): Piston auto-hospedado,
/// <c>POST /api/v2/execute</c> (seção 10.3). Envia o harness da linguagem e o código do jogador;
/// os testes, inclusive os ocultos, vão pelo stdin.
/// </summary>
public sealed partial class PistonSandboxClient(HttpClient http, IOptions<SandboxOptions> options, ILogger<PistonSandboxClient> logger) : ISandboxClient
{
    private static readonly JsonSerializerOptions PistonJson = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public IReadOnlyCollection<ProgrammingLanguage> SupportedLanguages =>
        Enum.GetValues<ProgrammingLanguage>()
            .Where(l => options.Value.Languages.TryGetValue(l.ToString(), out var runtime) && !string.IsNullOrWhiteSpace(runtime.Language))
            .ToList();

    public async Task<SandboxResult> RunAsync(SandboxRequest request, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.Languages.TryGetValue(request.Language.ToString(), out var runtime) || string.IsNullOrWhiteSpace(runtime.Language))
        {
            return SandboxResult.Unavailable($"Linguagem {request.Language} não configurada no Piston.");
        }

        var body = new PistonExecuteRequest(
            runtime.Language,
            runtime.Version,
            BuildFiles(request.Language, request.Code),
            HarnessOutput.BuildStdin(request, settings),
            [],
            settings.CompileTimeoutMs,
            settings.RunTimeoutMs,
            -1,
            settings.RunMemoryLimitBytes);

        PistonExecuteResponse? response;
        try
        {
            using var httpResponse = await http.PostAsJsonAsync("api/v2/execute", body, PistonJson, cancellationToken);
            if (!httpResponse.IsSuccessStatusCode)
            {
                var error = await httpResponse.Content.ReadAsStringAsync(cancellationToken);
                logger.LogWarning("Piston recusou a execução ({Status}): {Error}", (int)httpResponse.StatusCode, error);
                return SandboxResult.Unavailable($"Piston respondeu {(int)httpResponse.StatusCode}.");
            }

            response = await httpResponse.Content.ReadFromJsonAsync<PistonExecuteResponse>(PistonJson, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException
                                   || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogWarning(ex, "Falha ao chamar o Piston em {BaseAddress}", http.BaseAddress);
            return SandboxResult.Unavailable("Piston não respondeu.");
        }

        if (response?.Run is null)
        {
            return SandboxResult.Unavailable("Resposta vazia do Piston.");
        }

        var compile = response.Compile;
        if (compile is not null && (compile.Code is not 0 || compile.Signal is not null))
        {
            var text = string.IsNullOrWhiteSpace(compile.Stderr) ? compile.Stdout : compile.Stderr;
            return new SandboxResult(SandboxStatus.CompileError, [], CleanCompileOutput(request.Language, text, compile.Signal));
        }

        return HarnessOutput.Parse(request, response.Run.Stdout, response.Run.Stderr, interrupted: response.Run.Signal is not null);
    }

    public async Task<bool> IsHealthyAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.GetAsync("api/v2/runtimes", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "Piston indisponível em {BaseAddress}", http.BaseAddress);
            return false;
        }
    }

    /// <summary>Arquivos enviados ao Piston. O primeiro é o executado.</summary>
    internal static List<PistonFile> BuildFiles(ProgrammingLanguage language, string code) => language switch
    {
        ProgrammingLanguage.JavaScript => [new("harness.js", Harnesses.JavaScript), new("solucao.js", code)],
        ProgrammingLanguage.Python => [new("harness.py", Harnesses.Python), new("solucao.py", code)],
        // C#: um arquivo só, com o código do jogador primeiro para as linhas dos erros baterem.
        ProgrammingLanguage.CSharp => [new("Solucao.cs", code + "\n" + Harnesses.CSharp)],
        _ => throw new ArgumentOutOfRangeException(nameof(language), language, "Linguagem não suportada.")
    };

    /// <summary>
    /// Resume a saída do compilador. No C#: "linha 5: ; expected (CS1002)", sem o caminho do
    /// arquivo nem do projeto. Nas outras linguagens: as primeiras linhas.
    /// </summary>
    internal static string CleanCompileOutput(ProgrammingLanguage language, string? text, string? signal)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return signal is null ? "Erro de compilação." : "A compilação foi interrompida (tempo ou memória esgotados).";
        }

        if (language == ProgrammingLanguage.CSharp)
        {
            var errors = CSharpError().Matches(text)
                .Select(m => $"linha {m.Groups["line"].Value}: {m.Groups["message"].Value.Trim()} ({m.Groups["code"].Value})")
                .Distinct()
                .Take(3)
                .ToList();
            if (errors.Count > 0)
            {
                return string.Join(" | ", errors);
            }
        }

        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(3);
        return HarnessOutput.Truncate(string.Join(" | ", lines), 500);
    }

    [GeneratedRegex(@"\((?<line>\d+),\d+\): error (?<code>CS\d+): (?<message>[^\[\r\n]+)")]
    private static partial Regex CSharpError();

    internal sealed record PistonFile(string Name, string Content);

    internal sealed record PistonExecuteRequest(
        string Language,
        string Version,
        List<PistonFile> Files,
        string Stdin,
        string[] Args,
        int CompileTimeout,
        int RunTimeout,
        long CompileMemoryLimit,
        long RunMemoryLimit);

    internal sealed record PistonStage(string? Stdout, string? Stderr, int? Code, string? Signal, string? Output);

    internal sealed record PistonExecuteResponse(string? Language, string? Version, PistonStage? Run, PistonStage? Compile);
}
