using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Features.Players;
using DevMania.Application.Tests.Fakes;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Tests.Features;

// Home: calendário da ofensiva, histórico do Tesouro e o pop-up do perfil.
public class PlayerOverviewTests
{
    // 22/12/2026, 15h em São Paulo.
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 18, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 22);

    private readonly FakeTimeProvider time = new(Now);
    private readonly InMemoryPlayers players = new();
    private readonly InMemoryMasters masters = new();
    private readonly InMemoryShop shop = new();
    private readonly InMemorySocial social;
    private readonly FakeOverviewQueries queries = new();
    private readonly PlayerOverviewService service;
    private readonly Guid userId = Guid.NewGuid();
    private readonly PlayerProfile profile;

    public PlayerOverviewTests()
    {
        social = new InMemorySocial(shop);
        var calendar = new GameCalendar(time);
        service = new PlayerOverviewService(players, masters, social, shop, queries, new LedgerDescriber(queries), calendar);

        profile = PlayerProfile.Create(userId, "ByteCavaleiro", 7, new DateTime(2026, 11, 18, 12, 0, 0, DateTimeKind.Utc));
        players.Add(profile);
    }

    private LedgerEntry Post(Currency currency, int amount, LedgerReason reason, string? refType, string? refId, DateTime at)
    {
        var entry = profile.Post(currency, amount, reason, refType, refId, at);
        queries.Ledger.Add(entry);
        return entry;
    }

    private void Streak(params DateOnly[] days)
    {
        var streak = PlayerStreak.Start(userId);
        foreach (var day in days) streak.RecordActivity(day);
        social.Add(streak);
    }

    // ---------- Ofensiva ----------

    [Fact]
    public async Task Calendar_MarksTheVisibleStreak_AndTheNextReward()
    {
        Streak(Enumerable.Range(0, 12).Select(i => Today.AddDays(-11 + i)).ToArray()); // 11 a 22/12
        Post(Currency.Gold, 20, LedgerReason.StreakReward, "Streak", "7", new DateTime(2026, 12, 17, 13, 0, 0, DateTimeKind.Utc));

        var calendar = await service.GetStreakCalendarAsync(userId, null, null, CancellationToken.None);

        Assert.Equal((2026, 12, Today, 12, 12), (calendar.Year, calendar.Month, calendar.Today, calendar.Current, calendar.Best));
        Assert.Equal(12, calendar.ActiveDays.Count);
        Assert.Equal(new DateOnly(2026, 12, 11), calendar.ActiveDays[0]);
        Assert.Equal(Today, calendar.ActiveDays[^1]);
        Assert.Equal([new DateOnly(2026, 12, 17)], calendar.RewardDays);
        Assert.Equal(new DateOnly(2026, 12, 24), calendar.NextRewardDate); // dia 14 da sequência
        Assert.Equal(20, calendar.RewardGold);
    }

    [Fact]
    public async Task Calendar_StopsAtTheMonthBoundary()
    {
        Streak(Enumerable.Range(0, 5).Select(i => new DateOnly(2027, 1, 2).AddDays(-4 + i)).ToArray()); // 29/12 a 02/01
        time.Advance(new DateTimeOffset(2027, 1, 2, 18, 0, 0, TimeSpan.Zero) - Now);

        var january = await service.GetStreakCalendarAsync(userId, null, null, CancellationToken.None);
        var december = await service.GetStreakCalendarAsync(userId, 2026, 12, CancellationToken.None);

        Assert.Equal([new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 2)], january.ActiveDays);
        Assert.Equal([new DateOnly(2026, 12, 29), new DateOnly(2026, 12, 30), new DateOnly(2026, 12, 31)], december.ActiveDays);
    }

    [Fact]
    public async Task Calendar_BrokenStreak_ShowsNoDays()
    {
        Streak(Today.AddDays(-5), Today.AddDays(-4));

        var calendar = await service.GetStreakCalendarAsync(userId, null, null, CancellationToken.None);

        Assert.Equal(0, calendar.Current);
        Assert.Empty(calendar.ActiveDays);
        Assert.Equal(Today.AddDays(6), calendar.NextRewardDate);
    }

    [Fact]
    public async Task Calendar_RejectsAnInvalidMonth()
    {
        var ex = await Assert.ThrowsAsync<AppException>(() => service.GetStreakCalendarAsync(userId, 2026, 13, CancellationToken.None));
        Assert.Equal("invalid_month", ex.Code);
    }

    // ---------- Livro-razão ----------

    [Fact]
    public async Task Ledger_FiltersByCurrency_AndPages()
    {
        var start = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        for (var i = 0; i < 9; i++)
        {
            Post(Currency.Gold, 10, LedgerReason.DevGrant, null, null, start.AddDays(i));
        }
        Post(Currency.Jewel, 12, LedgerReason.TournamentPrize, "Tournament", Guid.NewGuid().ToString(), start.AddDays(3).AddHours(1));

        var first = await service.GetLedgerAsync(userId, null, 1, 7, CancellationToken.None);
        var second = await service.GetLedgerAsync(userId, null, 2, 7, CancellationToken.None);
        var jewels = await service.GetLedgerAsync(userId, Currency.Jewel, 1, 7, CancellationToken.None);

        Assert.Equal((7, 10), (first.Items.Count, first.Total));
        Assert.Equal((3, 2), (second.Items.Count, second.Page));
        Assert.True(first.Items.Zip(first.Items.Skip(1)).All(p => p.First.CreatedAt >= p.Second.CreatedAt), "mais recente primeiro");
        var jewel = Assert.Single(jewels.Items);
        Assert.Equal((Currency.Jewel, 12, "Prêmio do torneio"), (jewel.Currency, jewel.Amount, jewel.Description));
    }

    [Fact]
    public async Task Ledger_DescribesEachReason()
    {
        var at = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);
        var won = Guid.NewGuid();
        var lost = Guid.NewGuid();
        queries.Quests.Add(new QuestRef(42, "O mapa do tesouro", QuestKind.Daily, Difficulty.Medium));
        queries.Quests.Add(new QuestRef(50, "A ponte quebrada", QuestKind.Weekly, null));
        queries.Matches.Add(new MatchRef(won, GameMode.Fit, MatchKind.Ranked, userId));
        queries.Matches.Add(new MatchRef(lost, GameMode.Fix, MatchKind.Ranked, Guid.NewGuid()));
        queries.Items[19] = "Sapo Compilador";

        Post(Currency.Gold, 100, LedgerReason.DevGrant, null, null, at);
        Post(Currency.Gold, 20, LedgerReason.QuestReward, "Quest", "42", at.AddMinutes(1));
        Post(Currency.Gold, 50, LedgerReason.QuestReward, "Quest", "50", at.AddMinutes(2));
        Post(Currency.Gold, -5, LedgerReason.HintPurchase, "QuestHint", "42:1", at.AddMinutes(3));
        Post(Currency.Gold, 30, LedgerReason.DuelReward, "Match", won.ToString(), at.AddMinutes(4));
        Post(Currency.Gold, 10, LedgerReason.DuelReward, "Match", lost.ToString(), at.AddMinutes(5));
        Post(Currency.Gold, 20, LedgerReason.StreakReward, "Streak", "7", at.AddMinutes(6));
        Post(Currency.Gold, -30, LedgerReason.ItemPurchase, "Item", "19", at.AddMinutes(7));
        Post(Currency.Gold, 20, LedgerReason.QuestReward, "Quest", "999", at.AddMinutes(8)); // quest que não existe mais

        var page = await service.GetLedgerAsync(userId, Currency.Gold, 1, 20, CancellationToken.None);
        var texts = page.Items.Select(i => i.Description).Reverse().ToList();

        Assert.Equal([
            "Ajuste",
            "Quest média: O mapa do tesouro",
            "Desafio semanal: A ponte quebrada",
            "Dica comprada: O mapa do tesouro",
            "Vitória no duelo (Fit)",
            "Derrota no duelo (Fix)",
            "Ofensiva de 7 dias",
            "Compra na loja: Sapo Compilador",
            "Recompensa de quest"
        ], texts);
        Assert.Equal(-5, page.Items.Single(i => i.Reason == LedgerReason.HintPurchase).Amount);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 51)]
    public async Task Ledger_RejectsAnInvalidPage(int page, int pageSize)
    {
        var ex = await Assert.ThrowsAsync<AppException>(() => service.GetLedgerAsync(userId, null, page, pageSize, CancellationToken.None));
        Assert.Equal("invalid_page", ex.Code);
    }

    // ---------- Perfil ----------

    [Fact]
    public async Task Profile_GathersNumbersMasterPetAndGuild()
    {
        var league = PlayerLeague.CreateUnplaced(userId);
        league.CompletePlacement(150);
        league.ForceDivision(League.Safira, 3);
        players.Add(league);
        players.AddRatings(PlayerModeRating.CreateInitial(userId));
        Streak(Today.AddDays(-1), Today);
        queries.Results = (34, 21);
        queries.Solved = 148;
        queries.GuildTag = "OPV";

        var pet = Item.Create(19, "Bolacha", "Late.", ItemType.Pet, ItemSlot.Pet, ItemRarity.Common, 30, 0);
        shop.Items.Add(pet);
        shop.Equipped.Add(EquippedItem.Equip(userId, pet));
        shop.Pets.Add(PetState.Adopt(userId, 19, Now.UtcDateTime.AddHours(-2)));

        var result = await service.GetProfileAsync(userId, CancellationToken.None);

        Assert.Equal(("ByteCavaleiro", "cavaleiro-1", "OPV"), (result.DisplayName, result.Skin, result.GuildTag));
        Assert.Equal((League.Safira, 3), (result.League.League, result.League.Division));
        Assert.Equal((500, 500, 500), (result.Ratings.Fit, result.Ratings.Fix, result.Ratings.Style)); // Safira: visível
        Assert.Equal((34, 21, 148), (result.Wins, result.Losses, result.QuestsSolved));
        Assert.Equal((2, 2), (result.Streak.Current, result.Streak.Best));
        Assert.Equal("Ronald", result.Master!.Name);
        Assert.Equal(profile.CreatedAt, result.CreatedAt);
        Assert.NotNull(result.Pet);
        Assert.Equal(("Bolacha", false, Now.UtcDateTime.AddHours(-2)), (result.Pet!.Name, result.Pet.Sad, result.Pet.LastCaredAt));
    }

    [Fact]
    public async Task Profile_ShowsOwnRatingsBelowSafira_ButHidesThemFromOthers_AndHasNoPetOrGuild()
    {
        var league = PlayerLeague.CreateUnplaced(userId);
        league.CompletePlacement(150); // Pedra
        players.Add(league);
        players.AddRatings(PlayerModeRating.CreateInitial(userId));

        var result = await service.GetProfileAsync(userId, CancellationToken.None);
        // O próprio jogador vê o seu rating; outro jogador (perfil de amigo) segue a regra da liga.
        Assert.Equal(500, result.Ratings.Fit);
        var seenByOthers = await service.GetProfileAsync(userId, CancellationToken.None, ownView: false);
        Assert.Null(seenByOthers.Ratings.Fit);
        Assert.Null(seenByOthers.Ratings.Overall);
        Assert.Null(result.Pet);
        Assert.Null(result.GuildTag);
        Assert.Equal((0, 0), (result.Streak.Current, result.Streak.Best));
    }
}

public sealed class FakeOverviewQueries : IPlayerOverviewQueries
{
    public List<LedgerEntry> Ledger { get; } = [];
    public List<QuestRef> Quests { get; } = [];
    public List<MatchRef> Matches { get; } = [];
    public Dictionary<int, string> Items { get; } = [];
    public (int Wins, int Losses) Results { get; set; }
    public int Solved { get; set; }
    public string? GuildTag { get; set; }

    private IEnumerable<LedgerEntry> Filter(Guid userId, Currency? currency) =>
        Ledger.Where(e => e.UserId == userId && (currency is null || e.Currency == currency));

    public Task<IReadOnlyList<LedgerEntry>> GetLedgerAsync(Guid userId, Currency? currency, int skip, int take, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LedgerEntry>>(Filter(userId, currency).OrderByDescending(e => e.CreatedAt).Skip(skip).Take(take).ToList());

    public Task<int> CountLedgerAsync(Guid userId, Currency? currency, CancellationToken cancellationToken) =>
        Task.FromResult(Filter(userId, currency).Count());

    public Task<IReadOnlyList<DateTime>> GetStreakRewardTimesAsync(Guid userId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<DateTime>>(Ledger
            .Where(e => e.UserId == userId && e.Reason == LedgerReason.StreakReward && e.CreatedAt >= fromUtc && e.CreatedAt < toUtc)
            .Select(e => e.CreatedAt).ToList());

    public Task<IReadOnlyList<QuestRef>> GetQuestsAsync(IEnumerable<int> questIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<QuestRef>>(Quests.Where(q => questIds.Contains(q.Id)).ToList());

    public Task<IReadOnlyList<MatchRef>> GetMatchesAsync(IEnumerable<Guid> matchIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<MatchRef>>(Matches.Where(m => matchIds.Contains(m.Id)).ToList());

    public Task<IReadOnlyDictionary<int, string>> GetItemNamesAsync(IEnumerable<int> itemIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<int, string>>(Items.Where(i => itemIds.Contains(i.Key)).ToDictionary());

    public Task<(int Wins, int Losses)> CountRankedResultsAsync(Guid userId, CancellationToken cancellationToken) => Task.FromResult(Results);

    public Task<int> CountQuestsSolvedAsync(Guid userId, CancellationToken cancellationToken) => Task.FromResult(Solved);

    public Task<string?> GetGuildTagAsync(Guid userId, CancellationToken cancellationToken) => Task.FromResult(GuildTag);

    public string? GuildName { get; set; }
    public (int AWins, int BWins) Friendly { get; set; }

    public Task<GuildRef?> GetGuildAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(GuildTag is null ? null : new GuildRef(GuildName ?? "Guilda", GuildTag));

    public Task<(int AWins, int BWins)> CountFriendlyResultsAsync(Guid a, Guid b, CancellationToken cancellationToken) => Task.FromResult(Friendly);
}
