using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Shop;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Application.Features.Players;

public sealed class PlayerService(
    IIdentityService identity,
    IPlayerRepository players,
    IMasterRepository masters,
    ISocialRepository social,
    IShopRepository shop,
    IUnitOfWork unitOfWork,
    GameCalendar calendar)
{
    public async Task<PlayerMeResponse> GetMeAsync(Guid userId, CancellationToken cancellationToken)
    {
        var account = await identity.FindByIdAsync(userId, cancellationToken)
            ?? throw AppException.NotFound("player_not_found", "Jogador não encontrado.");
        var profile = await players.GetProfileAsync(userId, cancellationToken)
            ?? throw AppException.NotFound("player_not_found", "Jogador não encontrado.");

        var master = profile.MasterId is { } masterId ? await masters.GetAsync(masterId, cancellationToken) : null;
        var ratings = await players.GetRatingsAsync(userId, cancellationToken);
        var league = await players.GetLeagueAsync(userId, cancellationToken);

        // O próprio jogador sempre vê o seu rating; a regra da liga (oculto abaixo de Safira) vale só para os outros.
        var leagueDto = PlayerLeagueDto.From(league);
        var ratingsDto = BuildRatings(ratings, visible: true);

        return new PlayerMeResponse(
            account.Id,
            account.UserName,
            account.Email,
            profile.DisplayName,
            profile.Bio,
            profile.PreferredLanguage,
            master is null ? null : MasterDto.From(master),
            profile.GoldBalance,
            profile.JewelBalance,
            leagueDto,
            ratingsDto,
            await StreakAsync(userId, cancellationToken),
            await social.CountUnreadAsync(userId, cancellationToken),
            await EquippedSkin.ResolveAsync(shop, userId, cancellationToken));
    }

    private async Task<PlayerStreakDto> StreakAsync(Guid userId, CancellationToken cancellationToken)
    {
        var streak = await social.GetStreakAsync(userId, cancellationToken);
        return streak is null ? new PlayerStreakDto(0, 0) : new PlayerStreakDto(streak.CurrentOn(calendar.Today), streak.Best);
    }

    public async Task<PlayerMeResponse> UpdateMeAsync(Guid userId, UpdatePlayerRequest request, CancellationToken cancellationToken)
    {
        if (request.MasterId is { } masterId && await masters.GetAsync(masterId, cancellationToken) is null)
        {
            throw AppException.Validation("master_not_found", "Mestre não encontrado.");
        }

        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var profile = await players.GetProfileAsync(userId, ct)
                ?? throw AppException.NotFound("player_not_found", "Jogador não encontrado.");

            if (request.DisplayName is not null)
            {
                profile.Rename(request.DisplayName);
            }

            if (request.Bio is not null)
            {
                profile.UpdateBio(request.Bio);
            }

            if (request.PreferredLanguage is { } language)
            {
                profile.ChangePreferredLanguage(language);
            }

            if (request.MasterId is { } newMaster)
            {
                profile.ChooseMaster(newMaster);
            }

            await unitOfWork.SaveChangesAsync(ct);
            return true;
        }, cancellationToken);

        return await GetMeAsync(userId, cancellationToken);
    }

    public async Task<IReadOnlyList<MasterDto>> ListMastersAsync(CancellationToken cancellationToken) =>
        (await masters.ListAsync(cancellationToken)).Select(MasterDto.From).ToList();

    public static PlayerRatingsDto BuildRatings(IReadOnlyList<PlayerModeRating> ratings, bool visible)
    {
        if (!visible)
        {
            return new PlayerRatingsDto(null, null, null, null);
        }

        var byMode = ratings.ToDictionary(r => r.Mode, r => r.Rating);
        return new PlayerRatingsDto(
            RatingOf(byMode, GameMode.Fit),
            RatingOf(byMode, GameMode.Fix),
            RatingOf(byMode, GameMode.Style),
            Math.Round(OverallRating.Calculate(byMode), 1));
    }

    private static int RatingOf(IReadOnlyDictionary<GameMode, int> ratings, GameMode mode) =>
        ratings.TryGetValue(mode, out var rating) ? rating : EloCalculator.InitialRating;
}
