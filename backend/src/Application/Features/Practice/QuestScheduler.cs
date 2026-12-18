using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;
using Microsoft.Extensions.Logging;

namespace DevMania.Application.Features.Practice;

/// <summary>
/// Garante que as quests do dia existam (Apêndice A.1.9): três diárias (fácil, média, difícil)
/// e o desafio semanal do nível do dia, iguais para todos. São criadas no primeiro acesso do dia.
/// A rotação escolhe, entre os problemas aprovados, o que está há mais tempo sem ser usado.
/// </summary>
public sealed class QuestScheduler(IQuestRepository quests, IUnitOfWork unitOfWork, ILogger<QuestScheduler> logger)
{
    private static readonly Difficulty[] DailySlots = [Difficulty.Easy, Difficulty.Medium, Difficulty.Hard];

    public async Task<IReadOnlyList<Quest>> EnsureQuestsForAsync(DateOnly date, CancellationToken cancellationToken)
    {
        var existing = await quests.GetForDateAsync(date, cancellationToken);
        var created = false;

        foreach (var difficulty in DailySlots)
        {
            if (existing.Any(q => q.Kind == QuestKind.Daily && q.Difficulty == difficulty))
            {
                continue;
            }

            var problem = await PickProblemAsync(QuestKind.Daily, difficulty, null, cancellationToken);
            if (problem is null)
            {
                logger.LogWarning("Nenhum problema diário aprovado de dificuldade {Difficulty} para {Date}", difficulty, date);
                continue;
            }

            quests.Add(Quest.CreateDaily(date, problem));
            created = true;
        }

        if (!existing.Any(q => q.Kind == QuestKind.Weekly))
        {
            var level = PracticeRewards.WeeklyLevel(date.DayOfWeek);
            var problem = await PickProblemAsync(QuestKind.Weekly, null, level, cancellationToken);
            if (problem is null)
            {
                logger.LogWarning("Nenhum problema semanal aprovado de nível {Level} para {Date}", level, date);
            }
            else
            {
                quests.Add(Quest.CreateWeekly(date, problem));
                created = true;
            }
        }

        if (!created)
        {
            return existing;
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            // Outra requisição criou as quests do dia ao mesmo tempo: usa as dela.
            unitOfWork.ClearTracking();
            logger.LogInformation("Quests de {Date} criadas por outra requisição ao mesmo tempo", date);
        }

        return await quests.GetForDateAsync(date, cancellationToken);
    }

    private async Task<QuestProblem?> PickProblemAsync(QuestKind kind, Difficulty? difficulty, int? level, CancellationToken cancellationToken)
    {
        var candidates = await quests.GetApprovedProblemsAsync(kind, difficulty, level, cancellationToken);
        if (candidates.Count == 0)
        {
            return null;
        }

        var lastUse = await quests.GetLastUseByProblemAsync(candidates.Select(p => p.Id), cancellationToken);

        // Nunca usado primeiro; depois o mais antigo; empate pelo menor id.
        return candidates
            .OrderBy(p => lastUse.TryGetValue(p.Id, out var date) ? date : DateOnly.MinValue)
            .ThenBy(p => p.Id)
            .First();
    }
}
