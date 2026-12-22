using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Duels;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Guilds;

namespace DevMania.Application.Features.Players;

// Configurações do jogador no servidor (avisos do inbox) e a exclusão da conta.
public sealed class AccountService(
    IIdentityService identity,
    IPlayerRepository players,
    ISocialRepository social,
    IGuildRepository guilds,
    MatchRegistry registry,
    IUnitOfWork unitOfWork)
{
    public async Task<PlayerSettingsDto> GetSettingsAsync(Guid userId, CancellationToken cancellationToken) =>
        ToDto(await social.GetSettingsAsync(userId, cancellationToken) ?? PlayerSettings.CreateDefault(userId));

    public async Task<PlayerSettingsDto> UpdateSettingsAsync(Guid userId, UpdatePlayerSettingsRequest request, CancellationToken cancellationToken)
    {
        var settings = await social.GetSettingsAsync(userId, cancellationToken);
        if (settings is null)
        {
            settings = PlayerSettings.CreateDefault(userId);
            social.Add(settings);
        }

        settings.Update(request.MentorTips, request.Invites, request.Events, request.PetCare);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToDto(settings);
    }

    // Confirmação pelo nome de usuário. Anonimiza o login e o perfil, desfaz as amizades e encerra as sessões;
    // partidas e livro-razão ficam (sem o nome do jogador) para não quebrar o histórico dos outros.
    public async Task DeleteAsync(Guid userId, DeleteAccountRequest request, CancellationToken cancellationToken)
    {
        var account = await identity.FindByIdAsync(userId, cancellationToken)
            ?? throw AppException.NotFound("player_not_found", "Jogador não encontrado.");
        if (!string.Equals(account.UserName, request.UserName.Trim().TrimStart('@'), StringComparison.OrdinalIgnoreCase))
        {
            throw AppException.Validation("username_mismatch", "O nome de usuário não confere.");
        }

        if (registry.ActiveMatchOf(userId) is not null)
        {
            throw AppException.Conflict("in_match", "Termine a partida em andamento antes de excluir a conta.");
        }

        if (await guilds.GetMembershipAsync(userId, cancellationToken) is { } membership)
        {
            var members = await guilds.GetMembersAsync(membership.GuildId, cancellationToken);
            if (membership.Role == GuildRole.Leader && members.Count > 1)
            {
                throw AppException.Conflict("leader_must_transfer", "Passe a liderança da guilda para outro membro antes de excluir a conta.");
            }
        }

        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            if (await players.GetProfileAsync(userId, ct) is { } profile)
            {
                profile.Anonymize();
            }

            foreach (var friendship in await social.GetFriendshipsAsync(userId, ct))
            {
                social.Remove(friendship);
            }

            if (await guilds.GetMembershipAsync(userId, ct) is { } member)
            {
                var members = await guilds.GetMembersAsync(member.GuildId, ct);
                if (members.Count == 1 && await guilds.GetAsync(member.GuildId, ct) is { } guild) guilds.Remove(guild);
                else guilds.Remove(member);
            }

            await unitOfWork.SaveChangesAsync(ct);
            await identity.AnonymizeAsync(userId, ct);
            return true;
        }, cancellationToken);
    }

    private static PlayerSettingsDto ToDto(PlayerSettings s) => new(s.MentorTips, s.Invites, s.Events, s.PetCare);
}
