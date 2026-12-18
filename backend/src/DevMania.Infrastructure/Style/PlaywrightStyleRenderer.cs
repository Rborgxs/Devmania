using DevMania.Application.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;

namespace DevMania.Infrastructure.Style;

/// <summary>
/// Render das telas do Style com o Playwright (seção 10.5). Um Chromium headless por processo,
/// aberto na primeira tela. Cada render usa um contexto novo e descartável:
/// <list type="bullet">
/// <item>sem JavaScript (o HTML do jogador não roda script);</item>
/// <item>offline, e toda requisição abortada, menos <c>data:</c> e <c>about:</c> (nada sai para a internet);</item>
/// <item>na largura e altura da tela, com o screenshot recortado nesse tamanho.</item>
/// </list>
/// Os pixels saem decodificando o PNG num canvas, numa página própria também offline: assim nenhuma
/// biblioteca de imagem entra no C#.
/// </summary>
public sealed class PlaywrightStyleRenderer(ILogger<PlaywrightStyleRenderer> logger) : IStyleRenderer, IAsyncDisposable
{
    /// <summary>Tempo máximo para montar a página do jogador.</summary>
    private const int ContentTimeoutMs = 10_000;

    private readonly SemaphoreSlim startGate = new(1, 1);

    // Dois renders ao mesmo tempo, no máximo: cada um abre um contexto do Chromium.
    private readonly SemaphoreSlim renderSlots = new(2, 2);

    private IPlaywright? playwright;
    private IBrowser? browser;

    public async Task<RenderedImage> RenderAsync(string html, int width, int height, CancellationToken cancellationToken)
    {
        var chromium = await BrowserAsync();
        await renderSlots.WaitAsync(cancellationToken);
        try
        {
            await using var context = await chromium.NewContextAsync(new BrowserNewContextOptions
            {
                ViewportSize = new ViewportSize { Width = width, Height = height },
                DeviceScaleFactor = 1,
                JavaScriptEnabled = false,
                Offline = true,
                ServiceWorkers = ServiceWorkerPolicy.Block
            });
            await context.RouteAsync("**/*", route => IsLocal(route.Request.Url) ? route.ContinueAsync() : route.AbortAsync());

            var page = await context.NewPageAsync();
            await page.SetContentAsync(html, new PageSetContentOptions { WaitUntil = WaitUntilState.Load, Timeout = ContentTimeoutMs });
            var png = await page.ScreenshotAsync(new PageScreenshotOptions
            {
                Type = ScreenshotType.Png,
                Clip = new Clip { X = 0, Y = 0, Width = width, Height = height },
                Animations = ScreenshotAnimations.Disabled
            });

            var rgba = await DecodeAsync(chromium, png, cancellationToken);
            return new RenderedImage(png, rgba, width, height);
        }
        finally
        {
            renderSlots.Release();
        }
    }

    public async Task<byte[]> DecodePngAsync(byte[] png, CancellationToken cancellationToken)
    {
        var chromium = await BrowserAsync();
        await renderSlots.WaitAsync(cancellationToken);
        try
        {
            return await DecodeAsync(chromium, png, cancellationToken);
        }
        finally
        {
            renderSlots.Release();
        }
    }

    /// <summary>PNG → RGBA, desenhando a imagem num canvas de uma página sem rede.</summary>
    private static async Task<byte[]> DecodeAsync(IBrowser chromium, byte[] png, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var context = await chromium.NewContextAsync(new BrowserNewContextOptions { Offline = true, DeviceScaleFactor = 1 });
        await context.RouteAsync("**/*", route => IsLocal(route.Request.Url) ? route.ContinueAsync() : route.AbortAsync());
        var page = await context.NewPageAsync();

        var base64 = await page.EvaluateAsync<string>("""
            async (png) => {
              const image = new Image();
              image.src = 'data:image/png;base64,' + png;
              await image.decode();
              const canvas = document.createElement('canvas');
              canvas.width = image.naturalWidth;
              canvas.height = image.naturalHeight;
              const context = canvas.getContext('2d', { willReadFrequently: true });
              context.drawImage(image, 0, 0);
              const data = context.getImageData(0, 0, canvas.width, canvas.height).data;
              let text = '';
              for (let i = 0; i < data.length; i += 0x8000) {
                text += String.fromCharCode.apply(null, data.subarray(i, i + 0x8000));
              }
              return btoa(text);
            }
            """, Convert.ToBase64String(png));

        return Convert.FromBase64String(base64);
    }

    private static bool IsLocal(string url) =>
        url.StartsWith("data:", StringComparison.OrdinalIgnoreCase) || url.StartsWith("about:", StringComparison.OrdinalIgnoreCase);

    private async Task<IBrowser> BrowserAsync()
    {
        if (browser is { IsConnected: true })
        {
            return browser;
        }

        await startGate.WaitAsync();
        try
        {
            if (browser is { IsConnected: true })
            {
                return browser;
            }

            playwright ??= await Playwright.CreateAsync();
            browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless = true,
                // Render estável entre a referência e os envios: sem GPU e com a mesma suavização de fonte.
                Args = ["--disable-gpu", "--font-render-hinting=none", "--disable-lcd-text"]
            });
            logger.LogInformation("Chromium do avaliador do Style iniciado ({Version})", browser.Version);
            return browser;
        }
        catch (PlaywrightException ex)
        {
            throw new InvalidOperationException(
                "O Chromium do Playwright não está instalado. Rode: powershell bin/Debug/net10.0/playwright.ps1 install chromium", ex);
        }
        finally
        {
            startGate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (browser is not null)
        {
            await browser.DisposeAsync();
        }

        playwright?.Dispose();
    }
}
