using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;
using Microsoft.Extensions.Logging;

namespace DevMania.Application.Features.Leagues;

/// <summary>
/// Virada da semana (seção 5.4), chamada pelo job do Quartz no domingo à 0h e, no Development,
/// pela virada manual. Para cada semana vencida: fecha cada grupo numa transação (ordena, aplica
/// as zonas proporcionais, sobe ou desce o jogador), depois o Cristal pelo ranking global, marca
/// quem ficou abaixo de 5 partidas como fora do ranking e fecha a semana. Por fim, coloca em
/// grupos quem já tem 5 partidas na semana atual. Rodar de novo não muda nada: cada passo só
/// pega o que ainda está aberto.
/// </summary>
public sealed class WeeklyCloseService(
    ILeagueRepository leagues,
    IPlayerRepository players,
    LeagueService leagueService,
    ISocialRepository social,
    IUnitOfWork unitOfWork,
    ILogger<WeeklyCloseService> logger)
{
    public async Task<WeeklyCloseReportDto> CloseDueWeeksAsync(DateTime now, CancellationToken cancellationToken)
    {
        unitOfWork.ClearTracking();
        var due = (await leagues.GetOpenWeeksEndedByAsync(now, cancellationToken)).Select(w => w.Id).ToList();

        var closed = new List<ClosedWeekDto>();
        foreach (var weekId in due)
        {
            // Com o job parado por mais de uma semana, quem completou 5 partidas numa semana seguinte
            // ficou esperando a anterior fechar: entra no grupo antes do fechamento desta.
            await leagueService.PlacePendingAsync(weekId, now, cancellationToken);
            closed.Add(await CloseWeekAsync(weekId, now, cancellationToken));
        }

        unitOfWork.ClearTracking();
        var current = await leagueService.EnsureCurrentWeekAsync(now, cancellationToken);
        var placed = await leagueService.PlacePendingAsync(current.Id, now, cancellationToken);

        return new WeeklyCloseReportDto(closed, current.Id, current.StartsAt, current.EndsAt, placed);
    }

    /// <summary>Virada manual (só no Development): a semana atual termina agora e é fechada na hora.</summary>
    public async Task<WeeklyCloseReportDto> ForceCloseCurrentWeekAsync(DateTime now, CancellationToken cancellationToken)
    {
        // Em segundos inteiros: o fim desta semana vira o início da próxima, procurado por igualdade
        // no banco, que guarda só microssegundos.
        now = new DateTime(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);

        unitOfWork.ClearTracking();
        var current = await leagueService.EnsureCurrentWeekAsync(now, cancellationToken);
        if (now <= current.StartsAt)
        {
            throw AppException.Conflict("week_just_started", "A semana acabou de começar. Tente de novo em instantes.");
        }

        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            unitOfWork.ClearTracking();
            var week = await leagues.GetWeekAsync(current.Id, ct)
                ?? throw new InvalidOperationException($"Semana {current.Id} não encontrada.");
            week.EndNow(now);
            await unitOfWork.SaveChangesAsync(ct);
            return true;
        }, cancellationToken);

        return await CloseDueWeeksAsync(now, cancellationToken);
    }

    private async Task<ClosedWeekDto> CloseWeekAsync(int weekId, DateTime now, CancellationToken cancellationToken)
    {
        var groupIds = (await leagues.GetOpenGroupsAsync(weekId, cancellationToken))
            .Where(g => !g.IsGlobal)
            .Select(g => g.Id)
            .ToList();

        var tally = Tally.Empty;
        foreach (var groupId in groupIds)
        {
            tally += await unitOfWork.ExecuteInTransactionAsync(ct => CloseGroupAsync(groupId, now, ct), cancellationToken);
        }

        tally += await unitOfWork.ExecuteInTransactionAsync(ct => CloseCristalAsync(weekId, now, ct), cancellationToken);

        var (week, notRanked) = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            unitOfWork.ClearTracking();
            var week = await leagues.GetWeekAsync(weekId, ct)
                ?? throw new InvalidOperationException($"Semana {weekId} não encontrada.");

            var pending = await leagues.GetUngroupedMembersAsync(weekId, 0, ct);
            foreach (var member in pending)
            {
                member.SkipRanking();
                social.Add(InboxMessage.Create(member.UserId, InboxKind.WeekResult, "Semana encerrada: fora do ranking",
                    $"Você jogou {member.MatchesPlayed} de {LeagueRules.MinimumMatchesPerWeek} duelos e continua em {Label(member.League, member.Division)}.",
                    now));
            }

            week.Close(now);
            await unitOfWork.SaveChangesAsync(ct);
            return (week, pending.Count);
        }, cancellationToken);

        logger.LogInformation(
            "Semana {WeekId} fechada: {Groups} grupos, {Promoted} sobem, {Stayed} ficam, {Relegated} descem, {NotRanked} fora do ranking",
            weekId, tally.Groups, tally.Promoted, tally.Stayed, tally.Relegated, notRanked);

        return new ClosedWeekDto(week.Id, week.StartsAt, week.EndsAt, tally.Groups, tally.Promoted, tally.Stayed, tally.Relegated, notRanked);
    }

    private async Task<Tally> CloseGroupAsync(long groupId, DateTime now, CancellationToken cancellationToken)
    {
        unitOfWork.ClearTracking();
        var group = await leagues.GetGroupAsync(groupId, cancellationToken);
        if (group is null || group.ClosedAt is not null)
        {
            return Tally.Empty;
        }

        var members = (await leagues.GetGroupMembersAsync(groupId, cancellationToken)).Where(m => m.Outcome is null).ToList();
        var tally = await RankAsync(members, group.League,
            (position, size) => LeagueRules.EvaluateWeek(group.League, position, size), now, cancellationToken);

        group.Close(now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return tally with { Groups = 1 };
    }

    /// <summary>Cristal: um ranking só, pelo rating geral; quem passa da 100ª posição volta para Diamante 1.</summary>
    private async Task<Tally> CloseCristalAsync(int weekId, DateTime now, CancellationToken cancellationToken)
    {
        unitOfWork.ClearTracking();
        var groups = (await leagues.GetOpenGroupsAsync(weekId, cancellationToken)).Where(g => g.IsGlobal).ToList();
        if (groups.Count == 0)
        {
            return Tally.Empty;
        }

        var members = (await leagues.GetGroupedMembersInLeagueAsync(weekId, League.Cristal, cancellationToken))
            .Where(m => m.Outcome is null)
            .ToList();
        var tally = await RankAsync(members, League.Cristal, (position, _) => LeagueRules.EvaluateCristal(position), now, cancellationToken);

        foreach (var group in groups)
        {
            group.Close(now);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return tally with { Groups = groups.Count };
    }

    private async Task<Tally> RankAsync(IReadOnlyList<LeagueGroupMember> members, League league, Func<int, int, WeeklyOutcome> evaluate,
        DateTime now, CancellationToken cancellationToken)
    {
        if (members.Count == 0)
        {
            return Tally.Empty;
        }

        var ids = members.Select(m => m.UserId).ToList();
        var ratings = await players.GetRatingsAsync(ids, cancellationToken);
        var playerLeagues = await players.GetLeaguesAsync(ids, cancellationToken);
        var byId = members.ToDictionary(m => m.UserId);

        var ordered = WeeklyRanking.Order(
            members.Select(m => new RankingEntry(m.UserId, m.Bits, LeagueService.Overall(ratings, m.UserId), m.JoinedAt ?? m.CreatedAt)),
            LeagueRules.GetRankingMetric(league));

        var tally = Tally.Empty;
        for (var index = 0; index < ordered.Count; index++)
        {
            var entry = ordered[index];
            var member = byId[entry.UserId];
            var outcome = evaluate(index + 1, ordered.Count);
            member.Finish(index + 1, outcome, entry.OverallRating);

            if (playerLeagues.TryGetValue(entry.UserId, out var playerLeague)
                && playerLeague.League == member.League && playerLeague.Division == member.Division)
            {
                playerLeague.ApplyWeeklyOutcome(outcome);
                social.Add(WeekResult(entry.UserId, index + 1, outcome, playerLeague, now));
            }
            else
            {
                // A divisão mudou por fora (ajuste manual): o resultado fica registrado, mas não é aplicado.
                logger.LogWarning("Jogador {UserId} não está mais em {League} {Division}; resultado {Outcome} não aplicado",
                    entry.UserId, member.League, member.Division, outcome);
            }

            tally += outcome switch
            {
                WeeklyOutcome.Promoted => new Tally(0, 1, 0, 0),
                WeeklyOutcome.Relegated => new Tally(0, 0, 0, 1),
                _ => new Tally(0, 0, 1, 0)
            };
        }

        return tally;
    }

    private static InboxMessage WeekResult(Guid userId, int position, WeeklyOutcome outcome, PlayerLeague league, DateTime now)
    {
        var label = Label(league.League!.Value, league.Division!.Value);
        var title = outcome switch
        {
            WeeklyOutcome.Promoted => $"Você subiu para {label}!",
            WeeklyOutcome.Relegated => $"Você desceu para {label}",
            _ => $"Você continua em {label}"
        };
        return InboxMessage.Create(userId, InboxKind.WeekResult, title, $"Você terminou a semana em {position}º lugar.", now);
    }

    private static string Label(League league, int division) => league == League.Cristal ? "Cristal" : $"{league} {division}";

    private readonly record struct Tally(int Groups, int Promoted, int Stayed, int Relegated)
    {
        public static Tally Empty => default;

        public static Tally operator +(Tally a, Tally b) =>
            new(a.Groups + b.Groups, a.Promoted + b.Promoted, a.Stayed + b.Stayed, a.Relegated + b.Relegated);
    }
}
