using DevMania.Domain.Enums;

namespace DevMania.Application.Abstractions;

/// <summary>Um teste enviado ao sandbox. A entrada e o esperado são JSON.</summary>
/// <param name="Id">Identificador devolvido no resultado.</param>
/// <param name="InputJson">Lista JSON com os argumentos da função.</param>
/// <param name="ExpectedJson">Valor JSON esperado como retorno.</param>
/// <param name="Debug">Se verdadeiro, o resultado traz o valor retornado e os logs (só testes públicos).</param>
/// <param name="Module">Projeto (Fix): caminho do arquivo cuja exportação é testada, como "src/carrinho.js".</param>
/// <param name="FunctionName">Projeto (Fix): função exportada pelo módulo; sem ela, vale a do pedido.</param>
public sealed record SandboxTest(int Id, string InputJson, string ExpectedJson, bool Debug, string? Module = null, string? FunctionName = null);

/// <summary>Pedido ao sandbox (seção 10.1).</summary>
/// <param name="Files">
/// Projeto com vários arquivos (Fix): caminho → conteúdo. Com ele, cada teste chama a função
/// exportada pelo seu <see cref="SandboxTest.Module"/>, e <paramref name="Code"/> não é usado.
/// </param>
public sealed record SandboxRequest(ProgrammingLanguage Language, string Code, string FunctionName, IReadOnlyList<SandboxTest> Tests,
    IReadOnlyDictionary<string, string>? Files = null);

public enum SandboxStatus
{
    /// <summary>O código rodou; cada teste tem seu resultado.</summary>
    Completed,

    /// <summary>O código não compilou ou tem erro de sintaxe; nenhum teste rodou.</summary>
    CompileError,

    /// <summary>O sandbox não respondeu ou recusou o pedido.</summary>
    Unavailable
}

/// <summary>Resultado de um teste.</summary>
/// <param name="ActualJson">Valor retornado, em JSON (só quando o teste pediu Debug).</param>
/// <param name="Logs">Saída de console.log/print durante o teste (só quando o teste pediu Debug).</param>
public sealed record SandboxTestResult(int Id, bool Passed, long TimeMs, ErrorType Error, string? Message, string? ActualJson, IReadOnlyList<string> Logs);

public sealed record SandboxResult(SandboxStatus Status, IReadOnlyList<SandboxTestResult> Tests, string? Message)
{
    public static SandboxResult Unavailable(string message) => new(SandboxStatus.Unavailable, [], message);
}

/// <summary>
/// Cliente do sandbox de execução de código (seção 10). O código do jogador nunca roda na API.
/// Nos testes automatizados, sempre há uma implementação falsa no lugar do Piston.
/// </summary>
public interface ISandboxClient
{
    /// <summary>
    /// Linguagens que este sandbox roda. O sandbox local só roda JavaScript; as outras entram com
    /// o Piston. A Prática só oferece ao jogador as linguagens desta lista.
    /// </summary>
    IReadOnlyCollection<ProgrammingLanguage> SupportedLanguages { get; }

    /// <summary>Roda o código contra os testes. Os testes ocultos vão pelo stdin e nunca chegam ao navegador.</summary>
    Task<SandboxResult> RunAsync(SandboxRequest request, CancellationToken cancellationToken);

    /// <summary>Verdadeiro se o sandbox respondeu; usado pelo /health.</summary>
    Task<bool> IsHealthyAsync(CancellationToken cancellationToken);
}
