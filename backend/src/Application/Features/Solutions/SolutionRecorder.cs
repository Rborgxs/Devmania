using System.Text.Json;
using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Solutions;

namespace DevMania.Application.Features.Solutions;

// Grava a solução pública de quem passou em todos os testes: uma por jogador, problema e linguagem (a mais recente).
public sealed class SolutionRecorder(ISolutionRepository solutions, IUnitOfWork unitOfWork, GameCalendar calendar)
{
    public async Task RecordAsync(Guid userId, int questId, QuestProblem problem, ProgrammingLanguage language, string storedCode,
        long durationMs, CancellationToken cancellationToken)
    {
        var functionName = problem.Starters.FirstOrDefault(s => s.Language == language)?.FunctionName ?? string.Empty;
        var shape = SolutionNormalizer.Analyze(Readable(problem, storedCode), language, functionName);
        var now = calendar.UtcNow;

        var existing = await solutions.GetAsync(userId, problem.Id, language, cancellationToken);
        if (existing is not null)
        {
            existing.Replace(storedCode, shape.Hash, now);
        }
        else
        {
            var attempts = await solutions.CountSubmitsAsync(userId, questId, cancellationToken);
            solutions.Add(new QuestSolution(userId, problem.Id, language, storedCode, shape.Hash, attempts, durationMs, now));
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            // Dois envios ao mesmo tempo: vale o que gravou primeiro.
            unitOfWork.ClearTracking();
        }
    }

    // O código como o jogador vê: no projeto, os arquivos editáveis um depois do outro, com o caminho em cima.
    public static string Readable(QuestProblem problem, string storedCode)
    {
        if (!problem.IsProject)
        {
            return storedCode;
        }

        try
        {
            var files = JsonSerializer.Deserialize<Dictionary<string, string>>(storedCode) ?? [];
            return string.Join("\n\n", files.OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => $"// ── {f.Key} ──\n{f.Value.TrimEnd()}"));
        }
        catch (JsonException)
        {
            return storedCode;
        }
    }
}
