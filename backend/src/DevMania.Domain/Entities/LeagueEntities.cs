using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Entities;

/// <summary>
/// Semana da liga (tabela Weeks, seção 11.2): de domingo 0h a domingo 0h no fuso de São Paulo,
/// em UTC. Os bits de cada semana ficam nas linhas dela; a semana seguinte começa do zero.
/// </summary>
public class LeagueWeek
{
    private LeagueWeek()
    {
    }

    public int Id { get; private set; }
    public DateTime StartsAt { get; private set; }
    public DateTime EndsAt { get; private set; }
    public LeagueWeekStatus Status { get; private set; }
    public DateTime? ClosedAt { get; private set; }

    public static LeagueWeek Create(DateTime startsAtUtc, DateTime endsAtUtc)
    {
        if (endsAtUtc <= startsAtUtc)
        {
            throw new ArgumentException("A semana precisa terminar depois de começar.", nameof(endsAtUtc));
        }

        return new LeagueWeek { StartsAt = startsAtUtc, EndsAt = endsAtUtc, Status = LeagueWeekStatus.Open };
    }

    public bool Contains(DateTime utc) => utc >= StartsAt && utc < EndsAt;

    /// <summary>Virada manual (só no Development): a semana termina agora.</summary>
    public void EndNow(DateTime nowUtc)
    {
        if (Status == LeagueWeekStatus.Closed)
        {
            throw new InvalidOperationException("A semana já foi fechada.");
        }

        if (nowUtc < EndsAt)
        {
            EndsAt = nowUtc > StartsAt ? nowUtc : StartsAt.AddTicks(1);
        }
    }

    public void Close(DateTime nowUtc)
    {
        if (Status == LeagueWeekStatus.Closed)
        {
            throw new InvalidOperationException("A semana já foi fechada.");
        }

        Status = LeagueWeekStatus.Closed;
        ClosedAt = nowUtc;
    }
}

/// <summary>
/// Grupo semanal de uma divisão (tabela LeagueGroups): até 30 jogadores. No Cristal há um grupo
/// só por semana, sem limite: é o ranking global (seção 5.4). <see cref="Version"/> é o token de
/// concorrência que impede dois jogadores de ocuparem a última vaga ao mesmo tempo.
/// </summary>
public class LeagueGroup
{
    private LeagueGroup()
    {
    }

    public long Id { get; private set; }
    public int WeekId { get; private set; }
    public League League { get; private set; }
    public int Division { get; private set; }
    public int MemberCount { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ClosedAt { get; private set; }
    public int Version { get; private set; }

    public static LeagueGroup Create(int weekId, League league, int division, DateTime nowUtc)
    {
        LeagueRules.EnsureValid(league, division);
        return new LeagueGroup { WeekId = weekId, League = league, Division = division, CreatedAt = nowUtc };
    }

    public bool IsGlobal => League == League.Cristal;

    public bool HasRoom => ClosedAt is null && (IsGlobal || MemberCount < LeagueRules.GroupSize);

    internal void AddMember()
    {
        if (!HasRoom)
        {
            throw new InvalidOperationException("O grupo está cheio ou já foi fechado.");
        }

        MemberCount++;
        Version++;
    }

    public void Close(DateTime nowUtc)
    {
        if (ClosedAt is not null)
        {
            throw new InvalidOperationException("O grupo já foi fechado.");
        }

        ClosedAt = nowUtc;
        Version++;
    }
}

/// <summary>
/// Participação de um jogador numa semana (tabela LeagueGroupMembers, com o desvio do Apêndice A.3):
/// a linha nasce na primeira partida ranqueada da semana e acumula bits e partidas. Na 5ª partida
/// o jogador entra num grupo da sua divisão (Apêndice A.8); antes disso, <see cref="GroupId"/> é nulo.
/// </summary>
public class LeagueGroupMember
{
    private LeagueGroupMember()
    {
    }

    public long Id { get; private set; }
    public int WeekId { get; private set; }
    public Guid UserId { get; private set; }
    public long? GroupId { get; private set; }
    public LeagueGroup? Group { get; private set; }

    /// <summary>Liga e divisão do grupo; até entrar num grupo, as do jogador na primeira partida da semana.</summary>
    public League League { get; private set; }

    public int Division { get; private set; }

    /// <summary>Bits da semana (decimal: o Style gera meio bit).</summary>
    public decimal Bits { get; private set; }

    /// <summary>Partidas que somaram bits: no máximo 20 (seção 5.4).</summary>
    public int MatchesCounted { get; private set; }

    /// <summary>Todas as partidas ranqueadas da semana: o mínimo de 5 conta aqui.</summary>
    public int MatchesPlayed { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? JoinedAt { get; private set; }

    public int? FinalPosition { get; private set; }
    public WeeklyOutcome? Outcome { get; private set; }
    public double? OverallRatingAtClose { get; private set; }

    public static LeagueGroupMember Start(int weekId, Guid userId, League league, int division, DateTime nowUtc)
    {
        LeagueRules.EnsureValid(league, division);
        return new LeagueGroupMember
        {
            WeekId = weekId,
            UserId = userId,
            League = league,
            Division = division,
            CreatedAt = nowUtc
        };
    }

    /// <summary>Já tem as 5 partidas e ainda não está num grupo.</summary>
    public bool ReadyForGroup => GroupId is null && Group is null && MatchesPlayed >= LeagueRules.MinimumMatchesPerWeek;

    public bool HasGroup => GroupId is not null || Group is not null;

    /// <summary>
    /// Registra uma partida ranqueada. <paramref name="bits"/> já vem do <see cref="BitsCalculator"/>,
    /// calculado com <see cref="MatchesCounted"/>; depois das 20 primeiras, a partida só conta para o mínimo.
    /// Devolve os bits que de fato somaram.
    /// </summary>
    public decimal RecordMatch(decimal bits)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(bits);
        if (Outcome is not null)
        {
            throw new InvalidOperationException("A semana deste jogador já foi fechada.");
        }

        MatchesPlayed++;
        if (!BitsCalculator.Counts(MatchesCounted))
        {
            return 0m;
        }

        MatchesCounted++;
        Bits += bits;
        return bits;
    }

    /// <summary>Entra no grupo (da mesma semana) e assume a liga e a divisão dele.</summary>
    public void JoinGroup(LeagueGroup group, DateTime nowUtc)
    {
        if (HasGroup)
        {
            throw new InvalidOperationException("O jogador já está num grupo nesta semana.");
        }

        if (group.WeekId != WeekId)
        {
            throw new InvalidOperationException("O grupo é de outra semana.");
        }

        group.AddMember();
        Group = group;
        League = group.League;
        Division = group.Division;
        JoinedAt = nowUtc;
    }

    /// <summary>
    /// Atualiza a liga e a divisão de quem ainda não entrou num grupo: a linha pode ter nascido
    /// antes do fechamento da semana anterior, que mudou a divisão do jogador.
    /// </summary>
    public void Relocate(League league, int division)
    {
        LeagueRules.EnsureValid(league, division);
        if (HasGroup)
        {
            throw new InvalidOperationException("O jogador já está num grupo nesta semana.");
        }

        League = league;
        Division = division;
    }

    /// <summary>Fechamento de quem não chegou às 5 partidas: fora do ranking, permanece na divisão.</summary>
    public void SkipRanking()
    {
        if (Outcome is not null)
        {
            throw new InvalidOperationException("A semana deste jogador já foi fechada.");
        }

        if (HasGroup)
        {
            throw new InvalidOperationException("Quem está num grupo entra no ranking.");
        }

        Outcome = WeeklyOutcome.NotRanked;
    }

    /// <summary>Resultado do fechamento da semana.</summary>
    public void Finish(int position, WeeklyOutcome outcome, double overallRating)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(position, 1);
        if (Outcome is not null)
        {
            throw new InvalidOperationException("A semana deste jogador já foi fechada.");
        }

        FinalPosition = position;
        Outcome = outcome;
        OverallRatingAtClose = overallRating;
    }
}
