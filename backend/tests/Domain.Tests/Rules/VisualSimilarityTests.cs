using DevMania.Domain.Rules;

namespace DevMania.Domain.Tests.Rules;

public class VisualSimilarityTests
{
    private const int W = 40, H = 30;

    /// <summary>Fundo branco com um retângulo da cor pedida.</summary>
    private static byte[] Image(int x0 = -1, int y0 = 0, int w = 0, int h = 0, (byte R, byte G, byte B)? color = null, (byte R, byte G, byte B)? background = null)
    {
        var bg = background ?? ((byte)255, (byte)255, (byte)255);
        var fill = color ?? ((byte)30, (byte)60, (byte)90);
        var rgba = new byte[W * H * 4];
        for (var y = 0; y < H; y++)
        {
            for (var x = 0; x < W; x++)
            {
                var inside = x0 >= 0 && x >= x0 && x < x0 + w && y >= y0 && y < y0 + h;
                var (r, g, b) = inside ? fill : bg;
                var o = (y * W + x) * 4;
                (rgba[o], rgba[o + 1], rgba[o + 2], rgba[o + 3]) = (r, g, b, 255);
            }
        }

        return rgba;
    }

    [Fact]
    public void SameImage_Scores100()
    {
        var reference = Image(5, 5, 20, 10);
        Assert.Equal(100, VisualSimilarity.Score(reference, reference, W, H));
    }

    [Fact]
    public void TwoEmptyPages_Score100()
    {
        Assert.Equal(100, VisualSimilarity.Score(Image(), Image(), W, H));
    }

    [Fact]
    public void EmptyPage_AgainstADrawing_ScoresZero()
    {
        Assert.Equal(0, VisualSimilarity.Score(Image(), Image(5, 5, 20, 10), W, H));
    }

    [Fact]
    public void EmptyPage_AgainstALightScreen_StillScoresLow()
    {
        // Tela clara: fundo quase branco e só um detalhe escuro.
        var light = ((byte)250, (byte)246, (byte)236);
        var reference = Image(10, 10, 6, 3, background: light);
        Assert.True(VisualSimilarity.Score(Image(), reference, W, H) < VisualSimilarity.SoloWinMinimum);
    }

    [Fact]
    public void ShiftOfOnePixel_ScoresHigh()
    {
        var score = VisualSimilarity.Score(Image(6, 5, 20, 10), Image(5, 5, 20, 10), W, H);
        Assert.True(score >= 95, $"nota {score}");
    }

    [Fact]
    public void AlmostTheSameColor_Counts()
    {
        var score = VisualSimilarity.Score(Image(5, 5, 20, 10, color: (40, 70, 100)), Image(5, 5, 20, 10), W, H);
        Assert.Equal(100, score);
    }

    [Fact]
    public void AnotherColor_DoesNotCount()
    {
        Assert.Equal(0, VisualSimilarity.Score(Image(5, 5, 20, 10, color: (220, 40, 40)), Image(5, 5, 20, 10), W, H));
    }

    [Fact]
    public void HalfTheDrawing_ScoresAroundHalf()
    {
        var score = VisualSimilarity.Score(Image(5, 5, 10, 10), Image(5, 5, 20, 10), W, H);
        Assert.InRange(score, 45, 65);
    }

    [Fact]
    public void ExtraDrawing_IsPenalized()
    {
        var score = VisualSimilarity.Score(Image(0, 0, W, H), Image(5, 5, 20, 10), W, H);
        Assert.True(score < 30, $"nota {score}");
    }

    [Fact]
    public void DifferentSizes_AreRefused()
    {
        Assert.Throws<ArgumentException>(() => VisualSimilarity.Score(new byte[10], Image(), W, H));
    }
}
