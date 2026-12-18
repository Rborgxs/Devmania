using System.Collections.Concurrent;
using DevMania.Application.Abstractions;

namespace DevMania.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Sandbox falso: nunca chama o Piston. O resultado depende de uma marca no código enviado:
/// "// sintaxe" gera erro de compilação, "// falhar" reprova todos os testes; sem marca, todos passam.
/// </summary>
public sealed class FakeSandboxClient : ISandboxClient
{
    public const string SyntaxMarker = "// sintaxe";
    public const string FailMarker = "// falhar";

    public bool Healthy { get; set; } = true;

    public IReadOnlyCollection<Domain.Enums.ProgrammingLanguage> SupportedLanguages { get; } =
        [Domain.Enums.ProgrammingLanguage.JavaScript, Domain.Enums.ProgrammingLanguage.Python, Domain.Enums.ProgrammingLanguage.CSharp];

    public Task<bool> IsHealthyAsync(CancellationToken cancellationToken) => Task.FromResult(Healthy);

    public Task<SandboxResult> RunAsync(SandboxRequest request, CancellationToken cancellationToken)
    {
        if (request.Code.Contains(SyntaxMarker))
        {
            return Task.FromResult(new SandboxResult(SandboxStatus.CompileError, [], "SyntaxError: Unexpected token (linha 1)"));
        }

        var pass = !request.Code.Contains(FailMarker);
        var tests = request.Tests.Select(t => new SandboxTestResult(
            t.Id, pass, 2, pass ? Domain.Enums.ErrorType.None : Domain.Enums.ErrorType.WrongAnswer, null,
            t.Debug ? (pass ? t.ExpectedJson : "null") : null,
            t.Debug ? ["log de teste"] : [])).ToList();

        return Task.FromResult(new SandboxResult(SandboxStatus.Completed, tests, null));
    }
}

/// <summary>Guarda os e-mails enviados para o teste ler o código de verificação.</summary>
public sealed class CapturingEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> sent = new();

    public IReadOnlyCollection<EmailMessage> Sent => sent;

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        sent.Enqueue(message);
        return Task.CompletedTask;
    }

    public EmailMessage? LastTo(string email) => sent.LastOrDefault(m => m.To == email);
}

public sealed class FixedRandomSource(string code) : IRandomSource
{
    public double NextDouble() => 0.0;
    public string NumericCode(int digits) => code;
}
