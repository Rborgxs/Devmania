using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;
using DevMania.Domain.Tournaments;
using Microsoft.Extensions.Logging;

using DevMania.Application.Features.Social;

namespace DevMania.Application.Features.Tournaments;

// O relógio do torneio, chamado pelo TournamentJob a cada 5 minutos. Idempotente: rodar de novo não muda nada nem paga em dobro.
public sealed class TournamentScheduler(
    ITournamentRepository tournaments,
    IPlayerRepository players,
    ILedgerRepository ledger,
    ISocialRepository social,
    IUnitOfWork unitOfWork,
    GameCalendar calendar,
    ILogger<TournamentScheduler> logger)
{
    // O torneio da semana do jogo (domingo a sábado), identificado pela sexta.
    public async Task<(Tournament Tournament, bool Created)> EnsureCurrentAsync(CancellationToken cancellationToken)
    {
        var friday = TournamentRules.FridayOf(calendar.Today);
        if (await tournaments.GetByFridayAsync(friday, cancellationToken) is { } existing)
        {
            return (existing, false);
        }

        var season = SeasonRules.For(friday);
        var created = new Tournament(friday, season.Mode, season.Key,
            GameCalendar.LocalToUtc(friday, TournamentRules.RegistrationCloses),
            GameCalendar.LocalToUtc(friday, TournamentRules.WindowOpens),
            calendar.UtcNow);
        tournaments.Add(created);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Torneio de {Friday} criado no modo {Mode}", friday, season.Mode);
            return (created, true);
        }
        catch (UniqueConstraintViolationException)
        {
            unitOfWork.ClearTracking();
            return (await tournaments.GetByFridayAsync(friday, cancellationToken)
                ?? throw new InvalidOperationException("Torneio da semana não encontrado após conflito."), false);
        }
    }

    public async Task<TournamentTickReportDto> TickAsync(CancellationToken cancellationToken)
    {
        var (_, created) = await EnsureCurrentAsync(cancellationToken);
        var report = new TickCounters { Created = created ? 1 : 0 };

        foreach (var id in (await tournaments.GetUnfinishedAsync(cancellationToken)).Select(t => t.Id).ToList())
        {
            try
            {
                await unitOfWork.ExecuteInTransactionAsync(ct => AdvanceAsync(id, calendar.UtcNow, report, ct), cancellationToken);
            }
            catch (ConcurrencyConflictException)
            {
                // Um Pronto ou o fim de um duelo mexeu na chave ao mesmo tempo: o próximo tick continua.
                unitOfWork.ClearTracking();
                logger.LogInformation("Torneio {TournamentId} mudou durante o tick; fica para o próximo", id);
            }
        }

        return new TournamentTickReportDto(report.Created, report.Started, report.Cancelled, report.Resolved, report.Paid);
    }

    // Rota de dev: adianta o relógio do torneio até o próximo marco (fechar inscrições, abrir a janela, 21h ou 23h) e roda o tick.
    public async Task<TournamentTickReportDto> AdvanceClockAsync(CancellationToken cancellationToken)
    {
        await EnsureCurrentAsync(cancellationToken);
        var unfinished = await tournaments.GetUnfinishedAsync(cancellationToken);
        var target = unfinished.Where(t => t.Status == TournamentStatus.Running).MinBy(t => t.FridayDate)
            ?? unfinished.Where(t => t.Status == TournamentStatus.Open).MinBy(t => t.FridayDate);

        if (target is not null)
        {
            var now = calendar.UtcNow;
            var matches = target.Status == TournamentStatus.Running ? await tournaments.GetMatchesAsync(target.Id, cancellationToken) : [];
            if (NextMilestone(target, matches, now) is { } milestone)
            {
                target.Shift(milestone - now);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                logger.LogInformation("Dev: relógio do torneio {TournamentId} adiantado em {Delta}", target.Id, milestone - now);
            }
        }

        return await TickAsync(cancellationToken);
    }

    public static DateTime? NextMilestone(Tournament tournament, IReadOnlyList<TournamentMatch> matches, DateTime now)
    {
        if (tournament.Status == TournamentStatus.Open)
        {
            return tournament.RegistrationClosesAt > now ? tournament.RegistrationClosesAt : null;
        }

        for (var round = 1; round <= TournamentRules.Rounds; round++)
        {
            var pending = matches.Where(m => m.Round == round && !m.IsResolved).ToList();
            if (pending.Count == 0)
            {
                continue;
            }

            var window = tournament.Window(round);
            return new[] { window.StartsAt }
                .Concat(pending.Select(m => m.ReadyDeadline(window)))
                .Append(window.EndsAt)
                .Where(t => t > now)
                .Order()
                .Cast<DateTime?>()
                .FirstOrDefault();
        }

        return null;
    }

    private async Task<int> AdvanceAsync(Guid tournamentId, DateTime now, TickCounters report, CancellationToken cancellationToken)
    {
        var tournament = await tournaments.GetAsync(tournamentId, cancellationToken);
        if (tournament is null || tournament.Status is TournamentStatus.Finished or TournamentStatus.Cancelled)
        {
            return 0;
        }

        IReadOnlyList<TournamentMatch> matches;
        if (tournament.Status == TournamentStatus.Open)
        {
            if (now < tournament.RegistrationClosesAt)
            {
                return 0;
            }

            var bracket = await CloseRegistrationAsync(tournament, now, cancellationToken);
            if (bracket is null)
            {
                report.Cancelled++;
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return 0;
            }

            report.Started++;
            matches = bracket;
        }
        else
        {
            matches = await tournaments.GetMatchesAsync(tournament.Id, cancellationToken);
        }

        report.Resolved += Progress(tournament, matches, now);

        var final = matches.Single(m => m.Round == TournamentRules.FinalRound);
        if (final.IsResolved)
        {
            report.Paid += await PayAsync(tournament, matches, now, cancellationToken);
            tournament.Finish(now);
            logger.LogInformation("Torneio {TournamentId} terminado; campeão {WinnerId}", tournament.Id, final.WinnerId);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return 0;
    }

    // Fecha as inscrições: com menos de 4 cancela; senão monta a chave de 8 pelo rating do modo, com byes.
    private async Task<IReadOnlyList<TournamentMatch>?> CloseRegistrationAsync(Tournament tournament, DateTime now,
        CancellationToken cancellationToken)
    {
        var entries = await tournaments.GetEntriesAsync(tournament.Id, cancellationToken);
        var title = $"Torneio de {tournament.FridayDate:dd/MM}";
        if (entries.Count < TournamentRules.MinimumEntries)
        {
            tournament.Cancel(now);
            foreach (var entry in entries)
            {
                await social.AddNoticeAsync(InboxMessage.Create(entry.UserId, InboxKind.TournamentCancelled, $"{title} cancelado",
                    $"O torneio precisava de {TournamentRules.MinimumEntries} inscritos e teve {entries.Count}. Tente na próxima semana.", now), cancellationToken);
            }

            logger.LogInformation("Torneio {TournamentId} cancelado com {Count} inscrito(s)", tournament.Id, entries.Count);
            return null;
        }

        var ratings = await players.GetRatingsAsync(entries.Select(e => e.UserId), cancellationToken);
        var seats = TournamentRules.Seed(entries.Select(e => new TournamentSeedInput(e.UserId,
            RatingOf(ratings, e.UserId, tournament.Mode), e.RegisteredAt)));
        foreach (var seat in seats)
        {
            entries.Single(e => e.UserId == seat.UserId).AssignSeed(seat.Seed, seat.Rating);
        }

        var matches = new List<TournamentMatch>();
        foreach (var (pair, slot) in TournamentRules.FirstRound(seats).Select((p, i) => (p, i)))
        {
            var match = new TournamentMatch(tournament.Id, 1, slot, pair.A?.UserId, pair.B?.UserId);
            if (match.Players.Count() == 1)
            {
                match.Resolve(TournamentMatchResult.Bye, match.Players.Single(), now);
            }

            matches.Add(match);
        }

        for (var round = 2; round <= TournamentRules.Rounds; round++)
        {
            for (var slot = 0; slot < TournamentRules.MatchesIn(round); slot++)
            {
                matches.Add(new TournamentMatch(tournament.Id, round, slot));
            }
        }

        matches.ForEach(tournaments.Add);
        tournament.Start();
        logger.LogInformation("Torneio {TournamentId} começou com {Count} inscritos", tournament.Id, seats.Count);
        return matches;
    }

    // Avança a chave: leva os vencedores para a fase seguinte, aplica o W.O. e o "os dois saem". Devolve quantas partidas resolveu.
    public static int Progress(Tournament tournament, IReadOnlyList<TournamentMatch> matches, DateTime now)
    {
        var resolved = 0;
        foreach (var match in matches.OrderBy(m => m.Round).ThenBy(m => m.Slot))
        {
            if (match.IsResolved)
            {
                continue;
            }

            if (match.Round > 1)
            {
                var feeders = matches.Where(m => m.Round == match.Round - 1 && m.Slot / 2 == match.Slot).OrderBy(m => m.Slot).ToList();
                foreach (var feeder in feeders.Where(f => f.WinnerId is not null))
                {
                    var isA = feeder.Slot % 2 == 0;
                    if ((isA ? match.PlayerAId : match.PlayerBId) is null)
                    {
                        match.Seat(isA, feeder.WinnerId);
                    }
                }

                if (feeders.Any(f => !f.IsResolved))
                {
                    continue;
                }

                // Vaga vazia (os dois faltaram antes): o outro passa por W.O.; sem ninguém, ninguém avança.
                if (!match.HasBothPlayers)
                {
                    match.Resolve(match.Players.Any() ? TournamentMatchResult.WalkOver : TournamentMatchResult.NoShow,
                        match.Players.Cast<Guid?>().FirstOrDefault(), now);
                    resolved++;
                    continue;
                }
            }

            // Duelo começado nunca leva W.O.: espera o fim dele.
            if (!match.HasBothPlayers || match.MatchId is not null)
            {
                continue;
            }

            var window = tournament.Window(match.Round);
            if (now >= match.ReadyDeadline(window))
            {
                match.ApplyNoShow(now);
            }

            if (!match.IsResolved && now >= window.EndsAt)
            {
                match.Resolve(TournamentMatchResult.NoShow, null, now);
            }

            if (match.IsResolved)
            {
                resolved++;
            }
        }

        return resolved;
    }

    // 1º e 2º saem da final; quem chegou à semifinal e não foi campeão nem vice leva o prêmio de semifinalista.
    public static IReadOnlyList<(Guid UserId, int Place)> Placements(IReadOnlyList<TournamentMatch> matches)
    {
        var final = matches.Single(m => m.Round == TournamentRules.FinalRound);
        var places = new Dictionary<Guid, int>();
        if (final.WinnerId is { } champion)
        {
            places[champion] = 1;
            if (final.OpponentOf(champion) is { } runnerUp)
            {
                places[runnerUp] = 2;
            }
        }

        foreach (var player in matches.Where(m => m.Round == TournamentRules.SemifinalRound).SelectMany(m => m.Players))
        {
            places.TryAdd(player, 3);
        }

        return places.Select(p => (p.Key, p.Value)).OrderBy(p => p.Value).ToList();
    }

    private async Task<int> PayAsync(Tournament tournament, IReadOnlyList<TournamentMatch> matches, DateTime now,
        CancellationToken cancellationToken)
    {
        var paid = 0;
        foreach (var (userId, place) in Placements(matches))
        {
            var amount = TournamentRules.Prize(place);
            if (amount <= 0 || await tournaments.PrizePaidAsync(tournament.Id, userId, cancellationToken))
            {
                continue;
            }

            var profile = await players.GetProfileAsync(userId, cancellationToken);
            if (profile is null)
            {
                continue;
            }

            ledger.Add(profile.Post(Currency.Jewel, amount, LedgerReason.TournamentPrize, "Tournament", tournament.Id.ToString(), now));
            tournaments.Add(new TournamentPrize(tournament.Id, userId, place, amount, now));
            var label = place switch { 1 => "foi campeão", 2 => "foi vice-campeão", _ => "chegou à semifinal" };
            await social.AddNoticeAsync(InboxMessage.Create(userId, InboxKind.TournamentPrize, $"Torneio de {tournament.FridayDate:dd/MM}",
                $"Você {label} e ganhou {amount} joias.", now).WithReward(amount, Currency.Jewel), cancellationToken);
            paid++;
        }

        tournament.MarkPaid(now);
        return paid;
    }

    public static int RatingOf(IReadOnlyDictionary<Guid, IReadOnlyDictionary<GameMode, int>> ratings, Guid userId, GameMode mode) =>
        ratings.TryGetValue(userId, out var byMode) && byMode.TryGetValue(mode, out var rating) ? rating : EloCalculator.InitialRating;

    private sealed class TickCounters
    {
        public int Created { get; set; }
        public int Started { get; set; }
        public int Cancelled { get; set; }
        public int Resolved { get; set; }
        public int Paid { get; set; }
    }
}
