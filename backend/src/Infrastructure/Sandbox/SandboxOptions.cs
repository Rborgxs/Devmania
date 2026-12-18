using System.Text;
using DevMania.Domain.Enums;

namespace DevMania.Infrastructure.Sandbox;

/// <summary>Qual implementação de ISandboxClient usar (<c>Sandbox:Provider</c>).</summary>
public enum SandboxProvider
{
    /// <summary>
    /// Processo <c>node</c> na própria máquina, só JavaScript. Sem isolamento: permitido
    /// apenas em Development.
    /// </summary>
    Local,

    /// <summary>Piston auto-hospedado, via HTTP em <c>Sandbox:BaseUrl</c> (deploy).</summary>
    Piston
}

/// <summary>Runtime do Piston para uma linguagem (nome e versão instalados na VPS).</summary>
public sealed class SandboxLanguageOptions
{
    public string Language { get; set; } = string.Empty;

    /// <summary>Versão exata ou "*" para a mais nova instalada.</summary>
    public string Version { get; set; } = "*";
}

/// <summary>Configuração do sandbox (seção "Sandbox").</summary>
public sealed class SandboxOptions
{
    public const string SectionName = "Sandbox";

    public SandboxProvider Provider { get; set; } = SandboxProvider.Piston;

    // ---------- Harness (comum aos dois) ----------

    /// <summary>Tempo máximo de cada teste dentro do harness.</summary>
    public int PerTestTimeoutMs { get; set; } = 1000;

    /// <summary>Tamanho máximo do valor retornado mostrado ao jogador.</summary>
    public int MaxValueChars { get; set; } = 300;

    /// <summary>Tamanho máximo dos logs (console.log/print) por teste.</summary>
    public int MaxLogChars { get; set; } = 400;

    // ---------- Local ----------

    /// <summary>Executável do Node.js (no PATH por padrão).</summary>
    public string NodePath { get; set; } = "node";

    /// <summary>Tempo total de uma execução local; ao estourar, o processo é morto.</summary>
    public int LocalRunTimeoutMs { get; set; } = 10000;

    /// <summary>Limite de memória do V8 no processo local, em MB.</summary>
    public int LocalMaxMemoryMb { get; set; } = 256;

    /// <summary>Tamanho máximo da saída lida do processo local; acima disso ele é morto.</summary>
    public int LocalMaxOutputChars { get; set; } = 65536;

    // ---------- Piston ----------

    /// <summary>No desenvolvimento, o túnel SSH (http://localhost:2000); fora dele, a rede interna da VPS.</summary>
    public string BaseUrl { get; set; } = "http://localhost:2000";

    /// <summary>Tempo máximo de uma chamada HTTP ao Piston, incluindo compilação.</summary>
    public int HttpTimeoutSeconds { get; set; } = 30;

    /// <summary>Tempo total da execução no Piston (o padrão do Piston aceita até 3000).</summary>
    public int RunTimeoutMs { get; set; } = 3000;

    public int CompileTimeoutMs { get; set; } = 10000;

    /// <summary>Limite de memória da execução no Piston em bytes (256 MB).</summary>
    public long RunMemoryLimitBytes { get; set; } = 268_435_456;

    public Dictionary<string, SandboxLanguageOptions> Languages { get; set; } = new()
    {
        [nameof(ProgrammingLanguage.JavaScript)] = new() { Language = "javascript" },
        [nameof(ProgrammingLanguage.Python)] = new() { Language = "python" },
        [nameof(ProgrammingLanguage.CSharp)] = new() { Language = "csharp.net" }
    };
}

/// <summary>Os harnesses de cada linguagem, embutidos na DLL (pasta Sandbox/Harnesses).</summary>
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
