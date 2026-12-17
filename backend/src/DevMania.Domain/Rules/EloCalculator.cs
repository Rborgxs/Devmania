namespace DevMania.Domain.Rules;

/// <summary>
/// Fórmula de Elo da seção 5.3: Chance (parte A) e Delta (parte C).
/// O K (parte B) vem de <see cref="KFactorPolicy"/>; cada jogador usa o próprio K.
/// </summary>
public static class EloCalculator
{
    public const int InitialRating = 500;

    /// <summary>Chance esperada de vitória: 1 / (1 + 10^((oponente − seu) / 400)).</summary>
    public static double ExpectedScore(int rating, int opponentRating) =>
        1.0 / (1.0 + Math.Pow(10, (opponentRating - rating) / 400.0));

    /// <summary>
    /// Delta = K × (Resultado − Chance), com Resultado 1 na vitória e 0 na derrota
    /// (o placar 2 a 0 ou 2 a 1 não muda o rating). O perdedor recebe Delta negativo.
    /// Arredondado para o inteiro mais próximo, como nos exemplos da seção 5.3.
    /// </summary>
    public static int Delta(int rating, int opponentRating, int k, bool won)
    {
        if (k <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(k), "O K deve ser positivo.");
        }

        var result = won ? 1.0 : 0.0;
        var delta = k * (result - ExpectedScore(rating, opponentRating));
        return (int)Math.Round(delta, MidpointRounding.AwayFromZero);
    }

    /// <summary>Aplica o Delta sem deixar o rating ficar negativo (restrição da seção 11.7).</summary>
    public static int Apply(int rating, int delta) => Math.Max(0, rating + delta);
}
