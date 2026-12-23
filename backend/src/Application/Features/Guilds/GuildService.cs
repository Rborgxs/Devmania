using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Duels;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Guilds;
using DevMania.Domain.Rules;
using DevMania.Application.Features.Shop;
using DevMania.Application.Features.Social;

namespace DevMania.Application.Features.Guilds;

// Guildas: criação, convites, cargos, desafio do clã, chefe da semana e duelos entre membros (sem rating).
public sealed class GuildService(
    IGuildRepository guilds,
    IPlayerRepository players,
    ILedgerRepository ledger,
    ISocialRepository social,
    IIdentityService identity,
    IUnitOfWork unitOfWork,
    GuildEventService events,
    FriendlyDuelService friendly,
    IGuildNotifier notifier,
    GameCalendar calendar,
    PresenceService? presence = null,
    IShopRepository? shop = null)
{
    public const string ChangedEvent = "GuildChanged";
    public const string DuelChallengedEvent = "DuelChallenged";
    public const string DuelStartedEvent = "DuelStarted";
    public const string DuelDeclinedEvent = "DuelDeclined";
    public const string PresenceEvent = "GuildPresence";
    public const string ProgressEvent = "GuildProgress";

    public async Task<MyGuildDto> GetMineAsync(Guid userId, CancellationToken cancellationToken)
    {
        var membership = await guilds.GetMembershipAsync(userId, cancellationToken);
        return new MyGuildDto(membership is null ? null : await DetailAsync(membership, cancellationToken), GuildRules.CreationCost);
    }

    public async Task<IReadOnlyList<GuildSummaryDto>> SearchAsync(string? query, CancellationToken cancellationToken)
    {
        var found = await guilds.SearchAsync(query, 30, cancellationToken);
        var memberIds = await guilds.GetMemberIdsAsync(found.Select(g => g.Id), cancellationToken);
        var leagues = await players.GetLeaguesAsync(memberIds.Values.SelectMany(ids => ids), cancellationToken);
        return found.Select(g => new GuildSummaryDto(g.Id, g.Name, g.Tag, g.Description, g.Members, GuildRules.MaxMembers,
            g.EmblemIcon, g.EmblemColor,
            GuildRules.AverageLeague(memberIds.GetValueOrDefault(g.Id, []).Select(id => leagues.GetValueOrDefault(id)?.League)))).ToList();
    }

    public async Task<IReadOnlyList<GuildInviteDto>> InvitesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var result = new List<GuildInviteDto>();
        foreach (var invite in await guilds.GetOpenInvitesForAsync(userId, cancellationToken))
        {
            if (await guilds.GetAsync(invite.GuildId, cancellationToken) is not { } guild) continue;
            result.Add(new GuildInviteDto(invite.Id, guild.Id, guild.Name, guild.Tag, guild.EmblemIcon, guild.EmblemColor,
                await guilds.CountMembersAsync(guild.Id, cancellationToken), GuildRules.MaxMembers,
                await NameOfAsync(invite.InvitedById, cancellationToken), invite.CreatedAt));
        }

        return result;
    }

    public async Task<GuildAvailabilityDto> AvailabilityAsync(string? name, string? tag, CancellationToken cancellationToken)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        var trimmedTag = tag?.Trim().ToUpperInvariant() ?? string.Empty;
        return new GuildAvailabilityDto(
            trimmedName.Length > 0 && await guilds.NameTakenAsync(trimmedName, cancellationToken),
            trimmedTag.Length > 0 && await guilds.TagTakenAsync(trimmedTag, cancellationToken));
    }

    public async Task<MyGuildDto> CreateAsync(Guid userId, CreateGuildRequest request, CancellationToken cancellationToken)
    {
        var now = calendar.UtcNow;
        var guild = Guild.Create(request.Name, request.Tag, request.Description, userId, now, request.EmblemIcon, request.EmblemColor);
        if (await guilds.NameOrTagTakenAsync(guild.Name, guild.Tag, cancellationToken))
        {
            throw AppException.Conflict("guild_taken", "Já existe uma guilda com esse nome ou essa tag.");
        }

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                if (await guilds.GetMembershipAsync(userId, ct) is not null)
                {
                    throw AppException.Conflict("already_in_guild", "Saia da sua guilda antes de criar outra.");
                }

                var profile = await players.GetProfileAsync(userId, ct)
                    ?? throw AppException.NotFound("player_not_found", "Jogador não encontrado.");
                ledger.Add(profile.Post(Currency.Gold, -GuildRules.CreationCost, LedgerReason.GuildCreation, "Guild", guild.Id.ToString(), now));
                guilds.Add(guild);
                guilds.Add(new GuildMember(guild.Id, userId, GuildRole.Leader, now));
                await unitOfWork.SaveChangesAsync(ct);
                return true;
            }, cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            unitOfWork.ClearTracking();
            throw AppException.Conflict("guild_taken", "Já existe uma guilda com esse nome ou essa tag.");
        }

        return await GetMineAsync(userId, cancellationToken);
    }

    public async Task InviteAsync(Guid userId, GuildInviteRequest request, CancellationToken cancellationToken)
    {
        var me = await RequireMembershipAsync(userId, cancellationToken);
        GuildRules.EnsureCanInvite(me.Role);
        GuildRules.EnsureRoom(await guilds.CountMembersAsync(me.GuildId, cancellationToken));

        var target = await identity.FindByUserNameAsync(request.UserName.Trim(), cancellationToken)
            ?? throw AppException.NotFound("player_not_found", "Nenhum jogador com esse nome de usuário.");
        if (await guilds.GetMembershipAsync(target.Id, cancellationToken) is not null)
        {
            throw AppException.Conflict("already_in_guild", "Esse jogador já está numa guilda.");
        }

        if (await guilds.HasOpenInviteAsync(me.GuildId, target.Id, cancellationToken))
        {
            throw AppException.Conflict("invite_pending", "Esse jogador já tem um convite desta guilda.");
        }

        var guild = await guilds.GetAsync(me.GuildId, cancellationToken) ?? throw GuildNotFound();
        var now = calendar.UtcNow;
        var invite = new GuildInvite(guild.Id, target.Id, userId, now);
        var sender = await NameOfAsync(userId, cancellationToken);
        guilds.Add(invite);
        await social.AddNoticeAsync(InboxMessage.Create(target.Id, InboxKind.GuildInvite, $"Convite para a guilda [{guild.Tag}] {guild.Name}",
            $"{sender} chamou você para a guilda {guild.Name}.", now, invite.Id), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<MyGuildDto> AnswerInviteAsync(Guid userId, Guid inviteId, bool accept, CancellationToken cancellationToken)
    {
        var invite = await guilds.GetInviteAsync(inviteId, cancellationToken);
        if (invite is null || invite.UserId != userId)
        {
            throw AppException.NotFound("invite_not_found", "Convite não encontrado.");
        }

        var now = calendar.UtcNow;
        invite.Answer(accept, now);
        foreach (var message in (await social.GetUnreadAsync(userId, cancellationToken)).Where(m => m.RefId == inviteId))
        {
            message.MarkRead(now);
        }

        if (accept)
        {
            if (await guilds.GetMembershipAsync(userId, cancellationToken) is not null)
            {
                throw AppException.Conflict("already_in_guild", "Saia da sua guilda antes de entrar em outra.");
            }

            if (await guilds.GetAsync(invite.GuildId, cancellationToken) is null)
            {
                throw GuildNotFound();
            }

            GuildRules.EnsureRoom(await guilds.CountMembersAsync(invite.GuildId, cancellationToken));
            guilds.Add(new GuildMember(invite.GuildId, userId, GuildRole.Member, now));
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            unitOfWork.ClearTracking();
            throw AppException.Conflict("already_in_guild", "Você já está numa guilda.");
        }

        if (accept)
        {
            await notifier.ToGuildAsync(invite.GuildId, ChangedEvent, new { invite.GuildId });
        }

        return await GetMineAsync(userId, cancellationToken);
    }

    // Entrar direto numa guilda com vaga (Procurar guildas → Entrar), sem precisar de convite.
    public async Task<MyGuildDto> JoinAsync(Guid userId, Guid guildId, CancellationToken cancellationToken)
    {
        if (await guilds.GetMembershipAsync(userId, cancellationToken) is not null)
        {
            throw AppException.Conflict("already_in_guild", "Saia da sua guilda antes de entrar em outra.");
        }

        if (await guilds.GetAsync(guildId, cancellationToken) is null)
        {
            throw GuildNotFound();
        }

        GuildRules.EnsureRoom(await guilds.CountMembersAsync(guildId, cancellationToken));
        var now = calendar.UtcNow;
        guilds.Add(new GuildMember(guildId, userId, GuildRole.Member, now));

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            unitOfWork.ClearTracking();
            throw AppException.Conflict("already_in_guild", "Você já está numa guilda.");
        }

        await notifier.ToGuildAsync(guildId, ChangedEvent, new { GuildId = guildId });
        return await GetMineAsync(userId, cancellationToken);
    }

    public async Task LeaveAsync(Guid userId, CancellationToken cancellationToken)
    {
        var me = await RequireMembershipAsync(userId, cancellationToken);
        var members = await guilds.GetMembersAsync(me.GuildId, cancellationToken);
        if (me.Role == GuildRole.Leader && members.Count > 1)
        {
            throw AppException.Conflict("leader_must_transfer", "Passe a liderança para outro membro antes de sair.");
        }

        if (members.Count == 1)
        {
            // O último a sair desfaz a guilda.
            guilds.Remove(await guilds.GetAsync(me.GuildId, cancellationToken) ?? throw GuildNotFound());
        }
        else
        {
            guilds.Remove(me);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notifier.ToGuildAsync(me.GuildId, ChangedEvent, new { me.GuildId });
    }

    public async Task<MyGuildDto> KickAsync(Guid userId, Guid targetId, CancellationToken cancellationToken)
    {
        var (me, target) = await PairAsync(userId, targetId, cancellationToken);
        GuildRules.EnsureCanKick(me.Role, target.Role);
        guilds.Remove(target);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notifier.ToGuildAsync(me.GuildId, ChangedEvent, new { me.GuildId });
        await notifier.ToPlayerAsync(targetId, ChangedEvent, new { me.GuildId });
        return await GetMineAsync(userId, cancellationToken);
    }

    public async Task<MyGuildDto> SetRoleAsync(Guid userId, Guid targetId, GuildRole role, CancellationToken cancellationToken)
    {
        var (me, target) = await PairAsync(userId, targetId, cancellationToken);
        GuildRules.EnsureLeader(me.Role);
        if (role == GuildRole.Leader)
        {
            // Passar a liderança: o antigo líder vira oficial.
            var guild = await guilds.GetAsync(me.GuildId, cancellationToken) ?? throw GuildNotFound();
            guild.TransferTo(targetId);
            me.ChangeRole(GuildRole.Officer);
        }
        else if (!Enum.IsDefined(role))
        {
            throw AppException.Validation("invalid_role", "Cargo desconhecido.");
        }

        target.ChangeRole(role);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notifier.ToGuildAsync(me.GuildId, ChangedEvent, new { me.GuildId });
        return await GetMineAsync(userId, cancellationToken);
    }

    public async Task<GuildDuelChallengeDto> ChallengeAsync(Guid userId, GuildDuelRequest request, CancellationToken cancellationToken)
    {
        var opponentId = request.OpponentId!.Value;
        var (me, _) = await PairAsync(userId, opponentId, cancellationToken);
        var challenge = await friendly.CreateAsync(me.GuildId, userId, opponentId, request.Mode, cancellationToken);
        var dto = await ToDtoAsync(challenge, cancellationToken);
        await notifier.ToGuildAsync(me.GuildId, DuelChallengedEvent, dto);
        return dto;
    }

    public async Task<GuildDuelStartedDto> AcceptDuelAsync(Guid userId, Guid challengeId, CancellationToken cancellationToken)
    {
        var (challenge, matchId) = await friendly.AcceptAsync(userId, challengeId, cancellationToken);
        var started = new GuildDuelStartedDto(challenge.Id, matchId);
        await notifier.ToPlayerAsync(challenge.FromUserId, DuelStartedEvent, started);
        if (challenge.GuildId is { } guildId) await notifier.ToGuildAsync(guildId, ChangedEvent, new { GuildId = guildId });
        return started;
    }

    public async Task DeclineDuelAsync(Guid userId, Guid challengeId, CancellationToken cancellationToken)
    {
        var guildId = (await RequireMembershipAsync(userId, cancellationToken)).GuildId;
        if (!friendly.Board.ForGuild(guildId, calendar.UtcNow).Any(c => c.Id == challengeId))
        {
            throw AppException.NotFound("challenge_not_found", "O desafio expirou.");
        }

        var challenge = friendly.Board.ForGuild(guildId, calendar.UtcNow).First(c => c.Id == challengeId);
        friendly.Decline(userId, challengeId);
        var declined = new FriendDuelDeclinedDto(challengeId, userId);
        await notifier.ToPlayerAsync(challenge.FromUserId, DuelDeclinedEvent, declined);
        if (challenge.ToUserId != challenge.FromUserId) await notifier.ToPlayerAsync(challenge.ToUserId, DuelDeclinedEvent, declined);
        await notifier.ToGuildAsync(guildId, ChangedEvent, new { GuildId = guildId });
    }

    private async Task<GuildDetailDto> DetailAsync(GuildMember me, CancellationToken cancellationToken)
    {
        var guild = await guilds.GetAsync(me.GuildId, cancellationToken) ?? throw GuildNotFound();
        var members = await guilds.GetMembersAsync(guild.Id, cancellationToken);
        var cards = await players.GetCardsAsync(members.Select(m => m.UserId), cancellationToken);
        var (challenge, worldEvent, contributions) = await events.ProgressAsync(guild.Id, me.UserId, members.Count, cancellationToken);

        var leagues = await players.GetLeaguesAsync(members.Select(m => m.UserId), cancellationToken);
        var friends = (await social.GetFriendshipsAsync(me.UserId, cancellationToken))
            .Where(f => f.Status == FriendshipStatus.Accepted).Select(f => f.OtherThan(me.UserId)).ToHashSet();
        var skins = new Dictionary<Guid, string>();
        if (shop is not null)
        {
            foreach (var member in members)
            {
                skins[member.UserId] = await EquippedSkin.ResolveAsync(shop, member.UserId, cancellationToken);
            }
        }

        var memberDtos = members.Select(m => new GuildMemberDto(m.UserId, cards.GetValueOrDefault(m.UserId)?.DisplayName ?? "Jogador",
            cards.GetValueOrDefault(m.UserId)?.AvatarUrl, m.Role, m.JoinedAt, contributions.GetValueOrDefault(m.UserId),
            skins.GetValueOrDefault(m.UserId), leagues.GetValueOrDefault(m.UserId)?.League, leagues.GetValueOrDefault(m.UserId)?.Division,
            presence?.StatusOf(m.UserId) ?? FriendPresence.Offline, friends.Contains(m.UserId))).ToList();

        var duels = new List<GuildDuelChallengeDto>();
        foreach (var challengeItem in friendly.Board.ForGuild(guild.Id, calendar.UtcNow))
        {
            duels.Add(await ToDtoAsync(challengeItem, cancellationToken));
        }

        var league = await players.GetLeagueAsync(me.UserId, cancellationToken);
        var modes = league?.League is { } current ? LeagueRules.UnlockedModes(current) : [GameMode.Fit];

        return new GuildDetailDto(guild.Id, guild.Name, guild.Tag, guild.Description, guild.EmblemIcon, guild.EmblemColor, guild.OwnerId, guild.CreatedAt, me.Role,
            GuildRules.MaxMembers, memberDtos, challenge, worldEvent, duels, modes);
    }

    private async Task<GuildDuelChallengeDto> ToDtoAsync(FriendlyDuelChallenge c, CancellationToken cancellationToken)
    {
        var cards = await players.GetCardsAsync([c.FromUserId, c.ToUserId], cancellationToken);
        return new GuildDuelChallengeDto(c.Id, c.FromUserId, cards.GetValueOrDefault(c.FromUserId)?.DisplayName ?? "Jogador",
            c.ToUserId, cards.GetValueOrDefault(c.ToUserId)?.DisplayName ?? "Jogador", c.Mode, c.ExpiresAt);
    }

    private async Task<(GuildMember Me, GuildMember Target)> PairAsync(Guid userId, Guid targetId, CancellationToken cancellationToken)
    {
        if (userId == targetId)
        {
            throw AppException.Validation("same_player", "Escolha outro membro.");
        }

        var me = await RequireMembershipAsync(userId, cancellationToken);
        var target = await guilds.GetMembershipAsync(targetId, cancellationToken);
        if (target is null || target.GuildId != me.GuildId)
        {
            throw AppException.NotFound("member_not_found", "Esse jogador não é da sua guilda.");
        }

        return (me, target);
    }

    private async Task<GuildMember> RequireMembershipAsync(Guid userId, CancellationToken cancellationToken) =>
        await guilds.GetMembershipAsync(userId, cancellationToken)
        ?? throw AppException.NotFound("not_in_guild", "Você não está numa guilda.");

    private async Task<string> NameOfAsync(Guid userId, CancellationToken cancellationToken) =>
        (await players.GetCardsAsync([userId], cancellationToken)).GetValueOrDefault(userId)?.DisplayName ?? "Um jogador";

    private static AppException GuildNotFound() => AppException.NotFound("guild_not_found", "Guilda não encontrada.");
}
