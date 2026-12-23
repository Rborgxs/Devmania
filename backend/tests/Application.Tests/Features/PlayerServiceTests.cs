using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Players;
using DevMania.Application.Tests.Fakes;
using DevMania.Domain.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Tests.Features;

public class PlayerServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 16, 15, 0, 0, DateTimeKind.Utc);

    private readonly FakeIdentityService identity = new();
    private readonly InMemoryPlayers players = new();
    private readonly InMemoryMasters masters = new();
    private readonly InMemorySocial social = new();
    private readonly FakeUnitOfWork unitOfWork = new();
    private readonly PlayerService service;
    private readonly Guid userId;

    public PlayerServiceTests()
    {
        service = new PlayerService(identity, players, masters, social, new InMemoryShop(), unitOfWork, new GameCalendar(new FakeTimeProvider(new DateTimeOffset(Now))));
        userId = identity.Seed("gawain@exemplo.com", "gawain", "senha12345").Id;

        var profile = PlayerProfile.Create(userId, "Gawain", 1, Now);
        profile.GrantSignupBonus(Now);
        players.Add(profile);
        players.AddRatings(PlayerModeRating.CreateInitial(userId));
    }

    [Fact]
    public async Task GetMe_UnplacedPlayer_SeesOwnRatings_HiddenOnlyInTheLeague()
    {
        players.Add(PlayerLeague.CreateUnplaced(userId));
        var me = await service.GetMeAsync(userId, CancellationToken.None);

        Assert.Equal("gawain", me.UserName);
        Assert.Equal(50, me.Gold);
        Assert.Equal("Cauã", me.Master?.Name);
        Assert.False(me.League.RatingVisible);
        Assert.Equal(new PlayerRatingsDto(500, 500, 500, 500), me.Ratings);
    }

    [Fact]
    public async Task GetMe_BaseLeague_SeesOwnRatings()
    {
        var league = PlayerLeague.CreateUnplaced(userId);
        league.CompletePlacement(150); // Pedra 3
        players.Add(league);

        var me = await service.GetMeAsync(userId, CancellationToken.None);
        Assert.Equal(League.Pedra, me.League.League);
        Assert.Equal(3, me.League.Division);
        Assert.False(me.League.RatingVisible);
        Assert.Equal(500, me.Ratings.Fit);
    }

    [Fact]
    public async Task GetMe_UnknownPlayer_IsNotFound()
    {
        var ex = await Assert.ThrowsAsync<AppException>(() => service.GetMeAsync(Guid.NewGuid(), CancellationToken.None));
        Assert.Equal(AppErrorKind.NotFound, ex.Kind);
    }

    [Fact]
    public async Task UpdateMe_ChangesOnlyGivenFields()
    {
        players.Add(PlayerLeague.CreateUnplaced(userId));
        var me = await service.UpdateMeAsync(userId, new UpdatePlayerRequest
        {
            Bio = "Cavaleiro da Távola Redonda",
            PreferredLanguage = ProgrammingLanguage.CSharp,
            MasterId = 7
        }, CancellationToken.None);

        Assert.Equal("Gawain", me.DisplayName);
        Assert.Equal("Cavaleiro da Távola Redonda", me.Bio);
        Assert.Equal(ProgrammingLanguage.CSharp, me.PreferredLanguage);
        Assert.Equal(7, me.Master?.Id);
        Assert.Equal(1, unitOfWork.SaveCount);
    }

    [Fact]
    public async Task UpdateMe_UnknownMaster_IsRejected()
    {
        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.UpdateMeAsync(userId, new UpdatePlayerRequest { MasterId = 42 }, CancellationToken.None));
        Assert.Equal("master_not_found", ex.Code);
    }

    [Fact]
    public async Task UpdateMe_BlankName_IsDomainError()
    {
        await Assert.ThrowsAsync<DomainException>(() =>
            service.UpdateMeAsync(userId, new UpdatePlayerRequest { DisplayName = "   " }, CancellationToken.None));
    }

    [Fact]
    public async Task ListMasters_ReturnsAll()
    {
        var list = await service.ListMastersAsync(CancellationToken.None);
        Assert.Equal([1, 7], list.Select(m => m.Id));
    }
}

public class GameCalendarTests
{
    [Fact]
    public void Today_FollowsSaoPauloTime()
    {
        // 02:00 UTC do dia 17 ainda é 23:00 do dia 16 em São Paulo (UTC−3).
        var calendar = new GameCalendar(new FakeTimeProvider(new DateTimeOffset(2026, 12, 17, 2, 0, 0, TimeSpan.Zero)));
        Assert.Equal(new DateOnly(2026, 12, 16), calendar.Today);
    }

    [Fact]
    public void WeekStartsOnSunday()
    {
        Assert.Equal(new DateOnly(2026, 12, 13), GameCalendar.WeekStart(new DateOnly(2026, 12, 16))); // quarta → domingo
        Assert.Equal(new DateOnly(2026, 12, 13), GameCalendar.WeekStart(new DateOnly(2026, 12, 13))); // domingo
        Assert.Equal(new DateOnly(2026, 12, 13), GameCalendar.WeekStart(new DateOnly(2026, 12, 19))); // sábado
    }
}
