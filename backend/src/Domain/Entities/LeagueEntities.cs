using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Entities;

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

    public League League { get; private set; }

    public int Division { get; private set; }

    public decimal Bits { get; private set; }

    public int MatchesCounted { get; private set; }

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

    public bool ReadyForGroup => GroupId is null && Group is null && MatchesPlayed >= LeagueRules.MinimumMatchesPerWeek;

    public bool HasGroup => GroupId is not null || Group is not null;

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
