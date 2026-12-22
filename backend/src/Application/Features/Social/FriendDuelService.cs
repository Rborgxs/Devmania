using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Duels;
using DevMania.Domain.Enums;

namespace DevMania.Application.Features.Social;

// Desafio amistoso entre amigos aceitos: as mesmas regras do duelo de guilda (FriendlyDuelService), avisos para cada jogador.
public sealed class FriendDuelService(
    ISocialRepository social,
    IPlayerRepository players,
    FriendlyDuelService friendly,
    IGuildNotifier notifier)
{
    public const string ChallengedEvent = "DuelChallenged";
    public const string StartedEvent = "DuelStarted";
    public const string DeclinedEvent = "DuelDeclined";

    public async Task<FriendDuelChallengeDto> ChallengeAsync(Guid userId, Guid friendId, GameMode mode, CancellationToken cancellationToken)
    {
        await EnsureFriendsAsync(userId, friendId, cancellationToken);
        var challenge = await friendly.CreateAsync(null, userId, friendId, mode, cancellationToken);
        var dto = await ToDtoAsync(challenge, cancellationToken);
        await notifier.ToPlayerAsync(friendId, ChallengedEvent, dto);
        return dto;
    }

    public async Task<FriendDuelStartedDto> AcceptAsync(Guid userId, Guid challengeId, CancellationToken cancellationToken)
    {
        var (challenge, matchId) = await friendly.AcceptAsync(userId, challengeId, cancellationToken);
        var started = new FriendDuelStartedDto(challenge.Id, matchId);
        await notifier.ToPlayerAsync(challenge.FromUserId, StartedEvent, started);
        return started;
    }

    public async Task DeclineAsync(Guid userId, Guid challengeId, CancellationToken cancellationToken)
    {
        var challenge = friendly.Decline(userId, challengeId);
        var other = challenge.FromUserId == userId ? challenge.ToUserId : challenge.FromUserId;
        await notifier.ToPlayerAsync(other, DeclinedEvent, new FriendDuelDeclinedDto(challenge.Id, userId));
    }

    private async Task EnsureFriendsAsync(Guid userId, Guid friendId, CancellationToken cancellationToken)
    {
        var friendship = await social.FindFriendshipAsync(userId, friendId, cancellationToken);
        if (friendship?.Status != FriendshipStatus.Accepted)
        {
            throw AppException.Forbidden("not_friends", "Vocês precisam ser amigos para duelar.");
        }
    }

    private async Task<FriendDuelChallengeDto> ToDtoAsync(FriendlyDuelChallenge c, CancellationToken cancellationToken)
    {
        var cards = await players.GetCardsAsync([c.FromUserId, c.ToUserId], cancellationToken);
        return new FriendDuelChallengeDto(c.Id, c.FromUserId, cards.GetValueOrDefault(c.FromUserId)?.DisplayName ?? "Jogador",
            c.ToUserId, cards.GetValueOrDefault(c.ToUserId)?.DisplayName ?? "Jogador", c.Mode, c.ExpiresAt);
    }
}
