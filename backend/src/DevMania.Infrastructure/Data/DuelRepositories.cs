using DevMania.Application.Abstractions;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DevMania.Infrastructure.Data;

public sealed class DuelProblemRepository(DevManiaDbContext db) : IDuelProblemRepository
{
    /// <summary>Ids de 1 a 9999 ficam para o seed; os cadastrados pela plataforma começam aqui.</summary>
    public const int FirstUserProblemId = 10000;

    public async Task<IReadOnlyList<DuelProblemCandidate>> GetRankedCandidatesAsync(Difficulty difficulty, CancellationToken cancellationToken) =>
        await db.DuelProblems.AsNoTracking()
            .Where(p => p.ReviewStatus == ReviewStatus.Approved && !p.IsPlacement && p.Difficulty == difficulty)
            .OrderBy(p => p.Id)
            .Select(p => new DuelProblemCandidate(p.Id, p.League))
            .ToListAsync(cancellationToken);

    // Com rastreamento: a aprovação altera o problema carregado aqui.
    public Task<DuelProblem?> GetWithTestsAsync(int id, CancellationToken cancellationToken) =>
        db.DuelProblems.Include(p => p.Tests.OrderBy(t => t.Order)).SingleOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<DuelProblem>> ListAsync(ReviewStatus? status, League? league, Difficulty? difficulty, CancellationToken cancellationToken) =>
        await db.DuelProblems.AsNoTracking()
            .Include(p => p.Tests.OrderBy(t => t.Order))
            .Where(p => status == null || p.ReviewStatus == status)
            .Where(p => league == null || p.League == league)
            .Where(p => difficulty == null || p.Difficulty == difficulty)
            .OrderBy(p => p.Id)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

    public async Task<int> NextIdAsync(CancellationToken cancellationToken)
    {
        var max = await db.DuelProblems.Where(p => p.Id >= FirstUserProblemId).MaxAsync(p => (int?)p.Id, cancellationToken);
        return max is null ? FirstUserProblemId : max.Value + 1;
    }

    public void Add(DuelProblem problem) => db.DuelProblems.Add(problem);

    public async Task<IReadOnlyList<PlacementChallenge>> GetPlacementChallengesAsync(CancellationToken cancellationToken) =>
        await db.PlacementChallenges.AsNoTracking().OrderBy(c => c.Order).ToListAsync(cancellationToken);
}

public sealed class MatchRepository(DevManiaDbContext db) : IMatchRepository
{
    public void Add(Match match) => db.Matches.Add(match);

    public Task<Match?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        db.Matches.Include(m => m.Players).Include(m => m.Rounds).AsSplitQuery().SingleOrDefaultAsync(m => m.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Match>> GetInProgressAsync(CancellationToken cancellationToken) =>
        await db.Matches.AsNoTracking()
            .Include(m => m.Players).Include(m => m.Rounds)
            .Where(m => m.Status == MatchStatus.InProgress)
            .OrderBy(m => m.StartedAt)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Match>> GetHistoryAsync(Guid userId, int take, CancellationToken cancellationToken) =>
        await db.Matches.AsNoTracking()
            .Include(m => m.Players).Include(m => m.Rounds)
            .Where(m => m.Status != MatchStatus.InProgress && m.Players.Any(p => p.UserId == userId))
            .OrderByDescending(m => m.StartedAt)
            .Take(take)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
}

public sealed class RecentChallengeRepository(DevManiaDbContext db) : IRecentChallengeRepository
{
    public async Task<IReadOnlyList<int>> GetRecentProblemIdsAsync(IEnumerable<Guid> userIds, int perUser, CancellationToken cancellationToken)
    {
        var ids = userIds.Distinct().ToList();
        var rows = await db.RecentChallenges.AsNoTracking()
            .Where(r => ids.Contains(r.UserId))
            .Select(r => new { r.UserId, r.DuelProblemId, r.SeenAt, r.Id })
            .ToListAsync(cancellationToken);

        return rows.GroupBy(r => r.UserId)
            .SelectMany(g => g.OrderByDescending(r => r.SeenAt).ThenByDescending(r => r.Id).Take(perUser))
            .Select(r => r.DuelProblemId)
            .Distinct()
            .ToList();
    }

    /// <summary>
    /// Grava os desafios vistos e apaga os mais antigos, tudo no mesmo SaveChanges da transação de
    /// fechamento. Um problema já registrado é renovado (sai a linha antiga, entra a nova).
    /// </summary>
    public async Task RecordAsync(Guid userId, IReadOnlyList<int> problemIds, DateTime seenAt, int keep, CancellationToken cancellationToken)
    {
        var existing = await db.RecentChallenges.Where(r => r.UserId == userId).ToListAsync(cancellationToken);

        // Os vistos por último ficam mais recentes: 1 ms de diferença mantém a ordem da partida.
        var fresh = problemIds.Distinct().Select((id, i) => new RecentChallenge(userId, id, seenAt.AddMilliseconds(i))).ToList();
        var freshIds = fresh.Select(r => r.DuelProblemId).ToHashSet();

        var kept = fresh.Concat(existing.Where(r => !freshIds.Contains(r.DuelProblemId)))
            .OrderByDescending(r => r.SeenAt)
            .Take(keep)
            .ToHashSet();

        db.RecentChallenges.RemoveRange(existing.Where(r => !kept.Contains(r)));
        db.RecentChallenges.AddRange(fresh.Where(kept.Contains));
    }
}

public sealed class PlayerReportRepository(DevManiaDbContext db) : IPlayerReportRepository
{
    public void Add(PlayerReport report) => db.PlayerReports.Add(report);
}
