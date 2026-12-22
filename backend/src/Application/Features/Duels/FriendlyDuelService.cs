using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Application.Features.Duels;

// Regras comuns do duelo amistoso (guilda e amigos): modo liberado para os dois, os dois livres,
// convite de 2 minutos e partida Friendly (sem rating, bits nem ouro).
public sealed class FriendlyDuelService(
    IPlayerRepository players,
    MatchRegistry registry,
    FriendlyDuelBoard board,
    DuelCoordinator coordinator,
    GameCalendar calendar)
{
    public FriendlyDuelBoard Board => board;

    public async Task<FriendlyDuelChallenge> CreateAsync(Guid? guildId, Guid fromUserId, Guid toUserId, GameMode mode,
        CancellationToken cancellationToken)
    {
        if (fromUserId == toUserId)
        {
            throw AppException.Validation("same_player", "Escolha outro jogador.");
        }

        await EnsureModeAsync(fromUserId, mode, cancellationToken);
        await EnsureModeAsync(toUserId, mode, cancellationToken);
        EnsureFree(fromUserId);
        EnsureFree(toUserId);
        return board.Add(guildId, fromUserId, toUserId, mode, calendar.UtcNow);
    }

    public async Task<(FriendlyDuelChallenge Challenge, Guid MatchId)> AcceptAsync(Guid userId, Guid challengeId,
        CancellationToken cancellationToken)
    {
        var pending = board.Find(challengeId, calendar.UtcNow);
        if (pending is null || pending.ToUserId != userId)
        {
            throw AppException.NotFound("challenge_not_found", "O desafio expirou ou não é para você.");
        }

        EnsureFree(pending.FromUserId);
        EnsureFree(userId);
        var challenge = board.Take(challengeId, calendar.UtcNow)
            ?? throw AppException.NotFound("challenge_not_found", "O desafio expirou ou não é para você.");
        var matchId = await coordinator.CreateUnrankedMatchAsync(challenge.FromUserId, userId, challenge.Mode, MatchKind.Friendly,
            cancellationToken);
        return (challenge, matchId);
    }

    // Quem recebeu recusa; quem enviou cancela.
    public FriendlyDuelChallenge Decline(Guid userId, Guid challengeId)
    {
        var pending = board.Find(challengeId, calendar.UtcNow);
        if (pending is null || (pending.ToUserId != userId && pending.FromUserId != userId))
        {
            throw AppException.NotFound("challenge_not_found", "O desafio expirou.");
        }

        return board.Take(challengeId, calendar.UtcNow) ?? pending;
    }

    public async Task EnsureModeAsync(Guid userId, GameMode mode, CancellationToken cancellationToken)
    {
        var league = await players.GetLeagueAsync(userId, cancellationToken);
        if (league?.League is not { } current || !LeagueRules.UnlockedModes(current).Contains(mode))
        {
            throw AppException.Conflict("mode_locked", $"O modo {mode} ainda não está liberado para os dois.");
        }
    }

    public void EnsureFree(Guid userId)
    {
        if (registry.ActiveMatchOf(userId) is not null)
        {
            throw AppException.Conflict("in_match", "Um dos dois já está numa partida.");
        }
    }
}
