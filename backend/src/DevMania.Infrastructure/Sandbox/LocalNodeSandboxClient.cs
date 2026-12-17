using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using DevMania.Application.Abstractions;
using DevMania.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DevMania.Infrastructure.Sandbox;

/// <summary>
/// Sandbox de desenvolvimento (<c>Sandbox:Provider = Local</c>): abre um processo <c>node</c> com o
/// harness de JavaScript numa pasta temporária, manda os testes pelo stdin, mata o processo ao
/// estourar o tempo e limita o tamanho da saída. Só JavaScript.
/// </summary>
/// <remarks>
/// <b>Não é seguro para código de terceiros</b>: o código roda com as permissões do usuário da
/// máquina. Por isso a Infrastructure recusa este provedor fora do ambiente Development.
/// </remarks>
public sealed class LocalNodeSandboxClient(IOptions<SandboxOptions> options, ILogger<LocalNodeSandboxClient> logger) : ISandboxClient
{
    private static readonly ProgrammingLanguage[] Languages = [ProgrammingLanguage.JavaScript];

    public IReadOnlyCollection<ProgrammingLanguage> SupportedLanguages => Languages;

    public async Task<SandboxResult> RunAsync(SandboxRequest request, CancellationToken cancellationToken)
    {
        if (request.Language != ProgrammingLanguage.JavaScript)
        {
            return SandboxResult.Unavailable($"O sandbox local só roda JavaScript (pedido: {request.Language}).");
        }

        var settings = options.Value;
        var workDir = Path.Combine(Path.GetTempPath(), "devmania-sandbox", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workDir);

        try
        {
            await File.WriteAllTextAsync(Path.Combine(workDir, "harness.js"), Harnesses.JavaScript, Encoding.UTF8, cancellationToken);
            await File.WriteAllTextAsync(Path.Combine(workDir, "solucao.js"), request.Code, Encoding.UTF8, cancellationToken);

            var run = await RunNodeAsync(settings, workDir, ["--max-old-space-size=" + settings.LocalMaxMemoryMb, "harness.js"],
                HarnessOutput.BuildStdin(request, settings), TimeSpan.FromMilliseconds(settings.LocalRunTimeoutMs), cancellationToken);

            if (run is null)
            {
                return SandboxResult.Unavailable("Node.js não encontrado. Instale o Node ou ajuste Sandbox:NodePath.");
            }

            if (run.Interrupted)
            {
                logger.LogInformation("Execução local interrompida ({Reason})", run.InterruptReason);
            }

            return HarnessOutput.Parse(request, run.Stdout, run.Stderr, run.Interrupted);
        }
        finally
        {
            TryDelete(workDir);
        }
    }

    public async Task<bool> IsHealthyAsync(CancellationToken cancellationToken)
    {
        var result = await RunNodeAsync(options.Value, Path.GetTempPath(), ["--version"], null, TimeSpan.FromSeconds(5), cancellationToken);
        return result is { Interrupted: false, ExitCode: 0 };
    }

    private sealed record ProcessResult(string Stdout, string Stderr, int? ExitCode, bool Interrupted, string? InterruptReason);

    /// <summary>Roda o node e devolve a saída; nulo se o executável não foi encontrado.</summary>
    private async Task<ProcessResult?> RunNodeAsync(SandboxOptions settings, string workDir, string[] arguments, string? stdin,
        TimeSpan timeout, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo(settings.NodePath)
        {
            WorkingDirectory = workDir,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = new Process { StartInfo = startInfo };
        try
        {
            process.Start();
        }
        catch (Win32Exception ex)
        {
            logger.LogWarning(ex, "Não foi possível iniciar o Node.js em {NodePath}", settings.NodePath);
            return null;
        }

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var overflow = false;
        var stdoutTask = ReadLimitedAsync(process.StandardOutput, settings.LocalMaxOutputChars, () => { overflow = true; limit.Cancel(); });
        var stderrTask = ReadLimitedAsync(process.StandardError, 4000, () => { });

        if (stdin is not null)
        {
            await process.StandardInput.WriteAsync(stdin);
        }
        process.StandardInput.Close();

        string? reason = null;
        limit.CancelAfter(timeout);
        try
        {
            await process.WaitForExitAsync(limit.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            reason = overflow ? "saída grande demais" : "tempo esgotado";
            Kill(process);
        }
        catch (OperationCanceledException)
        {
            Kill(process);
            throw;
        }

        var stdout = await stdoutTask;
        var stderr = await stderrTask;
        return new ProcessResult(stdout, stderr, reason is null ? process.ExitCode : null, reason is not null, reason);
    }

    /// <summary>Lê o fluxo até o fim ou até o limite; ao passar do limite, avisa para matar o processo.</summary>
    private static async Task<string> ReadLimitedAsync(StreamReader reader, int maxChars, Action onOverflow)
    {
        var builder = new StringBuilder();
        var buffer = new char[4096];
        int read;
        while ((read = await reader.ReadAsync(buffer, 0, buffer.Length)) > 0)
        {
            if (builder.Length + read > maxChars)
            {
                builder.Append(buffer, 0, Math.Max(0, maxChars - builder.Length));
                onOverflow();
                break;
            }

            builder.Append(buffer, 0, read);
        }

        return builder.ToString();
    }

    private void Kill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit(2000);
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
        {
            logger.LogDebug(ex, "Processo do sandbox já tinha terminado");
        }
    }

    private void TryDelete(string directory)
    {
        try
        {
            Directory.Delete(directory, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogDebug(ex, "Não foi possível apagar a pasta temporária {Directory}", directory);
        }
    }
}
