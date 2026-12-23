using DevMania.Application.Abstractions;
using DevMania.Domain.Mentor;

namespace DevMania.Application.Features.Academy;

// Estatísticas por assunto (o desempenho da Academia e os conselhos do mestre) a partir das submissões recentes.
// Usado quando as submissões mudam fora do fluxo normal: treino abandonado e contas de teste com histórico.
public sealed class TopicStatsRecomputer(IMentorRepository mentor)
{
    public async Task RecomputeAsync(Guid userId, DateTime now, CancellationToken cancellationToken)
    {
        var samples = await mentor.GetAttemptsAsync(userId, now.AddDays(-MentorRules.RecentDays * 3), cancellationToken);
        var aggregates = MentorRules.Aggregate(samples, now);
        var stats = (await mentor.GetStatsAsync(userId, cancellationToken)).ToDictionary(s => s.Topic);
        foreach (var aggregate in aggregates)
        {
            if (!stats.TryGetValue(aggregate.Topic, out var stat))
            {
                stat = new PlayerTopicStat(userId, aggregate.Topic);
                mentor.Add(stat);
            }

            stat.Apply(aggregate, now);
        }
    }
}
