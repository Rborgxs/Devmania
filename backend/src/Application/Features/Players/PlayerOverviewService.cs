using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Shop;
using DevMania.Application.Features.Social;
using DevMania.Application.Features.World;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Application.Features.Players;

// Dados da Home: calendário da ofensiva, histórico do Tesouro e o pop-up do perfil.
public sealed class PlayerOverviewService(
    IPlayerRepository players,
    IMasterRepository masters,
    ISocialRepository social,
    IShopRepository shop,
    IPlayerOverviewQueries queries,
    LedgerDescriber describer,
    GameCalendar calendar,
    PresenceService? presence = null,
    WorldPresence? world = null)
{
    public const int MaxPageSize = 50;

    public async Task<StreakCalendarDto> GetStreakCalendarAsync(Guid userId, int? year, int? month, CancellationToken cancellationToken)
    {
        var today = calendar.Today;
        var y = year ?? today.Year;
        var m = month ?? today.Month;
        if (m is < 1 or > 12 || y is < 2000 or > 9999)
        {
            throw AppException.Validation("invalid_month", "Mês inválido.");
        }

        var first = new DateOnly(y, m, 1);
        var last = first.AddMonths(1).AddDays(-1);

        var streak = await social.GetStreakAsync(userId, cancellationToken);
        var current = streak?.CurrentOn(today) ?? 0;

        // A sequência visível: os dias seguidos que terminam no último dia ativo.
        var active = new List<DateOnly>();
        if (current > 0 && streak!.LastActiveDate is { } end)
        {
            for (var day = end.AddDays(-(current - 1)); day <= end; day = day.AddDays(1))
            {
                if (day >= first && day <= last) active.Add(day);
            }
        }

        var rewardTimes = await queries.GetStreakRewardTimesAsync(userId, GameCalendar.LocalToUtc(first, TimeOnly.MinValue),
            GameCalendar.LocalToUtc(last.AddDays(1), TimeOnly.MinValue), cancellationToken);
        var rewards = rewardTimes.Select(calendar.GameDate).Where(d => d >= first && d <= last).Distinct().Order().ToList();

        return new StreakCalendarDto(y, m, today, current, streak?.Best ?? 0, active, rewards,
            StreakRules.NextRewardDate(streak?.Current ?? 0, streak?.LastActiveDate, today), StreakRules.RewardGold);
    }

    public async Task<LedgerPageDto> GetLedgerAsync(Guid userId, Currency? currency, int page, int pageSize, CancellationToken cancellationToken)
    {
        if (page < 1 || pageSize < 1 || pageSize > MaxPageSize)
        {
            throw AppException.Validation("invalid_page", $"Página inválida (tamanho de 1 a {MaxPageSize}).");
        }

        var entries = await queries.GetLedgerAsync(userId, currency, (page - 1) * pageSize, pageSize, cancellationToken);
        var total = await queries.CountLedgerAsync(userId, currency, cancellationToken);
        var descriptions = await describer.DescribeAsync(userId, entries, cancellationToken);

        var items = entries.Select((e, i) => new LedgerItemDto(e.Id, e.CreatedAt, e.Currency, e.Amount, e.Reason, descriptions[i])).ToList();
        return new LedgerPageDto(items, page, pageSize, total);
    }

    // ownView: o próprio jogador vendo o perfil (o rating aparece sempre). No perfil de um amigo vale a regra da liga.
    public async Task<PlayerProfileDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken, bool ownView = true)
    {
        var profile = await players.GetProfileAsync(userId, cancellationToken)
            ?? throw AppException.NotFound("player_not_found", "Jogador não encontrado.");
        var master = profile.MasterId is { } masterId ? await masters.GetAsync(masterId, cancellationToken) : null;
        var league = PlayerLeagueDto.From(await players.GetLeagueAsync(userId, cancellationToken));
        var ratings = PlayerService.BuildRatings(await players.GetRatingsAsync(userId, cancellationToken), ownView || league.RatingVisible);
        var (wins, losses) = await queries.CountRankedResultsAsync(userId, cancellationToken);
        var streak = await social.GetStreakAsync(userId, cancellationToken);

        return new PlayerProfileDto(
            userId,
            profile.DisplayName,
            profile.Bio,
            await EquippedSkin.ResolveAsync(shop, userId, cancellationToken),
            league,
            await queries.GetGuildTagAsync(userId, cancellationToken),
            ratings,
            wins,
            losses,
            await queries.CountQuestsSolvedAsync(userId, cancellationToken),
            streak is null ? new PlayerStreakDto(0, 0) : new PlayerStreakDto(streak.CurrentOn(calendar.Today), streak.Best),
            master is null ? null : MasterDto.From(master),
            // A troca de mestre não fica registrada: vale a data de entrada no jogo.
            profile.CreatedAt,
            await PetAsync(userId, cancellationToken),
            profile.CreatedAt);
    }

    public async Task<FriendProfileDto> GetFriendProfileAsync(Guid viewerId, Guid friendId, CancellationToken cancellationToken)
    {
        var friendship = await social.FindFriendshipAsync(viewerId, friendId, cancellationToken);
        if (friendship?.Status != FriendshipStatus.Accepted)
        {
            throw AppException.Forbidden("not_friends", "Só dá para ver o perfil de um amigo.");
        }

        var profile = await GetProfileAsync(friendId, cancellationToken, ownView: false);
        var guild = await queries.GetGuildAsync(friendId, cancellationToken);
        var (theirWins, myWins) = await queries.CountFriendlyResultsAsync(friendId, viewerId, cancellationToken);
        var status = presence?.StatusOf(friendId) ?? FriendPresence.Offline;
        var lastSeen = status == FriendPresence.Offline ? (await players.GetProfileAsync(friendId, cancellationToken))?.LastSeenAt : null;
        var games = profile.Wins + profile.Losses;

        return new FriendProfileDto(
            profile,
            guild?.Name,
            status,
            TavernLabel(friendId),
            lastSeen,
            friendship.RespondedAt ?? friendship.CreatedAt,
            games > 0 ? Math.Round((double)profile.Wins / games, 3) : null,
            new HeadToHeadDto(myWins, theirWins));
    }

    // "Na Taberna · JavaScript" quando o amigo está numa sala da Taberna.
    private string? TavernLabel(Guid userId) =>
        world?.RoomOf(userId) is { } room && WorldPresence.IsTavern(room)
            ? $"Na Taberna · {WorldPresence.TavernThemes[room[WorldPresence.TavernPrefix.Length..]]}"
            : null;

    private async Task<ProfilePetDto?> PetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var equipped = (await shop.GetEquippedAsync(userId, cancellationToken)).FirstOrDefault(e => e.Slot == ItemSlot.Pet);
        if (equipped is null) return null;

        var item = await shop.GetItemAsync(equipped.ItemId, cancellationToken);
        var state = await shop.GetPetAsync(userId, equipped.ItemId, cancellationToken);
        if (item is null || state is null) return null;

        return new ProfilePetDto(item.Id, item.Name, item.AssetUrl, state.IsSad(calendar.UtcNow), state.LastCaredAt);
    }
}
