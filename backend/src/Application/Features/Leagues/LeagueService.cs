using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Application.Features.Leagues;

/// <summary>
/// Liga da semana (seção 5.4): bits de cada partida ranqueada, entrada no grupo na 5ª partida
/// (Apêndice A.8) e as telas do grupo e do ranking global do Cristal.
/// </summary>
public sealed class LeagueService(ILeagueRepository leagues, IPlayerRepository players, IUnitOfWork unitOfWork)
{
    /// <summary>
    /// Semana que contém <paramref name="now"/>, criada se ainda não existe. Grava na hora: chame
    /// fora da transação que vai registrar a partida.
    /// </summary>
    public async Task<LeagueWeek> EnsureCurrentWeekAsync(DateTime now, CancellationToken cancellationToken)
    {
        var week = await leagues.GetWeekContainingAsync(now, cancellationToken);
        if (week is not null)
        {
            return week;
        }

        var (start, end) = GameCalendar.WeekBoundsUtc(now);

        // Depois de uma virada manual (Development), a semana fechada termina antes do domingo:
        // a nova começa onde ela terminou.
        var latest = await leagues.GetLatestWeekAsync(cancellationToken);
        if (latest is not null && latest.EndsAt > start && latest.EndsAt < end)
        {
            start = latest.EndsAt;
        }

        return await leagues.GetOrCreateWeekAsync(start, end, cancellationToken);
    }

    /// <summary>
    /// Registra uma partida ranqueada na semana do jogador. Roda dentro da transação que fecha a
    /// partida; a semana precisa existir (<see cref="EnsureCurrentWeekAsync"/>). Na 5ª partida, o
    /// jogador entra num grupo aberto da divisão, ou num grupo novo.
    /// </summary>
    public async Task<WeeklyMatchResult> RecordRankedMatchAsync(Guid userId, GameMode mode, bool won, int roundsWon, int roundsLost,
        DateTime now, CancellationToken cancellationToken)
    {
        var playerLeague = await players.GetLeagueAsync(userId, cancellationToken);
        if (playerLeague?.League is not { } league || playerLeague.Division is not { } division)
        {
            return WeeklyMatchResult.None;
        }

        var week = await leagues.GetWeekContainingAsync(now, cancellationToken);
        if (week is null || week.Status == LeagueWeekStatus.Closed)
        {
            return WeeklyMatchResult.None;
        }

        var member = await leagues.GetMemberAsync(week.Id, userId, cancellationToken);
        if (member is null)
        {
            member = LeagueGroupMember.Start(week.Id, userId, league, division, now);
            leagues.Add(member);
        }
        else if (member.Outcome is not null)
        {
            // A semana fechou enquanto a partida terminava.
            return WeeklyMatchResult.None;
        }

        var counted = BitsCalculator.Counts(member.MatchesCounted);
        var bits = BitsCalculator.ForMatch(mode, league, won, roundsWon, roundsLost, member.MatchesCounted);
        var added = member.RecordMatch(bits);

        if (member.ReadyForGroup)
        {
            await TryJoinGroupAsync(member, week, playerLeague, now, cancellationToken);
        }

        return new WeeklyMatchResult(added, counted);
    }

    /// <summary>
    /// Coloca em grupos quem já tem 5 partidas na semana e ainda está sem grupo (porque a semana
    /// anterior não tinha fechado). Um jogador por transação. Devolve quantos entraram.
    /// </summary>
    public async Task<int> PlacePendingAsync(int weekId, DateTime now, CancellationToken cancellationToken)
    {
        unitOfWork.ClearTracking();
        var pending = (await leagues.GetUngroupedMembersAsync(weekId, LeagueRules.MinimumMatchesPerWeek, cancellationToken))
            .Select(m => m.UserId)
            .ToList();

        var placed = 0;
        foreach (var userId in pending)
        {
            var joined = await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                unitOfWork.ClearTracking();
                var week = await leagues.GetWeekAsync(weekId, ct);
                var member = await leagues.GetMemberAsync(weekId, userId, ct);
                var playerLeague = await players.GetLeagueAsync(userId, ct);
                if (week is null || week.Status == LeagueWeekStatus.Closed || member is not { ReadyForGroup: true, Outcome: null }
                    || playerLeague?.League is null)
                {
                    return false;
                }

                var ok = await TryJoinGroupAsync(member, week, playerLeague, now, ct);
                await unitOfWork.SaveChangesAsync(ct);
                return ok;
            }, cancellationToken);

            placed += joined ? 1 : 0;
        }

        return placed;
    }

    private async Task<bool> TryJoinGroupAsync(LeagueGroupMember member, LeagueWeek week, PlayerLeague playerLeague, DateTime now,
        CancellationToken cancellationToken)
    {
        // Enquanto a semana anterior não fecha, a divisão do jogador ainda pode mudar.
        if (await leagues.HasOpenWeekBeforeAsync(week.StartsAt, cancellationToken))
        {
            return false;
        }

        var league = playerLeague.League!.Value;
        var division = playerLeague.Division!.Value;
        member.Relocate(league, division);

        var group = await leagues.FindOpenGroupAsync(week.Id, league, division, cancellationToken);
        if (group is null)
        {
            group = LeagueGroup.Create(week.Id, league, division, now);
            leagues.Add(group);
        }

        member.JoinGroup(group, now);

        // Grava já: se o outro jogador da mesma partida também entrar agora, encontra este grupo.
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>Tela de ligas: a semana, o progresso do jogador e o ranking do grupo dele.</summary>
    public async Task<MyLeagueDto> GetMyGroupAsync(Guid userId, DateTime now, CancellationToken cancellationToken)
    {
        var playerLeague = await players.GetLeagueAsync(userId, cancellationToken);
        var week = await leagues.GetWeekContainingAsync(now, cancellationToken);
        var (startsAt, endsAt) = week is null ? GameCalendar.WeekBoundsUtc(now) : (week.StartsAt, week.EndsAt);
        var member = week is null ? null : await leagues.GetMemberAsync(week.Id, userId, cancellationToken);

        if (playerLeague?.League is not { } currentLeague)
        {
            return new MyLeagueDto(null, null, RankingMetric.Bits, startsAt, endsAt, 0m, 0, 0, BitsCalculator.MatchesCountedPerWeek,
                LeagueRules.MinimumMatchesPerWeek, false, false, null, null, LeagueRules.GroupSize, 0, 0, []);
        }

        var inGroup = member?.HasGroup == true;
        var league = inGroup ? member!.League : currentLeague;
        var division = inGroup ? member!.Division : playerLeague.Division!.Value;
        var metric = LeagueRules.GetRankingMetric(league);

        IReadOnlyList<LeagueStandingDto> standings = [];
        var groupSize = league == League.Cristal ? LeagueRules.CristalCapacity : LeagueRules.GroupSize;
        WeeklyZones zones = league == League.Cristal ? new(0, 0) : LeagueRules.Zones(league, LeagueRules.GroupSize);

        if (inGroup)
        {
            var groupMembers = league == League.Cristal
                ? await leagues.GetGroupedMembersInLeagueAsync(week!.Id, League.Cristal, cancellationToken)
                : await leagues.GetGroupMembersAsync(member!.GroupId ?? member.Group!.Id, cancellationToken);

            standings = await BuildStandingsAsync(groupMembers, league, userId, cancellationToken);
            if (league == League.Cristal)
            {
                zones = new WeeklyZones(0, Math.Max(0, groupMembers.Count - LeagueRules.CristalCapacity));
            }
            else
            {
                groupSize = groupMembers.Count;
                zones = LeagueRules.Zones(league, groupSize);
            }
        }

        var you = standings.FirstOrDefault(s => s.IsYou);
        var waiting = member is { ReadyForGroup: true } && await leagues.HasOpenWeekBeforeAsync(startsAt, cancellationToken);

        return new MyLeagueDto(
            league,
            division,
            metric,
            startsAt,
            endsAt,
            member?.Bits ?? 0m,
            member?.MatchesPlayed ?? 0,
            member?.MatchesCounted ?? 0,
            BitsCalculator.MatchesCountedPerWeek,
            LeagueRules.MinimumMatchesPerWeek,
            inGroup,
            waiting,
            you?.Position,
            you?.Zone,
            groupSize,
            zones.Promotion,
            zones.Relegation,
            standings);
    }

    /// <summary>Ranking global do Cristal pelo rating geral atual; as 100 vagas valem para quem fez 5 partidas.</summary>
    public async Task<GlobalRankingDto> GetGlobalAsync(Guid userId, DateTime now, CancellationToken cancellationToken)
    {
        var week = await leagues.GetWeekContainingAsync(now, cancellationToken);
        var endsAt = week?.EndsAt ?? GameCalendar.WeekBoundsUtc(now).EndsAt;

        var ids = await players.GetUserIdsInLeagueAsync(League.Cristal, cancellationToken);
        if (ids.Count == 0)
        {
            return new GlobalRankingDto(LeagueRules.CristalCapacity, LeagueRules.MinimumMatchesPerWeek, endsAt, []);
        }

        var ratings = await players.GetRatingsAsync(ids, cancellationToken);
        var cards = await players.GetCardsAsync(ids, cancellationToken);
        var matches = week is null
            ? new Dictionary<Guid, int>()
            : (await leagues.GetMembersAsync(week.Id, ids, cancellationToken)).ToDictionary(m => m.UserId, m => m.MatchesPlayed);

        var rows = ids
            .Select(id => (UserId: id, Rating: Overall(ratings, id), Matches: matches.GetValueOrDefault(id)))
            .OrderByDescending(r => r.Matches >= LeagueRules.MinimumMatchesPerWeek)
            .ThenByDescending(r => r.Rating)
            .ThenBy(r => r.UserId)
            .ToList();

        var position = 0;
        var standings = rows.Select(r =>
        {
            var ranked = r.Matches >= LeagueRules.MinimumMatchesPerWeek;
            var card = cards.GetValueOrDefault(r.UserId);
            return new GlobalStandingDto(ranked ? ++position : null, r.UserId, card?.DisplayName ?? "Jogador", card?.AvatarUrl,
                Math.Round(r.Rating, 1), r.Matches, ranked, r.UserId == userId);
        }).ToList();

        return new GlobalRankingDto(LeagueRules.CristalCapacity, LeagueRules.MinimumMatchesPerWeek, endsAt, standings);
    }

    private async Task<IReadOnlyList<LeagueStandingDto>> BuildStandingsAsync(IReadOnlyList<LeagueGroupMember> members, League league,
        Guid userId, CancellationToken cancellationToken)
    {
        var ids = members.Select(m => m.UserId).ToList();
        var ratings = await players.GetRatingsAsync(ids, cancellationToken);
        var cards = await players.GetCardsAsync(ids, cancellationToken);
        var byId = members.ToDictionary(m => m.UserId);

        var ordered = WeeklyRanking.Order(
            members.Select(m => new RankingEntry(m.UserId, m.Bits, Overall(ratings, m.UserId), m.JoinedAt ?? m.CreatedAt)),
            LeagueRules.GetRankingMetric(league));

        var ratingVisible = LeagueRules.IsRatingVisible(league);
        var standings = ordered.Select((entry, index) =>
        {
            var position = index + 1;
            var member = byId[entry.UserId];
            var card = cards.GetValueOrDefault(entry.UserId);
            return new LeagueStandingDto(position, entry.UserId, card?.DisplayName ?? "Jogador", card?.AvatarUrl, member.Bits,
                member.MatchesCounted, ratingVisible ? Math.Round(entry.OverallRating, 1) : null,
                ZoneOf(league, position, ordered.Count), entry.UserId == userId);
        }).ToList();

        // O Cristal pode passar das 100 vagas: a lista mostra as 100 e a linha do jogador.
        if (league == League.Cristal && standings.Count > LeagueRules.CristalCapacity)
        {
            standings = standings.Where(s => s.Position <= LeagueRules.CristalCapacity || s.IsYou).ToList();
        }

        return standings;
    }

    private static LeagueZone ZoneOf(League league, int position, int groupSize)
    {
        var outcome = league == League.Cristal
            ? LeagueRules.EvaluateCristal(position)
            : LeagueRules.EvaluateWeek(league, position, groupSize);

        return outcome switch
        {
            WeeklyOutcome.Promoted => LeagueZone.Promotion,
            WeeklyOutcome.Relegated => LeagueZone.Relegation,
            _ => LeagueZone.Stay
        };
    }

    internal static double Overall(IReadOnlyDictionary<Guid, IReadOnlyDictionary<GameMode, int>> ratings, Guid userId) =>
        OverallRating.Calculate(ratings.TryGetValue(userId, out var byMode) ? byMode : new Dictionary<GameMode, int>());
}
