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

/// <summary>
/// Testes que sobem processos node ficam numa coleção só, sem rodar em paralelo entre si: os limites
/// de tempo do executor local ficariam instáveis com a máquina carregada.
/// </summary>
[CollectionDefinition(Name)]
public sealed class LocalNodeCollection
{
    public const string Name = "local-node";
}

/// <summary>[Theory] que é pulado quando a máquina não tem Node.js no PATH.</summary>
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

/// <summary>[Fact] que é pulado quando a máquina não tem Node.js no PATH.</summary>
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

/// <summary>
/// Testes do próprio executor local: rodam o harness de verdade num processo node. Os testes da
/// Prática e da API continuam usando um ISandboxClient falso.
/// </summary>
[Collection(LocalNodeCollection.Name)]
public class LocalNodeSandboxClientTests
{
    private static LocalNodeSandboxClient Client(Action<SandboxOptions>? configure = null)
    {
        var options = new SandboxOptions { Provider = SandboxProvider.Local, PerTestTimeoutMs = 500, LocalRunTimeoutMs = 8000 };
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
        var result = await Client().RunAsync(Request("function formatName() { while (true) {} }", ("[1]", "1", false)), CancellationToken.None);
        Assert.Equal(ErrorType.Timeout, result.Tests[0].Error);
    }

    [NodeFact]
    public async Task ProcessIsKilledWhenTheTotalTimeRunsOut()
    {
        // Uma cadeia infinita de microtarefas escapa do limite de tempo do vm e mantém o processo
        // vivo depois dos testes: quem encerra é o tempo total do executor local.
        var client = Client(o => o.LocalRunTimeoutMs = 1500);
        var watch = Stopwatch.StartNew();
        var result = await client.RunAsync(
            Request("function formatName() { return 1; } (function spin() { Promise.resolve().then(spin); })();", ("[1]", "1", false)),
            CancellationToken.None);

        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), $"Levou {watch.Elapsed}.");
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

/// <summary>A escolha do sandbox pela configuração (Sandbox:Provider).</summary>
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
