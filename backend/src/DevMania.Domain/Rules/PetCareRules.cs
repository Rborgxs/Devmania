namespace DevMania.Domain.Rules;

/// <summary>
/// Cuidado com os pets (seção 13.4 e Apêndice A.9): fome e felicidade de 0 a 100, começam em 100 e
/// caem 2 pontos por hora. Alimentar dá +40 de fome por 5 de ouro; brincar dá +30 de felicidade,
/// grátis, uma vez por hora. O pet nunca morre; abaixo de 30 em qualquer um, fica triste. Não tem
/// efeito no jogo (joias não compram vantagem, seção 6.2).
/// </summary>
public static class PetCareRules
{
    public const int Max = 100;
    public const int DecayPerHour = 2;
    public const int FeedAmount = 40;
    public const int FeedCostGold = 5;
    public const int PlayAmount = 30;
    public const int SadBelow = 30;

    public static readonly TimeSpan PlayCooldown = TimeSpan.FromHours(1);

    /// <summary>Valor atual a partir do valor gravado em <paramref name="since"/>: cai 2 por hora inteira, nunca abaixo de 0.</summary>
    public static int Decayed(int value, DateTime since, DateTime nowUtc)
    {
        var hours = Math.Max(0, (int)Math.Floor((nowUtc - since).TotalHours));
        return Math.Clamp(value - hours * DecayPerHour, 0, Max);
    }

    /// <summary>
    /// Novo marco depois de um cuidado: anda só as horas inteiras já cobradas, para a fração de hora em
    /// andamento continuar contando (cuidar várias vezes não atrasa a queda).
    /// </summary>
    public static DateTime Advance(DateTime since, DateTime nowUtc)
    {
        var hours = Math.Max(0, (int)Math.Floor((nowUtc - since).TotalHours));
        return since.AddHours(hours);
    }

    public static bool IsSad(int hunger, int happiness) => hunger < SadBelow || happiness < SadBelow;
}
