using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Tournaments;

public sealed record TournamentSeedInput(Guid UserId, int Rating, DateTime RegisteredAt);

public sealed record TournamentSeat(Guid UserId, int Seed, int Rating);

public sealed record RoundWindow(int Round, DateTime StartsAt, DateTime ReadyDeadline, DateTime EndsAt);

// Torneio semanal: mata-mata de 8, quartas na sexta, semifinal no sábado e final no domingo, das 20h às 23h.
public static class TournamentRules
{
    public const int Capacity = 8;
    public const int MinimumEntries = 4;
    public const int Rounds = 3;
    public const int FinalRound = 3;
    public const int SemifinalRound = 2;

    public const int FirstPrize = 50;
    public const int SecondPrize = 25;
    public const int SemifinalPrize = 10;

    public static readonly TimeOnly RegistrationCloses = new(18, 0);
    public static readonly TimeOnly WindowOpens = new(20, 0);
    public static readonly TimeSpan ReadyTolerance = TimeSpan.FromHours(1);
    public static readonly TimeSpan WindowLength = TimeSpan.FromHours(3);

    // Pares da chave por semente: 1×8, 4×5, 3×6, 2×7 (o 1 e o 2 só se encontram na final).
    private static readonly (int A, int B)[] FirstRoundSeeds = [(1, 8), (4, 5), (3, 6), (2, 7)];

    public static int MatchesIn(int round) => Capacity >> round;

    public static bool CanJoin(League? league, GameMode mode) =>
        league is { } current && LeagueRules.CanJoinTournaments(current) && LeagueRules.UnlockedModes(current).Contains(mode);

    // A sexta da semana do jogo (domingo a sábado).
    public static DateOnly FridayOf(DateOnly date) => date.AddDays(-(int)date.DayOfWeek + (int)DayOfWeek.Friday);

    // Sementes pelo rating do modo; empate fica com quem se inscreveu antes.
    public static IReadOnlyList<TournamentSeat> Seed(IEnumerable<TournamentSeedInput> entries) =>
        entries
            .OrderByDescending(e => e.Rating)
            .ThenBy(e => e.RegisteredAt)
            .Take(Capacity)
            .Select((e, i) => new TournamentSeat(e.UserId, i + 1, e.Rating))
            .ToList();

    // As quartas: cada vaga sem inscrito vira bye para a semente mais alta do par.
    public static IReadOnlyList<(TournamentSeat? A, TournamentSeat? B)> FirstRound(IReadOnlyList<TournamentSeat> seats)
    {
        if (seats.Count is < MinimumEntries or > Capacity)
        {
            throw new ArgumentOutOfRangeException(nameof(seats), $"A chave tem de {MinimumEntries} a {Capacity} jogadores.");
        }

        var bySeed = seats.ToDictionary(s => s.Seed);
        return FirstRoundSeeds.Select(p => (bySeed.GetValueOrDefault(p.A), bySeed.GetValueOrDefault(p.B))).ToList();
    }

    public static RoundWindow Window(DateTime quarterStartsAt, int round)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(round, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(round, Rounds);
        var starts = quarterStartsAt.AddDays(round - 1);
        return new RoundWindow(round, starts, starts + ReadyTolerance, starts + WindowLength);
    }

    // Às 21h, partida sem duelo começado: quem clicou Pronto vence; ninguém, os dois saem; os dois, segue esperando o duelo.
    public static TournamentMatchResult? ResolveNoShow(bool readyA, bool readyB) => (readyA, readyB) switch
    {
        (true, false) or (false, true) => TournamentMatchResult.WalkOver,
        (false, false) => TournamentMatchResult.NoShow,
        _ => null
    };

    public static int Prize(int place) => place switch
    {
        1 => FirstPrize,
        2 => SecondPrize,
        3 => SemifinalPrize,
        _ => 0
    };

    // A vaga da fase seguinte que recebe o vencedor desta partida.
    public static (int Round, int Slot, bool IsA) NextSlot(int round, int slot) => (round + 1, slot / 2, slot % 2 == 0);
}
