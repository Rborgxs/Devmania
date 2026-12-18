using DevMania.Domain.Enums;

namespace DevMania.Application.Abstractions;

public sealed record SandboxTest(int Id, string InputJson, string ExpectedJson, bool Debug, string? Module = null, string? FunctionName = null);

public sealed record SandboxRequest(ProgrammingLanguage Language, string Code, string FunctionName, IReadOnlyList<SandboxTest> Tests,
    IReadOnlyDictionary<string, string>? Files = null);

public enum SandboxStatus
{
    Completed,

    CompileError,

    Unavailable
}

public sealed record SandboxTestResult(int Id, bool Passed, long TimeMs, ErrorType Error, string? Message, string? ActualJson, IReadOnlyList<string> Logs);

public sealed record SandboxResult(SandboxStatus Status, IReadOnlyList<SandboxTestResult> Tests, string? Message)
{
    public static SandboxResult Unavailable(string message) => new(SandboxStatus.Unavailable, [], message);
}

public interface ISandboxClient
{
    IReadOnlyCollection<ProgrammingLanguage> SupportedLanguages { get; }

    Task<SandboxResult> RunAsync(SandboxRequest request, CancellationToken cancellationToken);

    Task<bool> IsHealthyAsync(CancellationToken cancellationToken);
}
