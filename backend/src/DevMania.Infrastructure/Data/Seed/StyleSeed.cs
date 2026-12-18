using System.Text.Json;
using System.Text.Json.Serialization;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Infrastructure.Data.Seed;

/// <summary>
/// Telas de referência do Style, lidas do arquivo embutido <c>style-templates.json</c>: HTML e CSS
/// escritos pela equipe (seção 10.5), cobrindo as ligas e dificuldades em que o Style é jogado
/// (A.6.2 a partir de Rubi). Flexbox nas ligas mais baixas, Grid nas mais altas. As imagens não
/// vão no seed: o StyleReferenceJob renderiza cada tela com o Playwright.
/// </summary>
public static class StyleSeed
{
    private static readonly Lazy<IReadOnlyList<StyleTemplate>> Data = new(Load);

    public static IReadOnlyList<StyleTemplate> Templates => Data.Value;

    private sealed record TemplateFile(List<TemplateJson> Templates);

    private sealed record TemplateJson(int Id, string Title, string Description, League League, Difficulty Difficulty, int Width, int Height,
        string Html);

    private static IReadOnlyList<StyleTemplate> Load()
    {
        using var stream = typeof(StyleSeed).Assembly.GetManifestResourceStream("DevMania.Seed.StyleTemplates.json")
            ?? throw new InvalidOperationException("Seed style-templates.json não encontrado nos recursos embutidos.");

        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
        var file = JsonSerializer.Deserialize<TemplateFile>(stream, options)
            ?? throw new InvalidOperationException("Seed style-templates.json vazio.");

        return file.Templates
            .Select(t => new StyleTemplate(t.Id, t.Title, t.Description, t.League, t.Difficulty, t.Html.Replace("\r\n", "\n", StringComparison.Ordinal),
                t.Width, t.Height))
            .ToList();
    }
}
