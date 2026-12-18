using DevMania.Application.Abstractions;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DevMania.Infrastructure.Style;

public sealed class StyleTemplateRepository(DevManiaDbContext db) : IStyleTemplateRepository
{
    public async Task<IReadOnlyList<DuelProblemCandidate>> GetCandidatesAsync(Difficulty difficulty, CancellationToken cancellationToken) =>
        await db.StyleTemplates.AsNoTracking()
            .Where(t => t.Difficulty == difficulty)
            .Select(t => new DuelProblemCandidate(t.Id, t.League))
            .ToListAsync(cancellationToken);

    public Task<StyleTemplate?> GetAsync(int id, CancellationToken cancellationToken) =>
        db.StyleTemplates.SingleOrDefaultAsync(t => t.Id == id, cancellationToken);

    public async Task<IReadOnlyList<int>> GetUnrenderedIdsAsync(CancellationToken cancellationToken) =>
        await db.StyleTemplates.AsNoTracking()
            .Where(t => t.ReferenceImage == null)
            .OrderBy(t => t.Id)
            .Select(t => t.Id)
            .ToListAsync(cancellationToken);

    public Task<byte[]?> GetImageAsync(int id, CancellationToken cancellationToken) =>
        db.StyleTemplates.AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => t.ReferenceImage)
            .SingleOrDefaultAsync(cancellationToken);
}
