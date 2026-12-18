namespace DevMania.Domain.Rules;

public static class EloCalculator
{
    public const int InitialRating = 500;

    public static double ExpectedScore(int rating, int opponentRating) =>
        1.0 / (1.0 + Math.Pow(10, (opponentRating - rating) / 400.0));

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

    public static int Apply(int rating, int delta) => Math.Max(0, rating + delta);
}
