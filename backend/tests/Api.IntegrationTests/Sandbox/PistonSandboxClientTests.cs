using System.Net;
using System.Text;
using System.Text.Json;
using DevMania.Application.Abstractions;
using DevMania.Domain.Enums;
using DevMania.Infrastructure.Data.Seed;
using DevMania.Infrastructure.Sandbox;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DevMania.Api.IntegrationTests.Sandbox;

public class PistonSandboxClientTests
{
    private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public string? LastRequestBody { get; private set; }
        public Uri? LastRequestUri { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequestUri = request.RequestUri;
            LastRequestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }

    private sealed class ThrowingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("conexão recusada");
    }

    private static PistonSandboxClient Client(HttpMessageHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("http://piston.test/") },
            Options.Create(new SandboxOptions()), NullLogger<PistonSandboxClient>.Instance);

    private static SandboxRequest Request(ProgrammingLanguage language = ProgrammingLanguage.JavaScript) => new(
        language,
        "function soma(a, b) { return a + b; }",
        "soma",
        [new SandboxTest(1, "[2,3]", "5", Debug: true), new SandboxTest(2, "[-1,1]", "0", Debug: false)]);

    private static string PistonResponse(string stdout, int? code = 0, string? signal = null, string? compile = null) =>
        JsonSerializer.Serialize(new
        {
            language = "javascript",
            version = "20.11.1",
            run = new { stdout, stderr = "", code, signal, output = stdout },
            compile = compile is null ? null : new { stdout = "", stderr = compile, code = 1, signal = (string?)null, output = compile }
        });

    [Fact]
    public async Task Run_SendsHarnessFirst_AndTestsThroughStdin()
    {
        var handler = new StubHandler(HttpStatusCode.OK, PistonResponse(
            "{\"id\":1,\"pass\":true,\"ms\":3,\"err\":null,\"out\":\"5\",\"logs\":[\"oi\"]}\n{\"id\":2,\"pass\":true,\"ms\":1,\"err\":null}\n"));

        var result = await Client(handler).RunAsync(Request(), CancellationToken.None);

        Assert.Equal("http://piston.test/api/v2/execute", handler.LastRequestUri!.ToString());
        using var body = JsonDocument.Parse(handler.LastRequestBody!);
        Assert.Equal("javascript", body.RootElement.GetProperty("language").GetString());
        Assert.Equal("*", body.RootElement.GetProperty("version").GetString());
        var files = body.RootElement.GetProperty("files");
        Assert.Equal("harness.js", files[0].GetProperty("name").GetString());
        Assert.Equal("solucao.js", files[1].GetProperty("name").GetString());
        Assert.Contains("return a + b", files[1].GetProperty("content").GetString());
        Assert.Equal(3000, body.RootElement.GetProperty("run_timeout").GetInt32());

        using var stdin = JsonDocument.Parse(body.RootElement.GetProperty("stdin").GetString()!);
        Assert.Equal("soma", stdin.RootElement.GetProperty("fn").GetString());
        var firstTest = stdin.RootElement.GetProperty("tests")[0];
        Assert.Equal(JsonValueKind.Array, firstTest.GetProperty("input").ValueKind);
        Assert.Equal(5, firstTest.GetProperty("expected").GetInt32());

        Assert.Equal(SandboxStatus.Completed, result.Status);
        Assert.All(result.Tests, t => Assert.True(t.Passed));
        Assert.Equal("5", result.Tests[0].ActualJson);
        Assert.Equal(["oi"], result.Tests[0].Logs);
    }

    [Fact]
    public async Task Run_MapsHarnessErrors()
    {
        var handler = new StubHandler(HttpStatusCode.OK, PistonResponse(
            "{\"id\":1,\"pass\":false,\"ms\":1,\"err\":\"wrong\",\"out\":\"4\"}\n{\"id\":2,\"pass\":false,\"ms\":1000,\"err\":\"timeout\"}\n"));

        var result = await Client(handler).RunAsync(Request(), CancellationToken.None);

        Assert.Equal(ErrorType.WrongAnswer, result.Tests[0].Error);
        Assert.Equal(ErrorType.Timeout, result.Tests[1].Error);
    }

    [Fact]
    public async Task Run_SyntaxErrorFromHarness_IsCompileError()
    {
        var handler = new StubHandler(HttpStatusCode.OK, PistonResponse(
            "{\"fatal\":\"syntax\",\"msg\":\"SyntaxError: Unexpected token ';' (linha 2)\"}\n"));

        var result = await Client(handler).RunAsync(Request(), CancellationToken.None);

        Assert.Equal(SandboxStatus.CompileError, result.Status);
        Assert.Equal("SyntaxError: Unexpected token ';' (linha 2)", result.Message);
    }

    [Fact]
    public async Task Run_RuntimeErrorWhileLoading_FailsEveryTest()
    {
        var handler = new StubHandler(HttpStatusCode.OK, PistonResponse("{\"fatal\":\"runtime\",\"msg\":\"ReferenceError: x is not defined (linha 1)\"}\n"));

        var result = await Client(handler).RunAsync(Request(), CancellationToken.None);

        Assert.Equal(SandboxStatus.Completed, result.Status);
        Assert.All(result.Tests, t => Assert.Equal(ErrorType.Runtime, t.Error));
    }

    [Fact]
    public async Task Run_KilledBeforeEveryTestFinished_MarksMissingAsTimeout()
    {
        var handler = new StubHandler(HttpStatusCode.OK, PistonResponse(
            "{\"id\":1,\"pass\":true,\"ms\":1,\"err\":null}\n{\"id\":2,\"pa", code: null, signal: "SIGKILL"));

        var result = await Client(handler).RunAsync(Request(), CancellationToken.None);

        Assert.True(result.Tests[0].Passed);
        Assert.False(result.Tests[1].Passed);
        Assert.Equal(ErrorType.Timeout, result.Tests[1].Error);
    }

    [Fact]
    public async Task Run_CSharpCompileError_IsSummarizedWithLineNumbers()
    {
        const string output = "/piston/jobs/abc/Solucao.cs(7,20): error CS1002: ; expected [/piston/jobs/abc/app.csproj]\n" +
                              "/piston/jobs/abc/Solucao.cs(7,20): error CS1002: ; expected [/piston/jobs/abc/app.csproj]";
        var handler = new StubHandler(HttpStatusCode.OK, PistonResponse("", compile: output));

        var result = await Client(handler).RunAsync(Request(ProgrammingLanguage.CSharp), CancellationToken.None);

        Assert.Equal(SandboxStatus.CompileError, result.Status);
        Assert.Equal("linha 7: ; expected (CS1002)", result.Message);

        using var body = JsonDocument.Parse(handler.LastRequestBody!);
        Assert.Equal("csharp.net", body.RootElement.GetProperty("language").GetString());
        var files = body.RootElement.GetProperty("files");
        Assert.Equal(1, files.GetArrayLength());
        var content = files[0].GetProperty("content").GetString()!;
        Assert.StartsWith("function soma", content); // código do jogador primeiro
        Assert.Contains("DevManiaHarness", content);
    }

    [Fact]
    public async Task Run_PistonRefuses_IsUnavailable()
    {
        var handler = new StubHandler(HttpStatusCode.BadRequest, "{\"message\":\"javascript-* runtime is unknown\"}");
        var result = await Client(handler).RunAsync(Request(), CancellationToken.None);
        Assert.Equal(SandboxStatus.Unavailable, result.Status);
    }

    [Fact]
    public async Task Run_PistonOffline_IsUnavailable()
    {
        var result = await Client(new ThrowingHandler()).RunAsync(Request(), CancellationToken.None);
        Assert.Equal(SandboxStatus.Unavailable, result.Status);
    }

    [Fact]
    public async Task Health_UsesRuntimesEndpoint()
    {
        var handler = new StubHandler(HttpStatusCode.OK, "[]");
        Assert.True(await Client(handler).IsHealthyAsync(CancellationToken.None));
        Assert.Equal("http://piston.test/api/v2/runtimes", handler.LastRequestUri!.ToString());
        Assert.False(await Client(new ThrowingHandler()).IsHealthyAsync(CancellationToken.None));
    }

    [Theory]
    [InlineData(ProgrammingLanguage.JavaScript, "harness.js", "solucao.js")]
    [InlineData(ProgrammingLanguage.Python, "harness.py", "solucao.py")]
    public void Files_HarnessIsTheEntryPoint(ProgrammingLanguage language, string first, string second)
    {
        var files = PistonSandboxClient.BuildFiles(language, "codigo");
        Assert.Equal([first, second], files.Select(f => f.Name));
        Assert.Contains(second, files[0].Content);
    }
}

public class PracticeSeedTests
{
    [Fact]
    public void LoadsAllProblems()
    {
        Assert.Equal(13, PracticeSeed.Problems.Count);
        Assert.Equal(6, PracticeSeed.Problems.Count(p => p.Kind == QuestKind.Daily));
        Assert.Equal([1, 2, 3, 4, 5, 6, 7], PracticeSeed.Problems.Where(p => p.Kind == QuestKind.Weekly).Select(p => p.WeeklyLevel!.Value).Order());
        Assert.Equal(78, PracticeSeed.Tests.Count);

        // Diárias nas 3 linguagens; semanais são projetos só em JavaScript.
        Assert.Equal(6 * 3 + 7, PracticeSeed.Starters.Count);
        Assert.Equal(39, PracticeSeed.Hints.Count);
    }

    [Fact]
    public void EveryProblemHasPublicAndHiddenTests_AndItsLanguages()
    {
        foreach (var problem in PracticeSeed.Problems)
        {
            var tests = PracticeSeed.Tests.Where(t => t.QuestProblemId == problem.Id).ToList();
            Assert.Contains(tests, t => t.Hidden);
            Assert.Contains(tests, t => !t.Hidden);
            Assert.Equal(tests.Count, tests.Select(t => t.Id).Distinct().Count());

            var languages = PracticeSeed.Starters.Where(s => s.QuestProblemId == problem.Id).Select(s => s.Language).Order();
            Assert.Equal(problem.Kind == QuestKind.Weekly
                ? [ProgrammingLanguage.JavaScript]
                : [ProgrammingLanguage.JavaScript, ProgrammingLanguage.Python, ProgrammingLanguage.CSharp], languages);

            foreach (var test in tests)
            {
                using var input = JsonDocument.Parse(test.InputJson);
                Assert.Equal(JsonValueKind.Array, input.RootElement.ValueKind);
                JsonDocument.Parse(test.ExpectedJson).Dispose();
            }
        }
    }

    [Fact]
    public void WeeklyChallenges_AreProjects_WithOneEditableFileThatTheTestsCall()
    {
        foreach (var problem in PracticeSeed.Problems.Where(p => p.Kind == QuestKind.Weekly))
        {
            var files = PracticeSeed.Files.Where(f => f.QuestProblemId == problem.Id).ToList();
            Assert.True(files.Count >= 2, $"{problem.Title}: o projeto precisa de arquivos de apoio.");
            var editable = Assert.Single(files, f => f.Editable);
            Assert.All(PracticeSeed.Tests.Where(t => t.QuestProblemId == problem.Id), t => Assert.Equal(editable.Path, t.Module));
            Assert.Equal(editable.Content, PracticeSeed.Starters.Single(s => s.QuestProblemId == problem.Id).StarterCode);
        }

        Assert.DoesNotContain(PracticeSeed.Tests.Where(t => PracticeSeed.Problems.Single(p => p.Id == t.QuestProblemId).Kind == QuestKind.Daily),
            t => t.Module is not null);
    }
}
