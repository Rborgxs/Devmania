using System.Text.Json;
using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Features.Shop;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Leagues;
using DevMania.Application.Features.Social;
using DevMania.Domain.Duels;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Application.Features.Duels;

public sealed class DuelPersistence(
    IPlayerRepository players,
    IMasterRepository masters,
    IMatchRepository matches,
    IDuelProblemRepository problems,
    IRecentChallengeRepository recent,
    IPlayerReportRepository reports,
    ISubmissionRepository submissions,
    ILedgerRepository ledger,
    LeagueService leagueService,
    StreakService streaks,
    IUnitOfWork unitOfWork,
    IEnumerable<IMatchFinishedListener> listeners,
    IShopRepository shop)
{
    public const string BotName = "Sombra de Treino";
    public const string BotAvatar = "assets/characters/rei_hello.png";

    public async Task<(DuelParticipant Participant, DuelPlayerInfo Info)> LoadParticipantAsync(Guid userId, GameMode mode, CancellationToken cancellationToken)
    {
        var profile = await players.GetProfileAsync(userId, cancellationToken)
            ?? throw AppException.NotFound("player_not_found", "Jogador não encontrado.");
        var ratings = await players.GetRatingsAsync(userId, cancellationToken);
        var rating = ratings.FirstOrDefault(r => r.Mode == mode)?.Rating ?? EloCalculator.InitialRating;
        var master = profile.MasterId is { } masterId ? await masters.GetAsync(masterId, cancellationToken) : null;
        var league = await players.GetLeagueAsync(userId, cancellationToken);
        var skin = await EquippedSkin.ResolveAsync(shop, userId, cancellationToken);
        int? visible = league?.League is { } current && LeagueRules.IsRatingVisible(current) ? rating : null;

        return (new DuelParticipant(userId, profile.DisplayName, rating),
            new DuelPlayerInfo(profile.DisplayName, master?.ImageUrl, skin, league?.League, league?.Division, visible));
    }

    public static (DuelParticipant Participant, DuelPlayerInfo Info) Bot() =>
        (new DuelParticipant(Guid.Empty, BotName, EloCalculator.InitialRating, IsBot: true), new DuelPlayerInfo(BotName, BotAvatar, BotSkin));

    // O bot não tem skin: as telas mostram uma silhueta.
    public const string BotSkin = "silhueta";

    public Task<PlayerLeague?> GetLeagueAsync(Guid userId, CancellationToken cancellationToken) =>
        players.GetLeagueAsync(userId, cancellationToken);

    public Task<IReadOnlyList<int>> GetRecentAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken) =>
        GetRecentAsync(userIds, GameMode.Fit, cancellationToken);

    public Task<IReadOnlyList<int>> GetRecentAsync(IEnumerable<Guid> userIds, GameMode mode, CancellationToken cancellationToken) =>
        recent.GetRecentProblemIdsAsync(userIds, DuelRules.RecentChallengesKept, cancellationToken, mode);

    public Task<IReadOnlyList<DuelProblemCandidate>> GetCandidatesAsync(Difficulty difficulty, CancellationToken cancellationToken) =>
        problems.GetRankedCandidatesAsync(difficulty, cancellationToken);

    public Task<DuelProblem?> GetProblemAsync(int id, CancellationToken cancellationToken) =>
        problems.GetWithTestsAsync(id, cancellationToken);

    public Task<IReadOnlyList<PlacementChallenge>> GetPlacementChallengesAsync(CancellationToken cancellationToken) =>
        problems.GetPlacementChallengesAsync(cancellationToken);

    public Task<Match?> GetMatchAsync(Guid matchId, CancellationToken cancellationToken) =>
        matches.GetAsync(matchId, cancellationToken);

    public Task<IReadOnlyList<Match>> GetInProgressAsync(CancellationToken cancellationToken) =>
        matches.GetInProgressAsync(cancellationToken);

    public async Task CreateMatchAsync(DuelMatch match, GameMode mode, string backgroundId, IReadOnlyList<DuelParticipant> participants,
        DateTime now, CancellationToken cancellationToken)
    {
        var entity = new Match(match.Id, mode, match.Kind, match.League, backgroundId, now);
        var seat = 1;
        foreach (var participant in participants.Where(p => !p.IsBot))
        {
            entity.Players.Add(new MatchPlayer(match.Id, participant.UserId, seat++, participant.Rating));
        }

        matches.Add(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public Task RecordRoundStartedAsync(Guid matchId, RoundStarted started, CancellationToken cancellationToken) =>
        RecordRoundStartedAsync(matchId, GameMode.Fit, started, cancellationToken);

    public async Task RecordRoundStartedAsync(Guid matchId, GameMode mode, RoundStarted started, CancellationToken cancellationToken)
    {
        var match = await matches.GetAsync(matchId, cancellationToken);
        if (match is null) return;

        var round = match.Rounds.FirstOrDefault(r => r.Number == started.Round);
        if (round is null)
        {
            match.Rounds.Add(new MatchRound(matchId, started.Round, mode, started.ProblemId, started.Difficulty, started.StartedAt));
        }
        else
        {
            round.ChangeProblem(mode, started.ProblemId, started.StartedAt);
        }

        match.AdvanceTo(started.Round);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task RecordRoundEndedAsync(DuelMatch live, int round, Guid? winnerId, DateTime now, CancellationToken cancellationToken)
    {
        var match = await matches.GetAsync(live.Id, cancellationToken);
        if (match is null) return;

        match.Rounds.FirstOrDefault(r => r.Number == round)?.Close(winnerId, now);
        foreach (var player in match.Players)
        {
            player.UpdateProgress(live.RoundsWon(player.UserId), live.SkipsUsed(player.UserId));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task RecordSubmissionAsync(Guid userId, Guid matchId, string code, int passed, int total, ErrorType error, long durationMs,
        DateTime now, CancellationToken cancellationToken)
    {
        submissions.Add(new Submission(Guid.NewGuid(), userId, null, SubmissionKind.Duel, code, ProgrammingLanguage.JavaScript,
            passed, total, error, durationMs, now, matchId));
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task AddReportAsync(PlayerReport report, CancellationToken cancellationToken)
    {
        reports.Add(report);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public static string ChatLogJson(IEnumerable<ChatMessageDto> chat) =>
        JsonSerializer.Serialize(chat, ChatJson);

    // Acentos legíveis na evidência guardada no banco (o texto nunca é inserido em HTML pelo servidor).
    private static readonly JsonSerializerOptions ChatJson =
        new(JsonSerializerDefaults.Web) { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public async Task<IReadOnlyDictionary<Guid, MatchRewardDto>> FinalizeAsync(LiveMatch live, DuelOutcome outcome, DateTime now,
        CancellationToken cancellationToken)
    {
        var duel = live.Match;
        if (duel.Kind == MatchKind.Ranked)
        {
            // A semana é criada fora da transação: duas partidas terminando juntas não brigam por ela.
            await leagueService.EnsureCurrentWeekAsync(now, cancellationToken);
        }

        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var match = await matches.GetAsync(duel.Id, ct)
                ?? throw new InvalidOperationException($"Partida {duel.Id} não encontrada para fechar.");

            var rewards = duel.Kind switch
            {
                MatchKind.Placement => await FinalizePlacementAsync(match, outcome, ct),
                MatchKind.Ranked => await FinalizeRankedAsync(match, duel, outcome, now, ct),
                _ => await FinalizeUnrankedAsync(match, duel, outcome, ct)
            };

            foreach (var listener in listeners)
            {
                await listener.MatchFinishedAsync(match, outcome.WinnerId, now, ct);
            }

            foreach (var player in match.Players)
            {
                await recent.RecordAsync(player.UserId, live.UsedProblemIds, now, DuelRules.RecentChallengesKept, ct, live.Mode);
            }

            match.Finish(outcome.Reason, outcome.WinnerId, now);
            await unitOfWork.SaveChangesAsync(ct);
            return rewards;
        }, cancellationToken);
    }

    private async Task<IReadOnlyDictionary<Guid, MatchRewardDto>> FinalizeRankedAsync(Match match, DuelMatch duel, DuelOutcome outcome,
        DateTime now, CancellationToken cancellationToken)
    {
        var rewards = new Dictionary<Guid, MatchRewardDto>();

        if (outcome.Reason == MatchEndReason.Annulled || outcome.WinnerId is null || outcome.LoserId is null)
        {
            foreach (var player in match.Players)
            {
                player.UpdateProgress(duel.RoundsWon(player.UserId), duel.SkipsUsed(player.UserId));
                player.Close(false, null, 0);
                var profile = await players.GetProfileAsync(player.UserId, cancellationToken);
                rewards[player.UserId] = new MatchRewardDto(match.Id, DuelResult.Annulled, outcome.Reason, outcome.Score, 0,
                    profile?.GoldBalance ?? 0, false, null, null, null, null);
            }

            return rewards;
        }

        var (winnerOutcome, loserOutcome) = outcome.Reason == MatchEndReason.RoundsWon
            ? DuelRules.RegularOutcome()
            : DuelRules.ForfeitOutcome(outcome.EndedInRound);

        var ratingsBefore = match.Players.ToDictionary(p => p.UserId, p => p.RatingBefore);
        var deltas = new Dictionary<Guid, int?>();

        foreach (var player in match.Players)
        {
            var isWinner = player.UserId == outcome.WinnerId;
            var result = isWinner ? winnerOutcome : loserOutcome;
            var opponentRating = ratingsBefore.Single(r => r.Key != player.UserId).Value;

            var profile = await players.GetProfileAsync(player.UserId, cancellationToken)
                ?? throw new InvalidOperationException($"Perfil {player.UserId} não encontrado.");
            var ratings = await players.GetRatingsAsync(player.UserId, cancellationToken);
            var rating = ratings.Single(r => r.Mode == match.Mode);

            int? delta = result.AffectsRating ? rating.ApplyRankedResult(opponentRating, result.Won, now) : null;
            deltas[player.UserId] = delta;
            if (result.Gold > 0)
            {
                ledger.Add(profile.Post(Currency.Gold, result.Gold, LedgerReason.DuelReward, "Match", match.Id.ToString(), now));
            }

            // Desistência na 1ª rodada não conta para a semana nem para a ofensiva.
            var opponentId = match.Players.Single(p => p.UserId != player.UserId).UserId;
            var weekly = result.AffectsRating
                ? await leagueService.RecordRankedMatchAsync(player.UserId, match.Mode, result.Won, duel.RoundsWon(player.UserId),
                    duel.RoundsWon(opponentId), now, cancellationToken)
                : WeeklyMatchResult.None;
            if (result.AffectsRating)
            {
                await streaks.RecordActivityAsync(player.UserId, cancellationToken);
            }

            var forfeited = !isWinner && outcome.Reason is MatchEndReason.Forfeit or MatchEndReason.Disconnected;
            player.UpdateProgress(duel.RoundsWon(player.UserId), duel.SkipsUsed(player.UserId));
            player.Close(forfeited, delta, result.Gold, weekly.Bits);

            var league = await players.GetLeagueAsync(player.UserId, cancellationToken);
            var visible = league?.League is { } current && LeagueRules.IsRatingVisible(current);

            rewards[player.UserId] = new MatchRewardDto(match.Id, isWinner ? DuelResult.Victory : DuelResult.Defeat, outcome.Reason,
                outcome.Score, result.Gold, profile.GoldBalance, visible,
                visible ? player.RatingBefore : null, visible ? rating.Rating : null, visible ? delta : null, null,
                weekly.Bits, weekly.Counted);
        }

        // Cada um vê também o selo do oponente, com a mesma regra de visibilidade que o próprio.
        foreach (var (userId, reward) in rewards.ToList())
        {
            var opponentId = match.Players.Single(p => p.UserId != userId).UserId;
            rewards[userId] = reward with
            {
                OpponentId = opponentId,
                OpponentRatingDelta = reward.RatingVisible ? deltas.GetValueOrDefault(opponentId) : null
            };
        }

        return rewards;
    }

    // Guilda e torneio: vencedor e perdedor, sem ouro, rating, bits nem ofensiva.
    private async Task<IReadOnlyDictionary<Guid, MatchRewardDto>> FinalizeUnrankedAsync(Match match, DuelMatch duel, DuelOutcome outcome,
        CancellationToken cancellationToken)
    {
        var rewards = new Dictionary<Guid, MatchRewardDto>();
        foreach (var player in match.Players)
        {
            var annulled = outcome.Reason == MatchEndReason.Annulled || outcome.WinnerId is null;
            var isWinner = player.UserId == outcome.WinnerId;
            var forfeited = !annulled && !isWinner && outcome.Reason is MatchEndReason.Forfeit or MatchEndReason.Disconnected;
            player.UpdateProgress(duel.RoundsWon(player.UserId), duel.SkipsUsed(player.UserId));
            player.Close(forfeited, null, 0);

            var profile = await players.GetProfileAsync(player.UserId, cancellationToken);
            var result = annulled ? DuelResult.Annulled : isWinner ? DuelResult.Victory : DuelResult.Defeat;
            rewards[player.UserId] = new MatchRewardDto(match.Id, result, outcome.Reason, outcome.Score, 0, profile?.GoldBalance ?? 0,
                false, null, null, null, null);
        }

        return rewards;
    }

    private async Task<IReadOnlyDictionary<Guid, MatchRewardDto>> FinalizePlacementAsync(Match match, DuelOutcome outcome, CancellationToken cancellationToken)
    {
        var player = match.Players.Single();
        var points = PlacementMapper.TotalPoints(outcome.SolvedDifficulties);
        var league = await players.GetLeagueAsync(player.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Liga do jogador {player.UserId} não encontrada.");

        if (!league.PlacementDone)
        {
            league.CompletePlacement(points);
        }

        player.UpdateProgress(outcome.SolvedDifficulties.Count, 0);
        player.Close(false, null, 0);
        var profile = await players.GetProfileAsync(player.UserId, cancellationToken);

        var placement = new PlacementResultDto(points, league.League!.Value, league.Division!.Value, outcome.SolvedDifficulties);
        return new Dictionary<Guid, MatchRewardDto>
        {
            [player.UserId] = new(match.Id, DuelResult.PlacementCompleted, outcome.Reason, outcome.Score, 0, profile?.GoldBalance ?? 0,
                false, null, null, null, placement)
        };
    }
}
