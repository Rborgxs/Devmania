using DevMania.Domain.Rules;
using DevMania.Infrastructure.Data.Seed;
using DevMania.Infrastructure.Style;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Playwright;

namespace DevMania.Api.IntegrationTests.Style;

public static class Chromium
{
    public static readonly Lazy<bool> Available = new(() =>
    {
        try
        {
            using var playwright = Playwright.CreateAsync().GetAwaiter().GetResult();
            var browser = playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true }).GetAwaiter().GetResult();
            browser.CloseAsync().GetAwaiter().GetResult();
            return true;
        }
        catch
        {
            return false;
        }
    });

    public const string Missing = "Chromium do Playwright não instalado (playwright.ps1 install chromium).";
}

public sealed class ChromiumFactAttribute : FactAttribute
{
    public ChromiumFactAttribute()
    {
        if (!Chromium.Available.Value) Skip = Chromium.Missing;
    }
}

public sealed class ChromiumTheoryAttribute : TheoryAttribute
{
    public ChromiumTheoryAttribute()
    {
        if (!Chromium.Available.Value) Skip = Chromium.Missing;
    }
}

// Sozinha, como a do Node: os testes medem tempo e comparam pixels.
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ChromiumCollection : ICollectionFixture<RendererFixture>
{
    public const string Name = "chromium";
}

public sealed class RendererFixture : IAsyncLifetime
{
    public PlaywrightStyleRenderer Renderer { get; } = new(NullLogger<PlaywrightStyleRenderer>.Instance);
    // Abre o Chromium antes dos testes: a primeira tela pagava a subida do navegador e estourava os limites de tempo.
    public async Task InitializeAsync()
    {
        if (Chromium.Available.Value)
        {
            await Renderer.RenderAsync("<!DOCTYPE html><html><body></body></html>", 10, 10, CancellationToken.None);
        }
    }

    public async Task DisposeAsync() => await Renderer.DisposeAsync();
}

[Collection(ChromiumCollection.Name)]
public class PlaywrightStyleRendererTests(RendererFixture fixture)
{
    private const string Blank = "<!DOCTYPE html><html><body style=\"margin:0;background:#fff\"></body></html>";

    public static TheoryData<int> TemplateIds() => new(StyleSeed.Templates.Select(t => t.Id));

    [ChromiumTheory]
    [MemberData(nameof(TemplateIds))]
    public async Task EveryTemplate_RendersAtItsSize_AndMatchesItself(int id)
    {
        var template = StyleSeed.Templates.Single(t => t.Id == id);

        var first = await fixture.Renderer.RenderAsync(template.ReferenceHtml, template.ViewportWidth, template.ViewportHeight, CancellationToken.None);
        var second = await fixture.Renderer.RenderAsync(template.ReferenceHtml, template.ViewportWidth, template.ViewportHeight, CancellationToken.None);

        Assert.Equal(template.ViewportWidth * template.ViewportHeight * 4, first.Rgba.Length);
        Assert.Equal(100, VisualSimilarity.Score(first.Rgba, second.Rgba, template.ViewportWidth, template.ViewportHeight));

        // Entregar uma página vazia nunca vence sozinho (precisa de 50 contra a referência).
        var blank = await fixture.Renderer.RenderAsync(Blank, template.ViewportWidth, template.ViewportHeight, CancellationToken.None);
        var blankScore = VisualSimilarity.Score(blank.Rgba, first.Rgba, template.ViewportWidth, template.ViewportHeight);
        Assert.True(blankScore < VisualSimilarity.SoloWinMinimum, $"{template.Title}: página vazia tirou {blankScore}");

        var folder = Path.Combine(Path.GetTempPath(), "devmania-style");
        Directory.CreateDirectory(folder);
        await File.WriteAllBytesAsync(Path.Combine(folder, $"{id}.png"), first.Png);
    }

    [ChromiumFact]
    public async Task DecodedPng_EqualsTheRenderedPixels()
    {
        var template = StyleSeed.Templates[0];
        var image = await fixture.Renderer.RenderAsync(template.ReferenceHtml, template.ViewportWidth, template.ViewportHeight, CancellationToken.None);

        var decoded = await fixture.Renderer.DecodePngAsync(image.Png, CancellationToken.None);

        Assert.Equal(image.Rgba, decoded);
    }

    [ChromiumFact]
    public async Task ExternalResources_AreNeverLoaded()
    {
        // CSS e imagem de fundo externos: sem rede, a página fica só com o que é local (fundo vermelho).
        const string external = "<!DOCTYPE html><html><head><link rel=\"stylesheet\" href=\"https://example.com/tema.css\"></head>" +
            "<body style=\"margin:0;background:#c00 url(https://example.com/fundo.png)\"></body></html>";
        const string local = "<!DOCTYPE html><html><body style=\"margin:0;background:#c00\"></body></html>";

        var started = DateTime.UtcNow;
        var image = await fixture.Renderer.RenderAsync(external, 300, 200, CancellationToken.None);
        var expected = await fixture.Renderer.RenderAsync(local, 300, 200, CancellationToken.None);

        Assert.True(DateTime.UtcNow - started < TimeSpan.FromSeconds(10));
        Assert.Equal(expected.Rgba, image.Rgba);
    }

    [ChromiumFact]
    public async Task Scripts_DoNotRun()
    {
        const string withScript = "<!DOCTYPE html><html><body style=\"margin:0;background:#fff\">" +
            "<script>document.body.style.background = '#000';</script></body></html>";

        var image = await fixture.Renderer.RenderAsync(withScript, 200, 200, CancellationToken.None);
        var blank = await fixture.Renderer.RenderAsync(Blank, 200, 200, CancellationToken.None);

        Assert.Equal(100, VisualSimilarity.Score(image.Rgba, blank.Rgba, 200, 200));
    }

    [ChromiumFact]
    public async Task SmallChange_ScoresHigh_DifferentLayout_ScoresLow()
    {
        var reference = StyleSeed.Templates.Single(t => t.Id == 402);
        var (w, h) = (reference.ViewportWidth, reference.ViewportHeight);
        var original = await fixture.Renderer.RenderAsync(reference.ReferenceHtml, w, h, CancellationToken.None);

        var nearly = reference.ReferenceHtml.Replace("gap:14px", "gap:16px", StringComparison.Ordinal);
        var close = await fixture.Renderer.RenderAsync(nearly, w, h, CancellationToken.None);
        var other = await fixture.Renderer.RenderAsync(StyleSeed.Templates.Single(t => t.Id == 401).ReferenceHtml, w, h, CancellationToken.None);

        var closeScore = VisualSimilarity.Score(close.Rgba, original.Rgba, w, h);
        var otherScore = VisualSimilarity.Score(other.Rgba, original.Rgba, w, h);
        Assert.True(closeScore >= 80, $"parecida: {closeScore}");
        Assert.True(otherScore < 50, $"diferente: {otherScore}");
    }
}
