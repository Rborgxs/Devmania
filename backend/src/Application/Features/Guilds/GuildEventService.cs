using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Guilds;
using Microsoft.Extensions.Logging;

namespace DevMania.Application.Features.Guilds;

// A semana da guilda é a mesma da liga (domingo 0h a domingo 0h, São Paulo): um chefe e um desafio do clã por semana.
public sealed class GuildEventService(
    IGuildRepository guilds,
    IPlayerRepository players,
    ILedgerRepository ledger,
    ISocialRepository social,
    IUnitOfWork unitOfWork,
    GameCalendar calendar,
    ILogger<GuildEventService> logger)
{
    public const int TopDamage = 5;

    public async Task<WorldEvent> EnsureCurrentEventAsync(CancellationToken cancellationToken)
    {
        var (startsAt, endsAt) = GameCalendar.WeekBoundsUtc(calendar.UtcNow);
        if (await guilds.GetEventStartingAsync(startsAt, cancellationToken) is { } existing)
        {
            return existing;
        }

        var boss = GuildRules.BossFor(calendar.GameDate(startsAt));
        var created = new WorldEvent(boss.Name, boss.Enemy, boss.Description, GuildRules.HpPerMember, startsAt, endsAt);
        guilds.Add(created);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return created;
        }
        catch (UniqueConstraintViolationException)
        {
            unitOfWork.ClearTracking();
            return await guilds.GetEventStartingAsync(startsAt, cancellationToken)
                ?? throw new InvalidOperationException("Evento da semana não encontrado após conflito.");
        }
    }

    // Paga o chefe derrotado e o desafio batido das semanas que terminaram. Idempotente: cada pagamento tem chave própria.
    public async Task<int> CloseEndedAsync(CancellationToken cancellationToken)
    {
        var now = calendar.UtcNow;
        var ended = await guilds.GetEndedOpenEventsAsync(now, cancellationToken);
        var paid = 0;
        foreach (var worldEvent in ended)
        {
            foreach (var guildId in await guilds.GetActiveGuildIdsAsync(worldEvent.StartsAt, worldEvent.EndsAt, cancellationToken))
            {
                paid += await unitOfWork.ExecuteInTransactionAsync(ct => PayGuildAsync(guildId, worldEvent, now, ct), cancellationToken);
            }

            var tracked = (await guilds.GetEndedOpenEventsAsync(now, cancellationToken)).Single(e => e.Id == worldEvent.Id);
            tracked.Close(now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Evento {EventId} ({Name}) fechado", worldEvent.Id, worldEvent.Name);
        }

        return paid;
    }

    public async Task<(GuildChallengeDto Challenge, GuildEventDto? Event, IReadOnlyDictionary<Guid, int> Contributions)> ProgressAsync(
        Guid guildId, Guid userId, int members, CancellationToken cancellationToken)
    {
        var (startsAt, endsAt) = GameCalendar.WeekBoundsUtc(calendar.UtcNow);
        var activities = await guilds.GetActivitiesAsync(guildId, startsAt, endsAt, cancellationToken);
        var contributions = activities.GroupBy(a => a.UserId).ToDictionary(g => g.Key, g => g.Count());

        var challenge = new GuildChallengeDto(startsAt, endsAt, GuildRules.ChallengeGoal(members), activities.Count,
            contributions.GetValueOrDefault(userId), GuildRules.ChallengeReward);

        var worldEvent = await EnsureCurrentEventAsync(cancellationToken);
        var hp = GuildRules.BossHp(worldEvent.HpPerMember, members);
        var damage = activities.Sum(a => a.Damage);
        var ranking = activities.GroupBy(a => a.UserId).Select(g => (UserId: g.Key, Damage: g.Sum(a => a.Damage)))
            .Where(r => r.Damage > 0).OrderByDescending(r => r.Damage).Take(TopDamage).ToList();
        var names = await players.GetCardsAsync(ranking.Select(r => r.UserId), cancellationToken);
        var top = ranking.Select(r => new GuildDamageDto(r.UserId, names.GetValueOrDefault(r.UserId)?.DisplayName ?? "Jogador", r.Damage)).ToList();
        var eventDto = new GuildEventDto(worldEvent.Id, worldEvent.Name, worldEvent.Enemy, worldEvent.Description, hp, Math.Min(damage, hp),
            activities.Where(a => a.UserId == userId).Sum(a => a.Damage), worldEvent.StartsAt, worldEvent.EndsAt, damage >= hp,
            GuildRules.EventReward, top);

        return (challenge, eventDto, contributions);
    }

    private async Task<int> PayGuildAsync(Guid guildId, WorldEvent worldEvent, DateTime now, CancellationToken cancellationToken)
    {
        var guild = await guilds.GetAsync(guildId, cancellationToken);
        if (guild is null)
        {
            return 0;
        }

        var members = await guilds.CountMembersAsync(guildId, cancellationToken);
        var activities = await guilds.GetActivitiesAsync(guildId, worldEvent.StartsAt, worldEvent.EndsAt, cancellationToken);
        var participants = activities.Select(a => a.UserId).Distinct().ToList();
        var period = calendar.GameDate(worldEvent.StartsAt).ToString("yyyy-MM-dd");
        var paid = 0;

        if (activities.Sum(a => a.Damage) >= GuildRules.BossHp(worldEvent.HpPerMember, members))
        {
            paid += await PayAsync(participants, guildId, GuildRewardKind.Event, $"evento:{worldEvent.Id}", GuildRules.EventReward,
                $"{guild.Name} derrotou {worldEvent.Name}", now, cancellationToken);
        }

        if (activities.Count >= GuildRules.ChallengeGoal(members))
        {
            paid += await PayAsync(participants, guildId, GuildRewardKind.Challenge, $"desafio:{period}", GuildRules.ChallengeReward,
                $"{guild.Name} bateu o desafio do clã", now, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return paid;
    }

    private async Task<int> PayAsync(IEnumerable<Guid> userIds, Guid guildId, GuildRewardKind kind, string periodKey, int gold, string title,
        DateTime now, CancellationToken cancellationToken)
    {
        var paid = 0;
        foreach (var userId in userIds)
        {
            if (await guilds.RewardPaidAsync(userId, kind, periodKey, cancellationToken))
            {
                continue;
            }

            var profile = await players.GetProfileAsync(userId, cancellationToken);
            if (profile is null)
            {
                continue;
            }

            ledger.Add(profile.Post(Currency.Gold, gold, LedgerReason.GuildReward, "Guild", periodKey, now));
            guilds.Add(new GuildReward(userId, kind, periodKey, guildId, gold, now));
            social.Add(InboxMessage.Create(userId, InboxKind.GuildReward, title, $"Você participou e ganhou {gold} de ouro.", now).WithReward(gold, Currency.Gold));
            paid++;
        }

        return paid;
    }
}
