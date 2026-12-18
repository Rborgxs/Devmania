namespace DevMania.Application.Abstractions;

/// <summary>Tela renderizada: o PNG (para mostrar) e os pixels RGBA (para comparar).</summary>
public sealed record RenderedImage(byte[] Png, byte[] Rgba, int Width, int Height);

/// <summary>
/// Render das telas do Style (seção 10.5), implementado com o Playwright. O HTML roda num navegador
/// isolado: sem JavaScript e sem rede (toda requisição é abortada), na largura e altura da tela.
/// </summary>
public interface IStyleRenderer
{
    /// <summary>Renderiza o HTML (com o CSS dentro) em exatamente <paramref name="width"/>×<paramref name="height"/> pixels.</summary>
    Task<RenderedImage> RenderAsync(string html, int width, int height, CancellationToken cancellationToken);

    /// <summary>Pixels RGBA de um PNG já renderizado (a referência guardada no banco).</summary>
    Task<byte[]> DecodePngAsync(byte[] png, CancellationToken cancellationToken);
}

/// <summary>Telas de referência do Style.</summary>
public interface IStyleTemplateRepository
{
    /// <summary>Telas de uma dificuldade, com a liga, para o sorteio.</summary>
    Task<IReadOnlyList<DuelProblemCandidate>> GetCandidatesAsync(Domain.Enums.Difficulty difficulty, CancellationToken cancellationToken);

    /// <summary>Tela com a imagem, rastreada (para gravar a imagem quando renderizar).</summary>
    Task<Domain.Entities.StyleTemplate?> GetAsync(int id, CancellationToken cancellationToken);

    /// <summary>Ids das telas que ainda não têm imagem de referência.</summary>
    Task<IReadOnlyList<int>> GetUnrenderedIdsAsync(CancellationToken cancellationToken);

    /// <summary>Só o PNG da referência (nulo se a tela não existe ou não foi renderizada).</summary>
    Task<byte[]?> GetImageAsync(int id, CancellationToken cancellationToken);
}
