using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Duels;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;
using DevMania.Domain.Tournaments;
using Microsoft.Extensions.Logging;

namespace DevMania.Application.Features.Tournaments;

// Card do torneio na Arena: inscrição, chave e o botão Pronto. Fica na Api porque cria o duelo ao vivo.
public sealed class TournamentService(
    ITournamentRepository tournaments,
    IPlayerRepository players,
    IUnitOfWork unitOfWork,
    TournamentScheduler scheduler,
    DuelCoordinator coordinator,
    MatchRegistry registry,
    GameCalendar calendar,
    ILogger<TournamentService> logger)
{
    private const int MaxAttempts = 3;

    // Mostra o torneio que já começou (até uma semana depois) e o próximo com inscrições abertas.
    private const int LiveDaysShown = 9;

    public async Task<TournamentBoardDto> GetBoardAsync(Guid userId, CancellationToken cancellationToken)
    {
        var (current, _) = await scheduler.EnsureCurrentAsync(cancellationToken);
        var live = await tournaments.GetLatestStartedAsync(calendar.Today.AddDays(-LiveDaysShown), cancellationToken);
        var upcoming = current.Status == TournamentStatus.Open ? current : null;
        var league = (await players.GetLeagueAsync(userId, cancellationToken))?.League;
        var season = SeasonRules.For(calendar.Today);

        return new TournamentBoardDto(
            new SeasonDto(season.Key, season.Theme, season.Description, season.Mode),
            live is null ? null : await ToDtoAsync(live, userId, league, cancellationToken),
            upcoming is null ? null : await ToDtoAsync(upcoming, userId, league, cancellationToken),
            TournamentRules.FirstPrize, TournamentRules.SecondPrize, TournamentRules.SemifinalPrize);
    }

    public async Task<TournamentBoardDto> RegisterAsync(Guid userId, Guid tournamentId, CancellationToken cancellationToken)
    {
        await RetryAsync(async () =>
        {
            var tournament = await RequireAsync(tournamentId, cancellationToken);
            if (await tournaments.GetEntryAsync(tournamentId, userId, cancellationToken) is not null)
            {
                throw AppException.Conflict("already_registered", "Você já está inscrito neste torneio.");
            }

            var league = (await players.GetLeagueAsync(userId, cancellationToken))?.League;
            if (BlockedReason(league, tournament.Mode) is { } reason)
            {
                throw AppException.Conflict("tournament_locked", reason);
            }

            tournament.AddEntry(calendar.UtcNow);
            tournaments.Add(new TournamentEntry(tournamentId, userId, calendar.UtcNow));
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (UniqueConstraintViolationException)
            {
                unitOfWork.ClearTracking();
                throw AppException.Conflict("already_registered", "Você já está inscrito neste torneio.");
            }
        });

        return await GetBoardAsync(userId, cancellationToken);
    }

    public async Task<TournamentBoardDto> UnregisterAsync(Guid userId, Guid tournamentId, CancellationToken cancellationToken)
    {
        await RetryAsync(async () =>
        {
            var tournament = await RequireAsync(tournamentId, cancellationToken);
            var entry = await tournaments.GetEntryAsync(tournamentId, userId, cancellationToken)
                ?? throw AppException.NotFound("not_registered", "Você não está inscrito neste torneio.");

            tournament.RemoveEntry(calendar.UtcNow);
            tournaments.Remove(entry);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        });

        return await GetBoardAsync(userId, cancellationToken);
    }

    // Só quem fez o par ficar pronto cria o duelo: o Version da partida da chave decide entre dois cliques ao mesmo tempo.
    public async Task<TournamentReadyDto> ReadyAsync(Guid userId, Guid tournamentMatchId, CancellationToken cancellationToken)
    {
        TournamentMatch? match = null;
        Tournament? tournament = null;
        var createsDuel = false;

        await RetryAsync(async () =>
        {
            match = await tournaments.GetMatchAsync(tournamentMatchId, cancellationToken)
                ?? throw AppException.NotFound("tournament_match_not_found", "Partida do torneio não encontrada.");
            tournament = await RequireAsync(match.TournamentId, cancellationToken);
            if (tournament.Status != TournamentStatus.Running)
            {
                throw AppException.Conflict("tournament_not_running", "O torneio não está em andamento.");
            }

            if (!match.Has(userId))
            {
                throw AppException.Forbidden("tournament_not_player", "Você não joga esta partida.");
            }

            // Clique repetido com o duelo já criado: devolve o duelo em vez de erro.
            if (match.MatchId is not null && !match.IsResolved)
            {
                createsDuel = false;
                return;
            }

            var wasReady = match.BothReady;
            match.MarkReady(userId, calendar.UtcNow, tournament.Window(match.Round));
            await unitOfWork.SaveChangesAsync(cancellationToken);
            createsDuel = !wasReady && match.BothReady && match.MatchId is null;
        });

        if (!createsDuel)
        {
            return new TournamentReadyDto(tournamentMatchId, match!.BothReady, match.MatchId);
        }

        var playerA = match!.PlayerAId!.Value;
        var playerB = match.PlayerBId!.Value;
        Guid duelId;
        try
        {
            if (registry.ActiveMatchOf(playerA) is not null || registry.ActiveMatchOf(playerB) is not null)
            {
                throw AppException.Conflict("in_match", "Um dos dois já está numa partida. Cliquem Pronto de novo quando ela acabar.");
            }

            duelId = await coordinator.CreateUnrankedMatchAsync(playerA, playerB, tournament!.Mode, MatchKind.Tournament, cancellationToken);
        }
        catch
        {
            await RetryAsync(async () =>
            {
                var again = await tournaments.GetMatchAsync(tournamentMatchId, cancellationToken);
                again?.ClearReady();
                await unitOfWork.SaveChangesAsync(cancellationToken);
            });
            throw;
        }

        await RetryAsync(async () =>
        {
            var again = await tournaments.GetMatchAsync(tournamentMatchId, cancellationToken)
                ?? throw new InvalidOperationException($"Partida do torneio {tournamentMatchId} sumiu.");
            again.AttachMatch(duelId);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        });

        logger.LogInformation("Torneio {TournamentId}: duelo {MatchId} criado para a partida {TournamentMatchId}",
            match.TournamentId, duelId, tournamentMatchId);
        return new TournamentReadyDto(tournamentMatchId, true, duelId);
    }

    public static string? BlockedReason(League? league, GameMode mode)
    {
        if (league is not { } current || !LeagueRules.CanJoinTournaments(current))
        {
            return "Torneios são a partir da liga Safira.";
        }

        return TournamentRules.CanJoin(current, mode) ? null : $"O modo {mode} deste mês ainda não está liberado na sua liga.";
    }

    private async Task<TournamentDto> ToDtoAsync(Tournament tournament, Guid userId, League? league, CancellationToken cancellationToken)
    {
        var entries = await tournaments.GetEntriesAsync(tournament.Id, cancellationToken);
        var matches = tournament.Status == TournamentStatus.Open ? [] : await tournaments.GetMatchesAsync(tournament.Id, cancellationToken);
        var prizes = await tournaments.GetPrizesAsync(tournament.Id, cancellationToken);
        var ids = entries.Select(e => e.UserId).Concat(prizes.Select(p => p.UserId)).Distinct().ToList();
        var cards = await players.GetCardsAsync(ids, cancellationToken);
        var bySeat = entries.ToDictionary(e => e.UserId);
        var now = calendar.UtcNow;

        TournamentPlayerDto? Player(Guid? id) => id is { } value
            ? new TournamentPlayerDto(value, cards.GetValueOrDefault(value)?.DisplayName ?? "Jogador",
                bySeat.GetValueOrDefault(value)?.Seed, bySeat.GetValueOrDefault(value)?.Rating)
            : null;

        var registered = bySeat.ContainsKey(userId);
        var blocked = !tournament.AcceptsEntries(now)
            ? "As inscrições estão fechadas."
            : registered ? null
            : tournament.EntryCount >= TournamentRules.Capacity ? $"O torneio já tem {TournamentRules.Capacity} inscritos."
            : BlockedReason(league, tournament.Mode);

        var rounds = Enumerable.Range(1, TournamentRules.Rounds).Select(r =>
        {
            var window = tournament.Window(r);
            return new TournamentRoundDto(r, RoundName(r), window.StartsAt, window.ReadyDeadline, window.EndsAt);
        }).ToList();

        return new TournamentDto(
            tournament.Id,
            tournament.FridayDate,
            tournament.Mode,
            tournament.SeasonKey,
            tournament.Status,
            tournament.RegistrationClosesAt,
            entries.Count,
            TournamentRules.Capacity,
            rounds,
            entries.OrderBy(e => e.Seed ?? int.MaxValue).ThenBy(e => e.RegisteredAt).Select(e => Player(e.UserId)!).ToList(),
            matches.OrderBy(m => m.Round).ThenBy(m => m.Slot).Select(m => new TournamentMatchDto(m.Id, m.Round, m.Slot,
                Player(m.PlayerAId), Player(m.PlayerBId), m.ReadyA, m.ReadyB, m.MatchId, m.WinnerId, m.Result, m.Rematch,
                m.ReadyDeadline(tournament.Window(m.Round)))).ToList(),
            prizes.OrderBy(p => p.Place).Select(p => new TournamentPrizeDto(p.UserId,
                cards.GetValueOrDefault(p.UserId)?.DisplayName ?? "Jogador", p.Place, p.Amount)).ToList(),
            registered,
            blocked is null && !registered,
            registered ? null : blocked,
            matches.FirstOrDefault(m => m.Has(userId) && !m.IsResolved && m.MatchId is not null)?.MatchId);
    }

    private static string RoundName(int round) => round switch
    {
        1 => "Quartas",
        2 => "Semifinal",
        _ => "Final"
    };

    private async Task<Tournament> RequireAsync(Guid tournamentId, CancellationToken cancellationToken) =>
        await tournaments.GetAsync(tournamentId, cancellationToken)
        ?? throw AppException.NotFound("tournament_not_found", "Torneio não encontrado.");

    private async Task RetryAsync(Func<Task> operation)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await operation();
                return;
            }
            catch (ConcurrencyConflictException) when (attempt < MaxAttempts)
            {
                unitOfWork.ClearTracking();
            }
        }
    }
}
