using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Duels;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Guilds;
using DevMania.Domain.Rules;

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
    GuildDuelBoard board,
    MatchRegistry registry,
    DuelCoordinator coordinator,
    IGuildNotifier notifier,
    GameCalendar calendar)
{
    public const string ChangedEvent = "GuildChanged";
    public const string DuelChallengedEvent = "DuelChallenged";
    public const string DuelStartedEvent = "DuelStarted";

    public async Task<MyGuildDto> GetMineAsync(Guid userId, CancellationToken cancellationToken)
    {
        var membership = await guilds.GetMembershipAsync(userId, cancellationToken);
        return new MyGuildDto(membership is null ? null : await DetailAsync(membership, cancellationToken), GuildRules.CreationCost);
    }

    public async Task<IReadOnlyList<GuildSummaryDto>> SearchAsync(string? query, CancellationToken cancellationToken) =>
        (await guilds.SearchAsync(query, 30, cancellationToken))
            .Select(g => new GuildSummaryDto(g.Id, g.Name, g.Tag, g.Description, g.Members, GuildRules.MaxMembers))
            .ToList();

    public async Task<MyGuildDto> CreateAsync(Guid userId, CreateGuildRequest request, CancellationToken cancellationToken)
    {
        var now = calendar.UtcNow;
        var guild = Guild.Create(request.Name, request.Tag, request.Description, userId, now);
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
        social.Add(InboxMessage.Create(target.Id, InboxKind.GuildInvite, $"Convite para a guilda [{guild.Tag}] {guild.Name}",
            $"{sender} chamou você para a guilda {guild.Name}.", now, invite.Id));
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
        await EnsureModeAsync(userId, request.Mode, cancellationToken);
        await EnsureModeAsync(opponentId, request.Mode, cancellationToken);
        EnsureFree(userId);
        EnsureFree(opponentId);

        var challenge = board.Add(me.GuildId, userId, opponentId, request.Mode, calendar.UtcNow);
        var dto = await ToDtoAsync(challenge, cancellationToken);
        await notifier.ToGuildAsync(me.GuildId, DuelChallengedEvent, dto);
        return dto;
    }

    public async Task<GuildDuelStartedDto> AcceptDuelAsync(Guid userId, Guid challengeId, CancellationToken cancellationToken)
    {
        var challenge = board.Take(challengeId, calendar.UtcNow);
        if (challenge is null || challenge.ToUserId != userId)
        {
            throw AppException.NotFound("challenge_not_found", "O desafio expirou ou não é para você.");
        }

        EnsureFree(challenge.FromUserId);
        EnsureFree(userId);
        var matchId = await coordinator.CreateUnrankedMatchAsync(challenge.FromUserId, userId, challenge.Mode, MatchKind.Friendly,
            cancellationToken);
        var started = new GuildDuelStartedDto(challenge.Id, matchId);
        await notifier.ToPlayerAsync(challenge.FromUserId, DuelStartedEvent, started);
        await notifier.ToGuildAsync(challenge.GuildId, ChangedEvent, new { challenge.GuildId });
        return started;
    }

    public async Task DeclineDuelAsync(Guid userId, Guid challengeId, CancellationToken cancellationToken)
    {
        var challenge = board.ForGuild((await RequireMembershipAsync(userId, cancellationToken)).GuildId, calendar.UtcNow)
            .SingleOrDefault(c => c.Id == challengeId && (c.ToUserId == userId || c.FromUserId == userId))
            ?? throw AppException.NotFound("challenge_not_found", "O desafio expirou.");
        board.Take(challenge.Id, calendar.UtcNow);
        await notifier.ToGuildAsync(challenge.GuildId, ChangedEvent, new { challenge.GuildId });
    }

    private async Task<GuildDetailDto> DetailAsync(GuildMember me, CancellationToken cancellationToken)
    {
        var guild = await guilds.GetAsync(me.GuildId, cancellationToken) ?? throw GuildNotFound();
        var members = await guilds.GetMembersAsync(guild.Id, cancellationToken);
        var cards = await players.GetCardsAsync(members.Select(m => m.UserId), cancellationToken);
        var (challenge, worldEvent, contributions) = await events.ProgressAsync(guild.Id, me.UserId, members.Count, cancellationToken);

        var memberDtos = members.Select(m => new GuildMemberDto(m.UserId, cards.GetValueOrDefault(m.UserId)?.DisplayName ?? "Jogador",
            cards.GetValueOrDefault(m.UserId)?.AvatarUrl, m.Role, m.JoinedAt, contributions.GetValueOrDefault(m.UserId))).ToList();

        var duels = new List<GuildDuelChallengeDto>();
        foreach (var challengeItem in board.ForGuild(guild.Id, calendar.UtcNow))
        {
            duels.Add(await ToDtoAsync(challengeItem, cancellationToken));
        }

        var league = await players.GetLeagueAsync(me.UserId, cancellationToken);
        var modes = league?.League is { } current ? LeagueRules.UnlockedModes(current) : [GameMode.Fit];

        return new GuildDetailDto(guild.Id, guild.Name, guild.Tag, guild.Description, guild.OwnerId, guild.CreatedAt, me.Role,
            GuildRules.MaxMembers, memberDtos, challenge, worldEvent, duels, modes);
    }

    private async Task<GuildDuelChallengeDto> ToDtoAsync(GuildDuelChallenge c, CancellationToken cancellationToken)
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

    private async Task EnsureModeAsync(Guid userId, GameMode mode, CancellationToken cancellationToken)
    {
        var league = await players.GetLeagueAsync(userId, cancellationToken);
        if (league?.League is not { } current || !LeagueRules.UnlockedModes(current).Contains(mode))
        {
            throw AppException.Conflict("mode_locked", $"O modo {mode} ainda não está liberado para os dois.");
        }
    }

    private void EnsureFree(Guid userId)
    {
        if (registry.ActiveMatchOf(userId) is not null)
        {
            throw AppException.Conflict("in_match", "Um dos dois já está numa partida.");
        }
    }

    private async Task<string> NameOfAsync(Guid userId, CancellationToken cancellationToken) =>
        (await players.GetCardsAsync([userId], cancellationToken)).GetValueOrDefault(userId)?.DisplayName ?? "Um jogador";

    private static AppException GuildNotFound() => AppException.NotFound("guild_not_found", "Guilda não encontrada.");
}
