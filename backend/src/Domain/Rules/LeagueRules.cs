using DevMania.Domain.Enums;

namespace DevMania.Domain.Rules;

/// <summary>Regras das ligas (seção 5.1) e do ranking semanal (seção 5.4).</summary>
public static class LeagueRules
{
    public const int GroupSize = 30;
    public const int MinimumMatchesPerWeek = 5;
    public const int CristalCapacity = 100;

    /// <summary>Cristal não tem divisões; o jogador fica registrado na divisão 1.</summary>
    public const int CristalDivision = 1;

    public static LeagueTier Tier(League league) => league switch
    {
        League.Madeira or League.Pedra => LeagueTier.Base,
        League.Safira or League.Rubi => LeagueTier.Middle,
        League.Ametista or League.Diamante or League.Cristal => LeagueTier.Top,
        _ => throw Unknown(league)
    };

    /// <summary>Quantidade de divisões: 4 na base e no meio, 3 em Ametista e Diamante, 1 no Cristal.</summary>
    public static int DivisionCount(League league) => league switch
    {
        League.Madeira or League.Pedra or League.Safira or League.Rubi => 4,
        League.Ametista or League.Diamante => 3,
        League.Cristal => 1,
        _ => throw Unknown(league)
    };

    public static RankingMetric GetRankingMetric(League league) =>
        Tier(league) == LeagueTier.Top ? RankingMetric.OverallRating : RankingMetric.Bits;

    /// <summary>O rating fica oculto nas ligas da base.</summary>
    public static bool IsRatingVisible(League league) => Tier(league) != LeagueTier.Base;

    public static IReadOnlyList<GameMode> UnlockedModes(League league) => league switch
    {
        League.Madeira or League.Pedra => [GameMode.Fit],
        League.Safira => [GameMode.Fit, GameMode.Fix],
        _ when Enum.IsDefined(league) => [GameMode.Fit, GameMode.Fix, GameMode.Style],
        _ => throw Unknown(league)
    };

    /// <summary>Liga em que o modo é liberado (seção 5.1): Fit desde Madeira, Fix em Safira, Style em Rubi.</summary>
    public static League UnlocksAt(GameMode mode) => mode switch
    {
        GameMode.Fit => League.Madeira,
        GameMode.Fix => League.Safira,
        GameMode.Style => League.Rubi,
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Modo desconhecido.")
    };

    /// <summary>Torneios são liberados a partir de Safira (seção 4.4).</summary>
    public static bool CanJoinTournaments(League league) => league >= League.Safira;

    /// <summary>Últimas posições que sobem: Madeira 10, Pedra 8, Safira 6, Rubi 4, Ametista 3, Diamante 2, Cristal 0.</summary>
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

    /// <summary>
    /// Primeira posição da zona de rebaixamento (até a 30ª). Nulo quando não há zona:
    /// Madeira (proteção do iniciante) e Cristal (que usa o corte das 100 vagas).
    /// </summary>
    public static int? RelegationZoneStart(League league) => league switch
    {
        League.Madeira or League.Cristal => null,
        League.Pedra => 28,
        League.Safira or League.Rubi or League.Ametista or League.Diamante => 26,
        _ => throw Unknown(league)
    };

    /// <summary>Tamanho da zona de rebaixamento num grupo cheio: Pedra 3, Safira a Diamante 5, Madeira e Cristal 0.</summary>
    public static int RelegationZoneSize(League league) =>
        RelegationZoneStart(league) is { } start ? GroupSize - start + 1 : 0;

    /// <summary>
    /// Zonas de um grupo com <paramref name="groupSize"/> membros (Apêndice A.8): proporcionais à
    /// tabela da seção 5.4, arredondando 0,5 para cima. Com 30 membros, são as da tabela. Se as
    /// zonas se sobrepõem num grupo pequeno, a promoção vence.
    /// </summary>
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

    /// <summary>
    /// Destino no fim da semana para as ligas organizadas em grupos (todas menos Cristal).
    /// Todo membro de grupo já cumpriu o mínimo de 5 duelos, porque só entra no grupo na 5ª partida;
    /// quem jogou menos fica fora do ranking (<see cref="WeeklyOutcome.NotRanked"/>) e não passa por aqui.
    /// </summary>
    /// <param name="position">Posição final no grupo, de 1 a <paramref name="groupSize"/>.</param>
    /// <param name="groupSize">Quantidade de membros do grupo (até 30).</param>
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

    /// <summary>No Cristal, quem fica fora das 100 vagas do ranking global volta para Diamante 1.</summary>
    public static WeeklyOutcome EvaluateCristal(int globalPosition)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(globalPosition, 1);
        return globalPosition > CristalCapacity ? WeeklyOutcome.Relegated : WeeklyOutcome.Stays;
    }

    /// <summary>
    /// Sobe uma divisão; da divisão 1 vai para a divisão mais baixa da liga seguinte
    /// (Madeira 1 → Pedra 4, Rubi 1 → Ametista 3, Diamante 1 → Cristal).
    /// </summary>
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

    /// <summary>
    /// Desce uma divisão; da divisão mais baixa vai para a divisão 1 da liga anterior
    /// (Pedra 4 → Madeira 1, Cristal → Diamante 1).
    /// </summary>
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

/// <summary>Tamanho das zonas de um grupo: os primeiros <see cref="Promotion"/> sobem, os últimos <see cref="Relegation"/> descem.</summary>
public readonly record struct WeeklyZones(int Promotion, int Relegation);
