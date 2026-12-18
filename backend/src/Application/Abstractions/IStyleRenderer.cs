namespace DevMania.Application.Abstractions;

public sealed record RenderedImage(byte[] Png, byte[] Rgba, int Width, int Height);

public interface IStyleRenderer
{
    Task<RenderedImage> RenderAsync(string html, int width, int height, CancellationToken cancellationToken);

    Task<byte[]> DecodePngAsync(byte[] png, CancellationToken cancellationToken);
}

public interface IStyleTemplateRepository
{
    Task<IReadOnlyList<DuelProblemCandidate>> GetCandidatesAsync(Domain.Enums.Difficulty difficulty, CancellationToken cancellationToken);

    Task<Domain.Entities.StyleTemplate?> GetAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<int>> GetUnrenderedIdsAsync(CancellationToken cancellationToken);

    Task<byte[]?> GetImageAsync(int id, CancellationToken cancellationToken);
}
