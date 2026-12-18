namespace DevMania.Domain.Rules;

public static class VisualSimilarity
{
    public const int ColorTolerance = 32;

    public const int BackgroundTolerance = 24;

    public const int Radius = 2;

    public const int SoloWinMinimum = 50;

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
