using DevMania.Domain.Common;
using DevMania.Domain.Enums;

namespace DevMania.Domain.Tournaments;

public enum TournamentStatus
{
    Open = 1,
    Running = 2,
    Finished = 3,
    Cancelled = 4
}

public enum TournamentMatchResult
{
    Pending = 1,
    Played = 2,
    WalkOver = 3,
    Bye = 4,

    // Ninguém avança: os dois faltaram ou as duas vagas ficaram vazias.
    NoShow = 5
}

public class Tournament
{
    public const int SeasonKeyMax = 7;

    private Tournament()
    {
    }

    public Tournament(DateOnly fridayDate, GameMode mode, string seasonKey, DateTime registrationClosesAt, DateTime quarterStartsAt,
        DateTime createdAt)
    {
        Id = Guid.NewGuid();
        FridayDate = fridayDate;
        Mode = mode;
        SeasonKey = seasonKey;
        Status = TournamentStatus.Open;
        RegistrationClosesAt = registrationClosesAt;
        QuarterStartsAt = quarterStartsAt;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public DateOnly FridayDate { get; private set; }
    public GameMode Mode { get; private set; }
    public string SeasonKey { get; private set; } = string.Empty;
    public TournamentStatus Status { get; private set; }
    public DateTime RegistrationClosesAt { get; private set; }
    public DateTime QuarterStartsAt { get; private set; }
    public int EntryCount { get; private set; }
    public int Version { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? FinishedAt { get; private set; }
    public DateTime? PaidAt { get; private set; }

    public bool AcceptsEntries(DateTime nowUtc) => Status == TournamentStatus.Open && nowUtc < RegistrationClosesAt;

    public void AddEntry(DateTime nowUtc)
    {
        if (!AcceptsEntries(nowUtc))
        {
            throw new DomainException("As inscrições deste torneio estão fechadas.", "tournament_closed");
        }

        if (EntryCount >= TournamentRules.Capacity)
        {
            throw new DomainException($"O torneio já tem {TournamentRules.Capacity} inscritos.", "tournament_full");
        }

        EntryCount++;
        Version++;
    }

    public void RemoveEntry(DateTime nowUtc)
    {
        if (!AcceptsEntries(nowUtc))
        {
            throw new DomainException("As inscrições deste torneio estão fechadas.", "tournament_closed");
        }

        EntryCount = Math.Max(0, EntryCount - 1);
        Version++;
    }

    public void Start()
    {
        if (Status != TournamentStatus.Open)
        {
            throw new DomainException("O torneio já começou.", "tournament_started");
        }

        Status = TournamentStatus.Running;
        Version++;
    }

    public void Cancel(DateTime nowUtc)
    {
        Status = TournamentStatus.Cancelled;
        FinishedAt = nowUtc;
        Version++;
    }

    public void Finish(DateTime nowUtc)
    {
        Status = TournamentStatus.Finished;
        FinishedAt ??= nowUtc;
        Version++;
    }

    public void MarkPaid(DateTime nowUtc) => PaidAt ??= nowUtc;

    public RoundWindow Window(int round) => TournamentRules.Window(QuarterStartsAt, round);

    // Só a rota de dev: traz o calendário para mais perto (delta positivo adianta o relógio do torneio).
    public void Shift(TimeSpan delta)
    {
        RegistrationClosesAt -= delta;
        QuarterStartsAt -= delta;
        Version++;
    }
}

public class TournamentEntry
{
    private TournamentEntry()
    {
    }

    public TournamentEntry(Guid tournamentId, Guid userId, DateTime registeredAt)
    {
        TournamentId = tournamentId;
        UserId = userId;
        RegisteredAt = registeredAt;
    }

    public Guid TournamentId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime RegisteredAt { get; private set; }
    public int? Seed { get; private set; }
    public int? Rating { get; private set; }

    public void AssignSeed(int seed, int rating)
    {
        Seed = seed;
        Rating = rating;
    }
}

public class TournamentMatch
{
    private TournamentMatch()
    {
    }

    public TournamentMatch(Guid tournamentId, int round, int slot, Guid? playerAId = null, Guid? playerBId = null)
    {
        Id = Guid.NewGuid();
        TournamentId = tournamentId;
        Round = round;
        Slot = slot;
        PlayerAId = playerAId;
        PlayerBId = playerBId;
        Result = TournamentMatchResult.Pending;
    }

    public Guid Id { get; private set; }
    public Guid TournamentId { get; private set; }
    public int Round { get; private set; }
    public int Slot { get; private set; }
    public Guid? PlayerAId { get; private set; }
    public Guid? PlayerBId { get; private set; }
    public bool ReadyA { get; private set; }
    public bool ReadyB { get; private set; }
    public Guid? MatchId { get; private set; }
    public Guid? WinnerId { get; private set; }
    public TournamentMatchResult Result { get; private set; }
    public DateTime? ResolvedAt { get; private set; }

    // Depois de um duelo anulado, o Pronto vale até o fim da janela (23h).
    public bool Rematch { get; private set; }
    public int Version { get; private set; }

    public bool IsResolved => Result != TournamentMatchResult.Pending;

    public bool HasBothPlayers => PlayerAId is not null && PlayerBId is not null;

    public bool BothReady => ReadyA && ReadyB;

    public bool Has(Guid userId) => PlayerAId == userId || PlayerBId == userId;

    public Guid? OpponentOf(Guid userId) => PlayerAId == userId ? PlayerBId : PlayerBId == userId ? PlayerAId : null;

    public IEnumerable<Guid> Players => new[] { PlayerAId, PlayerBId }.OfType<Guid>();

    public void Seat(bool isA, Guid? userId)
    {
        if (isA)
        {
            PlayerAId = userId;
        }
        else
        {
            PlayerBId = userId;
        }

        Version++;
    }

    public void MarkReady(Guid userId, DateTime nowUtc, RoundWindow window)
    {
        if (IsResolved || MatchId is not null)
        {
            throw new DomainException("Esta partida já foi decidida ou já começou.", "tournament_match_closed");
        }

        if (!HasBothPlayers)
        {
            throw new DomainException("O adversário ainda não está definido.", "tournament_no_opponent");
        }

        if (nowUtc < window.StartsAt || nowUtc >= ReadyDeadline(window))
        {
            throw new DomainException(Rematch ? "A revanche vale até as 23h." : "O Pronto vale das 20h às 21h do dia da partida.",
                "tournament_not_ready_time");
        }

        if (PlayerAId == userId)
        {
            ReadyA = true;
        }
        else if (PlayerBId == userId)
        {
            ReadyB = true;
        }
        else
        {
            throw new DomainException("Você não joga esta partida.", "tournament_not_player");
        }

        Version++;
    }

    public DateTime ReadyDeadline(RoundWindow window) => Rematch ? window.EndsAt : window.ReadyDeadline;

    public void AttachMatch(Guid matchId)
    {
        MatchId = matchId;
        Version++;
    }

    public void Resolve(TournamentMatchResult result, Guid? winnerId, DateTime nowUtc)
    {
        if (result == TournamentMatchResult.Pending)
        {
            throw new ArgumentException("Uma partida resolvida precisa de resultado.", nameof(result));
        }

        if (winnerId is { } winner && !Has(winner))
        {
            throw new ArgumentException("O vencedor tem de ser um dos jogadores.", nameof(winnerId));
        }

        if (IsResolved)
        {
            return;
        }

        Result = result;
        WinnerId = result == TournamentMatchResult.NoShow ? null : winnerId;
        ResolvedAt = nowUtc;
        Version++;
    }

    // W.O. às 21h: quem clicou Pronto vence; ninguém, os dois saem.
    public void ApplyNoShow(DateTime nowUtc)
    {
        switch (TournamentRules.ResolveNoShow(ReadyA, ReadyB))
        {
            case TournamentMatchResult.WalkOver:
                Resolve(TournamentMatchResult.WalkOver, ReadyA ? PlayerAId : PlayerBId, nowUtc);
                break;
            case TournamentMatchResult.NoShow:
                Resolve(TournamentMatchResult.NoShow, null, nowUtc);
                break;
        }
    }

    // O duelo não pôde ser criado (alguém já estava em outra partida): os dois clicam Pronto de novo.
    public void ClearReady()
    {
        ReadyA = false;
        ReadyB = false;
        Version++;
    }

    // Duelo anulado: o par volta para o Pronto.
    public void ResetAfterAnnul()
    {
        MatchId = null;
        ReadyA = false;
        ReadyB = false;
        Rematch = true;
        Version++;
    }
}

// Prêmio pago uma vez por jogador e torneio (a chave composta impede pagar de novo).
public class TournamentPrize
{
    private TournamentPrize()
    {
    }

    public TournamentPrize(Guid tournamentId, Guid userId, int place, int amount, DateTime createdAt)
    {
        TournamentId = tournamentId;
        UserId = userId;
        Place = place;
        Amount = amount;
        CreatedAt = createdAt;
    }

    public Guid TournamentId { get; private set; }
    public Guid UserId { get; private set; }
    public int Place { get; private set; }
    public int Amount { get; private set; }
    public DateTime CreatedAt { get; private set; }
}
