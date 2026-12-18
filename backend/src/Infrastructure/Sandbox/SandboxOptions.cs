using System.Text;
using DevMania.Domain.Enums;

namespace DevMania.Infrastructure.Sandbox;

public enum SandboxProvider
{
    Local,

    Piston
}

public sealed class SandboxLanguageOptions
{
    public string Language { get; set; } = string.Empty;

    public string Version { get; set; } = "*";
}

public sealed class SandboxOptions
{
    public const string SectionName = "Sandbox";

    public SandboxProvider Provider { get; set; } = SandboxProvider.Piston;

    // ---------- Harness (comum aos dois) ----------

    public int PerTestTimeoutMs { get; set; } = 1000;

    public int MaxValueChars { get; set; } = 300;

    public int MaxLogChars { get; set; } = 400;

    // ---------- Local ----------

    public string NodePath { get; set; } = "node";

    public int LocalRunTimeoutMs { get; set; } = 10000;

    public int LocalMaxMemoryMb { get; set; } = 256;

    public int LocalMaxOutputChars { get; set; } = 65536;

    // ---------- Piston ----------

    public string BaseUrl { get; set; } = "http://localhost:2000";

    public int HttpTimeoutSeconds { get; set; } = 30;

    public int RunTimeoutMs { get; set; } = 3000;

    public int CompileTimeoutMs { get; set; } = 10000;

    public long RunMemoryLimitBytes { get; set; } = 268_435_456;

    public Dictionary<string, SandboxLanguageOptions> Languages { get; set; } = new()
    {
        [nameof(ProgrammingLanguage.JavaScript)] = new() { Language = "javascript" },
        [nameof(ProgrammingLanguage.Python)] = new() { Language = "python" },
        [nameof(ProgrammingLanguage.CSharp)] = new() { Language = "csharp.net" }
    };
}

internal static class Harnesses
{
    public static readonly string JavaScript = Load("DevMania.Harness.js");
    public static readonly string Python = Load("DevMania.Harness.py");
    public static readonly string CSharp = Load("DevMania.Harness.cs");

    private static string Load(string name)
    {
        using var stream = typeof(Harnesses).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Harness {name} não encontrado nos recursos embutidos.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
