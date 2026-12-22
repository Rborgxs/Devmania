using System.Collections.Concurrent;
using DevMania.Domain.Enums;

namespace DevMania.Application.Features.Duels;

// GuildId preenchido: desafio entre membros da guilda; nulo: entre amigos.
public sealed record FriendlyDuelChallenge(Guid Id, Guid? GuildId, Guid FromUserId, Guid ToUserId, GameMode Mode, DateTime ExpiresAt);

// Desafios de duelo amistoso, em memória: valem 2 minutos. Cada jogador tem um desafio enviado por vez.
public sealed class FriendlyDuelBoard
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(2);
    private readonly ConcurrentDictionary<Guid, FriendlyDuelChallenge> challenges = new();

    public FriendlyDuelChallenge Add(Guid? guildId, Guid from, Guid to, GameMode mode, DateTime nowUtc)
    {
        Prune(nowUtc);
        foreach (var old in challenges.Values.Where(c => c.FromUserId == from))
        {
            challenges.TryRemove(old.Id, out _);
        }

        var challenge = new FriendlyDuelChallenge(Guid.NewGuid(), guildId, from, to, mode, nowUtc + Lifetime);
        challenges[challenge.Id] = challenge;
        return challenge;
    }

    public IReadOnlyList<FriendlyDuelChallenge> ForGuild(Guid guildId, DateTime nowUtc)
    {
        Prune(nowUtc);
        return challenges.Values.Where(c => c.GuildId == guildId).OrderBy(c => c.ExpiresAt).ToList();
    }

    public FriendlyDuelChallenge? Find(Guid challengeId, DateTime nowUtc)
    {
        Prune(nowUtc);
        return challenges.GetValueOrDefault(challengeId);
    }

    public FriendlyDuelChallenge? Take(Guid challengeId, DateTime nowUtc)
    {
        Prune(nowUtc);
        return challenges.TryRemove(challengeId, out var challenge) ? challenge : null;
    }

    private void Prune(DateTime nowUtc)
    {
        foreach (var expired in challenges.Values.Where(c => c.ExpiresAt <= nowUtc))
        {
            challenges.TryRemove(expired.Id, out _);
        }
    }
}
