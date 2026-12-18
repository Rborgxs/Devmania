namespace DevMania.Domain.Rules;

/// <summary>
/// Nota de 0 a 100 da semelhança entre o envio e a referência do Style (seção 10.5, Apêndice A.9):
/// comparação pixel a pixel com tolerância, a partir dos pixels RGBA dos dois, do mesmo tamanho.
/// <list type="bullet">
/// <item>Só contam os pixels <b>com desenho</b>: os que, no envio ou na referência, fogem da cor de fundo da
/// referência. Assim, áreas que são só fundo nos dois não inflam a nota, e uma página vazia não tira nota
/// alta contra uma tela de fundo claro.</item>
/// <item>Um pixel <b>confere</b> quando, nos dois sentidos, há um pixel de cor parecida (até
/// <see cref="ColorTolerance"/> por canal) a no máximo <see cref="Radius"/> pixels de distância. Um
/// deslocamento de 1 ou 2 pixels ou um tom quase igual não punem; desenho faltando ou sobrando, sim.</item>
/// </list>
/// A nota é a fração dos pixels com desenho que conferem.
/// </summary>
/// <remarks>
/// O SSIM, sugerido na seção 10.5, foi testado e descartado: ele trata dois blocos lisos de cores
/// diferentes como quase iguais, e uma página vazia passava de 50 em telas com blocos grandes de cor.
/// </remarks>
public static class VisualSimilarity
{
    /// <summary>Distância (maior canal, 0 a 255) até a qual duas cores são "a mesma".</summary>
    public const int ColorTolerance = 32;

    /// <summary>Distância (maior canal) a partir da qual um pixel deixa de ser fundo.</summary>
    public const int BackgroundTolerance = 24;

    /// <summary>Folga de posição, em pixels, para procurar o pixel correspondente.</summary>
    public const int Radius = 2;

    /// <summary>Nota mínima para quem enviou sozinho vencer a rodada (Apêndice A.9).</summary>
    public const int SoloWinMinimum = 50;

    /// <param name="candidate">Pixels do envio do jogador.</param>
    /// <param name="reference">Pixels da referência (de onde sai a cor de fundo).</param>
    public static int Score(ReadOnlySpan<byte> candidate, ReadOnlySpan<byte> reference, int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);
        var expected = width * height * 4;
        if (candidate.Length != expected || reference.Length != expected)
        {
            throw new ArgumentException($"As duas imagens precisam ter {width}×{height} pixels RGBA ({expected} bytes).");
        }

        var cand = Composite(candidate, width * height);
        var refe = Composite(reference, width * height);
        var background = BackgroundOf(refe);

        long drawn = 0, matched = 0;
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var p = y * width + x;
                if (!FarFrom(cand, p, background) && !FarFrom(refe, p, background))
                {
                    continue;
                }

                drawn++;
                if (HasNear(cand, p, refe, width, height, x, y) && HasNear(refe, p, cand, width, height, x, y))
                {
                    matched++;
                }
            }
        }

        // Nada desenhado em nenhuma das duas: as duas são o mesmo fundo.
        return drawn == 0 ? 100 : (int)Math.Round(100.0 * matched / drawn, MidpointRounding.AwayFromZero);
    }

    /// <summary>RGB de cada pixel, com a transparência composta sobre fundo branco.</summary>
    private static int[] Composite(ReadOnlySpan<byte> rgba, int pixels)
    {
        var rgb = new int[pixels * 3];
        for (var i = 0; i < pixels; i++)
        {
            var o = i * 4;
            var alpha = rgba[o + 3];
            for (var c = 0; c < 3; c++)
            {
                rgb[i * 3 + c] = (rgba[o + c] * alpha + 255 * (255 - alpha) + 127) / 255;
            }
        }

        return rgb;
    }

    /// <summary>Cor de fundo da referência: a cor mais frequente (agrupada de 16 em 16 por canal), pela média do grupo.</summary>
    private static (int R, int G, int B) BackgroundOf(int[] rgb)
    {
        var counts = new Dictionary<int, (long Count, long R, long G, long B)>();
        for (var i = 0; i < rgb.Length; i += 3)
        {
            var key = (rgb[i] >> 4) << 8 | (rgb[i + 1] >> 4) << 4 | (rgb[i + 2] >> 4);
            counts[key] = counts.TryGetValue(key, out var c)
                ? (c.Count + 1, c.R + rgb[i], c.G + rgb[i + 1], c.B + rgb[i + 2])
                : (1, rgb[i], rgb[i + 1], rgb[i + 2]);
        }

        var top = counts.Values.MaxBy(c => c.Count);
        return ((int)(top.R / top.Count), (int)(top.G / top.Count), (int)(top.B / top.Count));
    }

    private static bool FarFrom(int[] rgb, int pixel, (int R, int G, int B) color) =>
        Math.Max(Math.Abs(rgb[pixel * 3] - color.R), Math.Max(Math.Abs(rgb[pixel * 3 + 1] - color.G), Math.Abs(rgb[pixel * 3 + 2] - color.B)))
            > BackgroundTolerance;

    /// <summary>Há, em <paramref name="other"/>, um pixel da cor de <paramref name="source"/>[p] a até <see cref="Radius"/> pixels?</summary>
    private static bool HasNear(int[] source, int p, int[] other, int width, int height, int x, int y)
    {
        var (r, g, b) = (source[p * 3], source[p * 3 + 1], source[p * 3 + 2]);
        for (var dy = -Radius; dy <= Radius; dy++)
        {
            var yy = y + dy;
            if (yy < 0 || yy >= height) continue;
            for (var dx = -Radius; dx <= Radius; dx++)
            {
                var xx = x + dx;
                if (xx < 0 || xx >= width) continue;
                var q = (yy * width + xx) * 3;
                if (Math.Abs(other[q] - r) <= ColorTolerance && Math.Abs(other[q + 1] - g) <= ColorTolerance
                    && Math.Abs(other[q + 2] - b) <= ColorTolerance)
                {
                    return true;
                }
            }
        }

        return false;
    }
}
