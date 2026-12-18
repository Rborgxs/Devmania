using DevMania.Application.Abstractions;
using DevMania.Application.Dtos;
using DevMania.Domain.Enums;

namespace DevMania.Application.Common;

/// <summary>Teste de um problema (de quest ou de duelo), no formato que o mapeamento precisa.</summary>
public sealed record TestCaseInfo(int Id, int Order, bool Hidden, string InputJson, string ExpectedJson);

/// <summary>
/// Converte o resultado do sandbox para o jogador. Dos testes ocultos só saem a ordem, se passou e
/// o tipo de erro: nunca a entrada nem o esperado (seção 10.1). Usado pela Prática e pelos duelos.
/// </summary>
public static class TestResultMapper
{
    public static List<TestResultDto> Map(IReadOnlyList<TestCaseInfo> tests, SandboxResult result) =>
        tests.Select(test =>
        {
            if (result.Status == SandboxStatus.CompileError)
            {
                return new TestResultDto(test.Order, test.Hidden, false, ErrorType.Syntax, "Não rodou: o código tem erro de sintaxe.",
                    0, test.Hidden ? null : test.InputJson, test.Hidden ? null : test.ExpectedJson, null, []);
            }

            var outcome = result.Tests.FirstOrDefault(t => t.Id == test.Id)
                ?? new SandboxTestResult(test.Id, false, 0, ErrorType.Runtime, "O teste não terminou.", null, []);

            if (test.Hidden)
            {
                var hiddenMessage = outcome.Passed ? null : $"Falhou no teste {test.Order}: {ErrorLabel(outcome.Error)}";
                return new TestResultDto(test.Order, true, outcome.Passed, outcome.Error, hiddenMessage, outcome.TimeMs, null, null, null, []);
            }

            var message = outcome.Passed ? null : $"{ErrorLabel(outcome.Error)}{(outcome.Message is null ? string.Empty : $" {outcome.Message}")}";
            return new TestResultDto(test.Order, false, outcome.Passed, outcome.Error, message, outcome.TimeMs,
                test.InputJson, test.ExpectedJson, outcome.ActualJson, outcome.Logs);
        }).ToList();

    public static ErrorType FirstError(SandboxResult result, IReadOnlyList<TestResultDto> tests) =>
        result.Status == SandboxStatus.CompileError
            ? ErrorType.Syntax
            : tests.FirstOrDefault(t => !t.Passed)?.Error ?? ErrorType.None;

    public static string? CompileMessage(SandboxResult result) =>
        result.Status == SandboxStatus.CompileError ? $"Erro de sintaxe: {result.Message}" : null;

    public static string ErrorLabel(ErrorType error) => error switch
    {
        ErrorType.WrongAnswer => "resposta errada.",
        ErrorType.Runtime => "erro durante a execução.",
        ErrorType.Timeout => "tempo esgotado.",
        ErrorType.Syntax => "erro de sintaxe.",
        _ => "falhou."
    };
}
