namespace DevMania.Domain.Rules;

public static class PetCareRules
{
    public const int Max = 100;
    public const int DecayPerHour = 2;
    public const int FeedAmount = 40;
    public const int FeedCostGold = 5;
    public const int PlayAmount = 30;
    public const int SadBelow = 30;

    public static readonly TimeSpan PlayCooldown = TimeSpan.FromHours(1);

    public static int Decayed(int value, DateTime since, DateTime nowUtc)
    {
        var hours = Math.Max(0, (int)Math.Floor((nowUtc - since).TotalHours));
        return Math.Clamp(value - hours * DecayPerHour, 0, Max);
    }

    public static DateTime Advance(DateTime since, DateTime nowUtc)
    {
        var hours = Math.Max(0, (int)Math.Floor((nowUtc - since).TotalHours));
        return since.AddHours(hours);
    }

    public static bool IsSad(int hunger, int happiness) => hunger < SadBelow || happiness < SadBelow;
}
