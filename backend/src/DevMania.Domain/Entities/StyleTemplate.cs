using DevMania.Domain.Enums;

namespace DevMania.Domain.Entities;

/// <summary>
/// Tela de referência do Style (tabela StyleTemplates, seções 4.3 e 10.5): HTML e CSS escritos pela
/// equipe, sem prints de sistemas reais. Um job renderiza a tela com o Playwright na largura e altura
/// fixas e guarda o PNG, que é o que os jogadores veem.
/// </summary>
public class StyleTemplate
{
    public const int TitleMaxLength = 120;
    public const int MaxHtmlLength = 50_000;

    private StyleTemplate()
    {
    }

    public StyleTemplate(int id, string title, string description, League league, Difficulty difficulty, string referenceHtml,
        int viewportWidth, int viewportHeight)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"O título deve ter de 1 a {TitleMaxLength} caracteres.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(referenceHtml) || referenceHtml.Length > MaxHtmlLength)
        {
            throw new ArgumentException($"O HTML de referência deve ter de 1 a {MaxHtmlLength} caracteres.", nameof(referenceHtml));
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(viewportWidth, 200);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(viewportWidth, 1280);
        ArgumentOutOfRangeException.ThrowIfLessThan(viewportHeight, 150);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(viewportHeight, 960);

        Id = id;
        Title = title;
        Description = description;
        League = league;
        Difficulty = difficulty;
        ReferenceHtml = referenceHtml;
        ViewportWidth = viewportWidth;
        ViewportHeight = viewportHeight;
    }

    public int Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public League League { get; private set; }
    public Difficulty Difficulty { get; private set; }
    public string ReferenceHtml { get; private set; } = string.Empty;
    public int ViewportWidth { get; private set; }
    public int ViewportHeight { get; private set; }

    /// <summary>PNG da referência; nulo até o job renderizar.</summary>
    public byte[]? ReferenceImage { get; private set; }

    public DateTime? RenderedAt { get; private set; }

    public bool IsRendered => ReferenceImage is { Length: > 0 };

    public void SetReferenceImage(byte[] png, DateTime nowUtc)
    {
        if (png is not { Length: > 0 })
        {
            throw new ArgumentException("A imagem de referência está vazia.", nameof(png));
        }

        ReferenceImage = png;
        RenderedAt = nowUtc;
    }
}
