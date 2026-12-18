using System.Reflection;
using DevMania.Application.Common;
using DevMania.Application.Features.Leagues;
using DevMania.Application.Tests.Fakes;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;

namespace DevMania.Application.Tests.Features;

public sealed class LeagueTestBed
{
    public static readonly DateTimeOffset Start = new(2026, 12, 17, 15, 0, 0, TimeSpan.Zero);

    private static readonly PropertyInfo RatingProperty = typeof(PlayerModeRating).GetProperty(nameof(PlayerModeRating.Rating))!;

    public FakeTimeProvider Time { get; } = new(Start);
    public InMemoryPlayers Players { get; } = new();
    public InMemoryLeagues Leagues { get; } = new();
    public InMemorySocial Social { get; } = new();
    public FakeUnitOfWork UnitOfWork { get; } = new();

    public LeagueService Service { get; }
    public WeeklyCloseService Close { get; }

    public LeagueTestBed()
    {
        Service = new LeagueService(Leagues, Players, UnitOfWork);
        Close = new WeeklyCloseService(Leagues, Players, Service, Social, UnitOfWork, NullLogger<WeeklyCloseService>.Instance);
    }

    public DateTime Now => Time.Now.UtcDateTime;

    public static (DateTime StartsAt, DateTime EndsAt) CurrentWeekBounds => GameCalendar.WeekBoundsUtc(Start.UtcDateTime);

    public Guid AddPlayer(League league, int division, int rating = 500, string? name = null)
    {
        var id = Guid.NewGuid();
        Players.Add(PlayerProfile.Create(id, name ?? $"Jogador {Players.Profiles.Count + 1}", null, Now));

        foreach (var modeRating in PlayerModeRating.CreateInitial(id))
        {
            RatingProperty.SetValue(modeRating, rating);
            Players.Ratings.Add(modeRating);
        }

        var playerLeague = PlayerLeague.CreateUnplaced(id);
        playerLeague.CompletePlacement(0); // Madeira 4
        while (playerLeague.League != league || playerLeague.Division != division)
        {
            playerLeague.ApplyWeeklyOutcome(WeeklyOutcome.Promoted);
        }

        Players.Add(playerLeague);
        return id;
    }

    public PlayerLeague LeagueOf(Guid userId) => Players.Leagues.Single(l => l.UserId == userId);

    public (League League, int Division) DivisionOf(Guid userId) => (LeagueOf(userId).League!.Value, LeagueOf(userId).Division!.Value);

    public async Task PlayAsync(Guid userId, int matches, int wins = 0, GameMode mode = GameMode.Fit)
    {
        for (var i = 0; i < matches; i++)
        {
            var won = i < wins;
            await Service.RecordRankedMatchAsync(userId, mode, won, won ? 2 : 0, won ? 0 : 2, Now, CancellationToken.None);
        }
    }

    public async Task<IReadOnlyList<Guid>> SeedGroupAsync(League league, int division, IReadOnlyList<decimal> bits, IReadOnlyList<int>? ratings = null)
    {
        var week = await Service.EnsureCurrentWeekAsync(Now, CancellationToken.None);
        var group = LeagueGroup.Create(week.Id, league, division, Now);
        Leagues.Add(group);

        var ids = new List<Guid>();
        for (var i = 0; i < bits.Count; i++)
        {
            var id = AddPlayer(league, division, ratings?[i] ?? 500);
            var member = LeagueGroupMember.Start(week.Id, id, league, division, Now);
            member.RecordMatch(bits[i]);
            for (var m = 1; m < 5; m++) member.RecordMatch(0m);
            member.JoinGroup(group, Now.AddSeconds(i));
            Leagues.Add(member);
            ids.Add(id);
        }

        return ids;
    }

    public static IReadOnlyList<decimal> Descending(int count) =>
        Enumerable.Range(0, count).Select(i => (decimal)(count - i) * 10).ToList();

    public void GoToNextWeek() => Time.Now = new DateTimeOffset(CurrentWeekBounds.EndsAt.AddMinutes(1), TimeSpan.Zero);
}
