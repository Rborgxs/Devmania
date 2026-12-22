using System.Diagnostics;
using DevMania.Application.Abstractions;
using DevMania.Domain.Enums;
using DevMania.Infrastructure;
using DevMania.Infrastructure.Sandbox;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DevMania.Api.IntegrationTests.Sandbox;

// Os testes que abrem processos do Node rodam sozinhos, depois dos outros: com a máquina ocupada pela API, pelo
// MySQL e pelo Chromium, a subida do Node passava dos limites de tempo e o teste falhava às vezes.
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class LocalNodeCollection
{
    public const string Name = "local-node";
}

public sealed class NodeTheoryAttribute : TheoryAttribute
{
    public NodeTheoryAttribute()
    {
        if (!NodeFactAttribute.IsNodeAvailable)
        {
            Skip = "Node.js não encontrado no PATH.";
        }
    }
}

public sealed class NodeFactAttribute : FactAttribute
{
    public static bool IsNodeAvailable => NodeAvailable.Value;

    private static readonly Lazy<bool> NodeAvailable = new(() =>
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("node", "--version")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });
            return process is not null && process.WaitForExit(5000) && process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    });

    public NodeFactAttribute()
    {
        if (!NodeAvailable.Value)
        {
            Skip = "Node.js não encontrado no PATH.";
        }
    }
}

[Collection(LocalNodeCollection.Name)]
public class LocalNodeSandboxClientTests
{
    private static LocalNodeSandboxClient Client(Action<SandboxOptions>? configure = null)
    {
        // Limites folgados: só o teste do laço infinito depende do tempo de cada teste, e ele usa o próprio.
        var options = new SandboxOptions { Provider = SandboxProvider.Local, PerTestTimeoutMs = 3000, LocalRunTimeoutMs = 20000 };
        configure?.Invoke(options);
        return new LocalNodeSandboxClient(Options.Create(options), NullLogger<LocalNodeSandboxClient>.Instance);
    }

    private static SandboxRequest Request(string code, params (string Input, string Expected, bool Debug)[] tests) => new(
        ProgrammingLanguage.JavaScript,
        code,
        "formatName",
        tests.Select((t, i) => new SandboxTest(i + 1, t.Input, t.Expected, t.Debug)).ToList());

    private const string Solution = """
        function formatName(first, last) {
          console.log('formatando', first);
          const cap = w => w.split(' ').map(p => p[0].toUpperCase() + p.slice(1).toLowerCase()).join(' ');
          return cap(first) + ' ' + cap(last);
        }
        """;

    [Fact]
    public void OnlyJavaScript()
    {
        Assert.Equal([ProgrammingLanguage.JavaScript], Client().SupportedLanguages);
    }

    [NodeFact]
    public async Task RunsTheHarness_WithResultsAndLogs()
    {
        var result = await Client().RunAsync(Request(Solution,
            ("[\"arthur\",\"pendragon\"]", "\"Arthur Pendragon\"", true),
            ("[\"lancelot\",\"du lac\"]", "\"Lancelot du Lac\"", false)), CancellationToken.None);

        Assert.Equal(SandboxStatus.Completed, result.Status);
        Assert.True(result.Tests[0].Passed);
        Assert.Equal("\"Arthur Pendragon\"", result.Tests[0].ActualJson);
        Assert.Equal(["formatando arthur"], result.Tests[0].Logs);
        Assert.False(result.Tests[1].Passed);
        Assert.Equal(ErrorType.WrongAnswer, result.Tests[1].Error);
        Assert.Null(result.Tests[1].ActualJson); // sem Debug, o valor não volta
    }

    [NodeFact]
    public async Task SyntaxError_IsCompileError()
    {
        var result = await Client().RunAsync(Request("function formatName( {", ("[1]", "1", false)), CancellationToken.None);
        Assert.Equal(SandboxStatus.CompileError, result.Status);
        Assert.Contains("SyntaxError", result.Message);
    }

    [NodeFact]
    public async Task InfiniteLoop_TimesOutPerTest()
    {
        var result = await Client(o => o.PerTestTimeoutMs = 300)
            .RunAsync(Request("function formatName() { while (true) {} }", ("[1]", "1", false)), CancellationToken.None);
        Assert.Equal(ErrorType.Timeout, result.Tests[0].Error);
    }

    [NodeFact]
    public async Task ProcessIsKilledWhenTheTotalTimeRunsOut()
    {
        // Uma cadeia infinita de microtarefas escapa do limite de tempo do vm e mantém o processo
        // vivo depois dos testes: quem encerra é o tempo total do executor local.
        // O tempo total cobre a subida do Node com folga: o resultado sai antes, e o processo é morto depois.
        var client = Client(o => o.LocalRunTimeoutMs = 5000);
        var watch = Stopwatch.StartNew();
        var result = await client.RunAsync(
            Request("function formatName() { return 1; } (function spin() { Promise.resolve().then(spin); })();", ("[1]", "1", false)),
            CancellationToken.None);

        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(20), $"Levou {watch.Elapsed}.");
        Assert.True(result.Tests[0].Passed); // o resultado já tinha saído antes de o processo ser morto
    }

    [NodeFact]
    public async Task OutputOverTheLimit_KillsTheProcess()
    {
        var client = Client(o => o.LocalMaxOutputChars = 20);
        var result = await client.RunAsync(Request(Solution, ("[\"arthur\",\"pendragon\"]", "\"Arthur Pendragon\"", true)), CancellationToken.None);

        Assert.False(result.Tests[0].Passed);
        Assert.Equal(ErrorType.Timeout, result.Tests[0].Error);
        Assert.Contains("interrompida", result.Tests[0].Message);
    }

    [Fact]
    public async Task MissingNode_IsUnavailable()
    {
        var client = Client(o => o.NodePath = "node-que-nao-existe-devmania");
        var result = await client.RunAsync(Request(Solution, ("[\"a\",\"b\"]", "\"A B\"", false)), CancellationToken.None);
        Assert.Equal(SandboxStatus.Unavailable, result.Status);
        Assert.False(await client.IsHealthyAsync(CancellationToken.None));
    }

    [Fact]
    public async Task OtherLanguages_AreRefused()
    {
        var request = new SandboxRequest(ProgrammingLanguage.Python, "def f(): pass", "f", []);
        var result = await Client().RunAsync(request, CancellationToken.None);
        Assert.Equal(SandboxStatus.Unavailable, result.Status);
    }
}

public class SandboxProviderTests
{
    private static IConfiguration Config(string provider) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "server=localhost;database=nada",
            ["Sandbox:Provider"] = provider
        })
        .Build();

    [Fact]
    public void Local_OnlyInDevelopment()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddInfrastructure(Config("Local"), isDevelopment: false));
        Assert.Contains("Development", error.Message);
    }

    [Fact]
    public void Local_InDevelopment_UsesTheNodeExecutor()
    {
        var services = new ServiceCollection().AddLogging().AddInfrastructure(Config("Local"), isDevelopment: true);
        using var provider = services.BuildServiceProvider();
        Assert.IsType<LocalNodeSandboxClient>(provider.GetRequiredService<ISandboxClient>());
    }

    [Fact]
    public void Piston_UsesTheHttpClient()
    {
        var services = new ServiceCollection().AddLogging().AddInfrastructure(Config("Piston"), isDevelopment: false);
        using var provider = services.BuildServiceProvider();
        Assert.IsType<PistonSandboxClient>(provider.GetRequiredService<ISandboxClient>());
    }
}
