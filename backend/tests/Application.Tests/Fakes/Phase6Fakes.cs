using DevMania.Application.Abstractions;
using DevMania.Domain.Academy;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Tournaments;

namespace DevMania.Application.Tests.Fakes;

public sealed class InMemoryAcademy : IAcademyRepository
{
    public List<TrainingProblem> Problems { get; } = [];
    public List<TrainingSession> Sessions { get; } = [];

    public Task<IReadOnlyList<ProblemCount>> GetProblemCountsAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ProblemCount>>(Problems.GroupBy(p => (p.Topic, p.Difficulty))
            .Select(g => new ProblemCount(g.Key.Topic, g.Key.Difficulty, g.Count())).ToList());

    public Task<IReadOnlyList<int>> GetProblemIdsAsync(Topic topic, Difficulty difficulty, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<int>>(Problems.Where(p => p.Topic == topic && p.Difficulty == difficulty).Select(p => p.Id).ToList());

    public Task<IReadOnlyList<TrainingProblem>> GetProblemsAsync(IEnumerable<int> ids, CancellationToken cancellationToken)
    {
        var set = ids.ToHashSet();
        return Task.FromResult<IReadOnlyList<TrainingProblem>>(Problems.Where(p => set.Contains(p.Id)).ToList());
    }

    public Task<IReadOnlySet<int>> GetSolvedSinceAsync(Guid userId, DateTime sinceUtc, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<int>>(Sessions.Where(s => s.UserId == userId && !s.IsAbandoned)
            .SelectMany(s => s.Items).Where(i => i.SolvedAt >= sinceUtc).Select(i => i.TrainingProblemId).ToHashSet());

    public Task<TrainingSession?> GetSessionAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken) =>
        Task.FromResult(Sessions.SingleOrDefault(s => s.Id == sessionId && s.UserId == userId));

    public Task<IReadOnlyList<TrainingSession>> GetRecentSessionsAsync(Guid userId, int take, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<TrainingSession>>(Sessions.Where(s => s.UserId == userId && !s.IsAbandoned).OrderByDescending(s => s.StartedAt).Take(take).ToList());

    public void Add(TrainingSession session) => Sessions.Add(session);
}

public sealed class InMemoryChat : IChatRepository
{
    public List<ChatMessage> Messages { get; } = [];

    public void Add(ChatMessage message) => Messages.Add(message);

    public Task<IReadOnlyList<ChatMessage>> GetRecentAsync(string channel, int take, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ChatMessage>>(Messages.Where(m => m.Channel == channel).TakeLast(take).ToList());
}

public sealed class RecordingGuildNotifier : IGuildNotifier
{
    public List<(Guid Target, bool ToGuild, string Event)> Sent { get; } = [];

    public Task ToGuildAsync(Guid guildId, string eventName, object payload)
    {
        Sent.Add((guildId, true, eventName));
        return Task.CompletedTask;
    }

    public Task ToPlayerAsync(Guid userId, string eventName, object payload)
    {
        Sent.Add((userId, false, eventName));
        return Task.CompletedTask;
    }
}

public sealed class InMemoryTournaments : ITournamentRepository
{
    public List<Tournament> Tournaments { get; } = [];
    public List<TournamentEntry> Entries { get; } = [];
    public List<TournamentMatch> Matches { get; } = [];
    public List<TournamentPrize> Prizes { get; } = [];

    public Task<Tournament?> GetAsync(Guid tournamentId, CancellationToken cancellationToken) =>
        Task.FromResult(Tournaments.SingleOrDefault(t => t.Id == tournamentId));

    public Task<Tournament?> GetByFridayAsync(DateOnly fridayDate, CancellationToken cancellationToken) =>
        Task.FromResult(Tournaments.SingleOrDefault(t => t.FridayDate == fridayDate));

    public Task<IReadOnlyList<Tournament>> GetUnfinishedAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Tournament>>(Tournaments
            .Where(t => t.Status is TournamentStatus.Open or TournamentStatus.Running).OrderBy(t => t.FridayDate).ToList());

    public Task<Tournament?> GetLatestStartedAsync(DateOnly notBefore, CancellationToken cancellationToken) =>
        Task.FromResult(Tournaments.Where(t => t.Status != TournamentStatus.Open && t.FridayDate >= notBefore)
            .OrderByDescending(t => t.FridayDate).FirstOrDefault());

    public void Add(Tournament tournament)
    {
        if (Tournaments.Any(t => t.FridayDate == tournament.FridayDate))
        {
            throw new DevMania.Application.Common.UniqueConstraintViolationException(new InvalidOperationException("Tournaments"));
        }

        Tournaments.Add(tournament);
    }

    public Task<IReadOnlyList<TournamentEntry>> GetEntriesAsync(Guid tournamentId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<TournamentEntry>>(Entries.Where(e => e.TournamentId == tournamentId).OrderBy(e => e.RegisteredAt).ToList());

    public Task<TournamentEntry?> GetEntryAsync(Guid tournamentId, Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Entries.SingleOrDefault(e => e.TournamentId == tournamentId && e.UserId == userId));

    public void Add(TournamentEntry entry) => Entries.Add(entry);
    public void Remove(TournamentEntry entry) => Entries.Remove(entry);

    public Task<IReadOnlyList<TournamentMatch>> GetMatchesAsync(Guid tournamentId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<TournamentMatch>>(Matches.Where(m => m.TournamentId == tournamentId)
            .OrderBy(m => m.Round).ThenBy(m => m.Slot).ToList());

    public Task<TournamentMatch?> GetMatchAsync(Guid tournamentMatchId, CancellationToken cancellationToken) =>
        Task.FromResult(Matches.SingleOrDefault(m => m.Id == tournamentMatchId));

    public Task<TournamentMatch?> GetByDuelAsync(Guid duelMatchId, CancellationToken cancellationToken) =>
        Task.FromResult(Matches.SingleOrDefault(m => m.MatchId == duelMatchId));

    public void Add(TournamentMatch match) => Matches.Add(match);

    public Task<IReadOnlyList<TournamentPrize>> GetPrizesAsync(Guid tournamentId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<TournamentPrize>>(Prizes.Where(p => p.TournamentId == tournamentId).ToList());

    public Task<bool> PrizePaidAsync(Guid tournamentId, Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Prizes.Any(p => p.TournamentId == tournamentId && p.UserId == userId));

    public void Add(TournamentPrize prize)
    {
        if (Prizes.Any(p => p.TournamentId == prize.TournamentId && p.UserId == prize.UserId))
        {
            throw new DevMania.Application.Common.UniqueConstraintViolationException(new InvalidOperationException("TournamentPrizes"));
        }

        Prizes.Add(prize);
    }
}
