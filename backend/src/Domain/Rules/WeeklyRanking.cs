using DevMania.Domain.Enums;

namespace DevMania.Domain.Rules;

/// <summary>Um jogador no ranking semanal: o que ordena e o que desempata.</summary>
/// <param name="Bits">Bits da semana (ligas da base e do meio).</param>
/// <param name="OverallRating">Rating geral (seção 5.3): ordena o topo e desempata os bits.</param>
/// <param name="JoinedAt">Quando entrou no grupo: último desempate.</param>
public readonly record struct RankingEntry(Guid UserId, decimal Bits, double OverallRating, DateTime JoinedAt);

/// <summary>
/// Ordem do ranking semanal (seção 5.4 e Apêndice A.8). Base e meio: mais bits primeiro; empate
/// vai para o maior rating geral e, depois, para quem entrou primeiro no grupo. Topo e Cristal:
/// maior rating geral primeiro; empate vai para quem entrou primeiro.
/// </summary>
public static class WeeklyRanking
{
    public static IReadOnlyList<RankingEntry> Order(IEnumerable<RankingEntry> entries, RankingMetric metric)
    {
        var ordered = metric == RankingMetric.Bits
            ? entries.OrderByDescending(e => e.Bits).ThenByDescending(e => e.OverallRating)
            : entries.OrderByDescending(e => e.OverallRating);

        // O id só garante uma ordem estável quando tudo empata (mesmo instante de entrada).
        return ordered.ThenBy(e => e.JoinedAt).ThenBy(e => e.UserId).ToList();
    }
}
