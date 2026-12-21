using DevMania.Application.Abstractions;
using DevMania.Domain.Guilds;

namespace DevMania.Application.Features.Guilds;

// Quest ou treino resolvido por um membro: conta para o desafio do clã e tira vida do chefe da semana.
// Chamado dentro da transação de quem resolveu; grava junto com ela.
public sealed class GuildActivityRecorder(IGuildRepository guilds)
{
    public static string QuestKey(int questId) => $"quest:{questId}";

    public static string TrainingKey(Guid sessionId, int order) => $"treino:{sessionId}:{order}";

    public async Task RecordAsync(Guid userId, string sourceKey, int damage, DateTime nowUtc, CancellationToken cancellationToken)
    {
        if (await guilds.GetMembershipAsync(userId, cancellationToken) is { } membership)
        {
            guilds.Add(new GuildActivity(membership.GuildId, userId, sourceKey, damage, nowUtc));
        }
    }
}
