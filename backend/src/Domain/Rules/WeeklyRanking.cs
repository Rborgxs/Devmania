using DevMania.Domain.Enums;

namespace DevMania.Domain.Rules;

public readonly record struct RankingEntry(Guid UserId, decimal Bits, double OverallRating, DateTime JoinedAt);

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
