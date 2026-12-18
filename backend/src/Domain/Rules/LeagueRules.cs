using DevMania.Domain.Enums;

namespace DevMania.Domain.Rules;

public static class LeagueRules
{
    public const int GroupSize = 30;
    public const int MinimumMatchesPerWeek = 5;
    public const int CristalCapacity = 100;

    public const int CristalDivision = 1;

    public static LeagueTier Tier(League league) => league switch
    {
        League.Madeira or League.Pedra => LeagueTier.Base,
        League.Safira or League.Rubi => LeagueTier.Middle,
        League.Ametista or League.Diamante or League.Cristal => LeagueTier.Top,
        _ => throw Unknown(league)
    };

    public static int DivisionCount(League league) => league switch
    {
        League.Madeira or League.Pedra or League.Safira or League.Rubi => 4,
        League.Ametista or League.Diamante => 3,
        League.Cristal => 1,
        _ => throw Unknown(league)
    };

    public static RankingMetric GetRankingMetric(League league) =>
        Tier(league) == LeagueTier.Top ? RankingMetric.OverallRating : RankingMetric.Bits;

    public static bool IsRatingVisible(League league) => Tier(league) != LeagueTier.Base;

    public static IReadOnlyList<GameMode> UnlockedModes(League league) => league switch
    {
        League.Madeira or League.Pedra => [GameMode.Fit],
        League.Safira => [GameMode.Fit, GameMode.Fix],
        _ when Enum.IsDefined(league) => [GameMode.Fit, GameMode.Fix, GameMode.Style],
        _ => throw Unknown(league)
    };

    public static League UnlocksAt(GameMode mode) => mode switch
    {
        GameMode.Fit => League.Madeira,
        GameMode.Fix => League.Safira,
        GameMode.Style => League.Rubi,
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Modo desconhecido.")
    };

    public static bool CanJoinTournaments(League league) => league >= League.Safira;

    public static int PromotionZoneSize(League league) => league switch
    {
        League.Madeira => 10,
        League.Pedra => 8,
        League.Safira => 6,
        League.Rubi => 4,
        League.Ametista => 3,
        League.Diamante => 2,
        League.Cristal => 0,
        _ => throw Unknown(league)
    };

    public static int? RelegationZoneStart(League league) => league switch
    {
        League.Madeira or League.Cristal => null,
        League.Pedra => 28,
        League.Safira or League.Rubi or League.Ametista or League.Diamante => 26,
        _ => throw Unknown(league)
    };

    public static int RelegationZoneSize(League league) =>
        RelegationZoneStart(league) is { } start ? GroupSize - start + 1 : 0;

    public static WeeklyZones Zones(League league, int groupSize)
    {
        if (league == League.Cristal)
        {
            throw new ArgumentException("O Cristal usa o ranking global; use EvaluateCristal.", nameof(league));
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(groupSize, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(groupSize, GroupSize);

        var promotion = Proportional(PromotionZoneSize(league), groupSize);
        var relegation = Math.Min(Proportional(RelegationZoneSize(league), groupSize), groupSize - promotion);
        return new WeeklyZones(promotion, relegation);
    }

    public static WeeklyOutcome EvaluateWeek(League league, int position, int groupSize)
    {
        var zones = Zones(league, groupSize);
        ArgumentOutOfRangeException.ThrowIfLessThan(position, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(position, groupSize);

        if (position <= zones.Promotion)
        {
            return WeeklyOutcome.Promoted;
        }

        return position > groupSize - zones.Relegation ? WeeklyOutcome.Relegated : WeeklyOutcome.Stays;
    }

    private static int Proportional(int fullGroupZone, int groupSize) =>
        (int)Math.Round(fullGroupZone * groupSize / (double)GroupSize, MidpointRounding.AwayFromZero);

    public static WeeklyOutcome EvaluateCristal(int globalPosition)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(globalPosition, 1);
        return globalPosition > CristalCapacity ? WeeklyOutcome.Relegated : WeeklyOutcome.Stays;
    }

    public static (League League, int Division) Promote(League league, int division)
    {
        EnsureValid(league, division);

        if (league == League.Cristal)
        {
            throw new InvalidOperationException("Cristal é o topo: não há promoção.");
        }

        if (division > 1)
        {
            return (league, division - 1);
        }

        var next = league + 1;
        return (next, DivisionCount(next));
    }

    public static (League League, int Division) Relegate(League league, int division)
    {
        EnsureValid(league, division);

        if (division < DivisionCount(league))
        {
            return (league, division + 1);
        }

        if (league == League.Madeira)
        {
            throw new InvalidOperationException("Madeira 4 é a divisão mais baixa: não há rebaixamento.");
        }

        return (league - 1, 1);
    }

    public static void EnsureValid(League league, int division)
    {
        var count = DivisionCount(league);
        if (division < 1 || division > count)
        {
            throw new ArgumentOutOfRangeException(nameof(division), division, $"{league} tem divisões de 1 a {count}.");
        }
    }

    private static ArgumentOutOfRangeException Unknown(League league) =>
        new(nameof(league), league, "Liga desconhecida.");
}

public readonly record struct WeeklyZones(int Promotion, int Relegation);
