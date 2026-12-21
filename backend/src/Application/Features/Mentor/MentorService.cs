using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Mentor;

namespace DevMania.Application.Features.Mentor;

// O mestre por regras: estatísticas por assunto, conselhos do dia, lembretes e o chat de perguntas prontas.
public sealed class MentorService(
    IMentorRepository mentor,
    IPlayerRepository players,
    IMasterRepository masters,
    ISocialRepository social,
    IUnitOfWork unitOfWork,
    GameCalendar calendar)
{
    public async Task<int> RecomputeStatsAsync(CancellationToken cancellationToken)
    {
        var users = await mentor.GetUsersWithNewAttemptsAsync(cancellationToken);
        foreach (var userId in users)
        {
            await RecomputeForAsync(userId, cancellationToken);
        }

        return users.Count;
    }

    public async Task<int> WriteDailyAdviceAsync(CancellationToken cancellationToken)
    {
        var today = calendar.Today;
        var users = await mentor.GetUsersWithoutRecommendationsAsync(today, cancellationToken);
        foreach (var userId in users)
        {
            await WriteAdviceAsync(userId, today, cancellationToken);
        }

        return users.Count;
    }

    public async Task<int> SendInactivityRemindersAsync(CancellationToken cancellationToken)
    {
        var now = calendar.UtcNow;
        var due = (await mentor.GetActivityAsync(cancellationToken))
            .Where(a => MentorRules.ShouldRemind(a.LastActivityAt, a.LastReminderAt, now))
            .ToList();
        if (due.Count == 0)
        {
            return 0;
        }

        var masterNames = (await masters.ListAsync(cancellationToken)).ToDictionary(m => m.Id, m => m.Name);
        foreach (var activity in due)
        {
            var stats = await mentor.GetStatsAsync(activity.UserId, cancellationToken);
            var stalest = stats.Where(s => s.LastPracticedAt is not null).MinBy(s => s.LastPracticedAt);
            var master = activity.MasterId is { } id ? masterNames.GetValueOrDefault(id) : null;
            var days = (int)(now - activity.LastActivityAt).TotalDays;

            social.Add(InboxMessage.Create(activity.UserId, InboxKind.MentorReminder,
                master is null ? "O mestre sente sua falta" : $"{master} sente sua falta",
                MentorRules.ReminderText(stalest, days), now));

            var state = await GetOrAddStateAsync(activity.UserId, cancellationToken);
            state.Reminded(now);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return due.Count;
    }

    public async Task<MentorTodayDto> GetTodayAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await players.GetProfileAsync(userId, cancellationToken)
            ?? throw AppException.NotFound("player_not_found", "Jogador não encontrado.");
        var master = profile.MasterId is { } masterId ? await masters.GetAsync(masterId, cancellationToken) : null;

        // Sem o Workers no ar, o primeiro acesso do dia calcula na hora.
        var today = calendar.Today;
        var advice = await mentor.GetRecommendationsAsync(userId, today, cancellationToken);
        if (advice.Count == 0)
        {
            await RecomputeForAsync(userId, cancellationToken);
            advice = await WriteAdviceAsync(userId, today, cancellationToken);
        }

        var stats = await mentor.GetStatsAsync(userId, cancellationToken);
        var credits = await mentor.GetUnusedCreditsAsync(userId, cancellationToken);

        return new MentorTodayDto(today, master?.Name, master?.ImageUrl,
            advice.Select(a => new MentorAdviceDto(a.Kind, a.Topic, a.Text, a.Link)).ToList(),
            credits.Count,
            stats.Select(ToDto).ToList());
    }

    public async Task<MentorChatAnswerDto> AskAsync(Guid userId, MentorChatRequest request, CancellationToken cancellationToken)
    {
        var question = request.Question!.Value;
        if (!Enum.IsDefined(question))
        {
            throw AppException.Validation("invalid_question", "Pergunta desconhecida.");
        }

        var last = await mentor.GetLastAttemptAsync(userId, request.QuestId, request.TrainingProblemId, cancellationToken);
        var stats = await mentor.GetStatsAsync(userId, cancellationToken);
        var stat = last?.Topic is { } topic ? stats.SingleOrDefault(s => s.Topic == topic) : null;

        var now = calendar.UtcNow;
        var top = MentorRules.Advise(stats, now).FirstOrDefault();
        var topStat = top?.Topic is { } adviceTopic ? stats.SingleOrDefault(s => s.Topic == adviceTopic) : null;

        var lastAttempt = last is null ? null : new LastAttempt(last.Topic, last.PassedTests, last.TotalTests, last.ErrorType, last.DurationMs);
        var answer = MentorRules.Answer(question, lastAttempt, stat, top, topStat, now);
        return new MentorChatAnswerDto(question, answer.Text, answer.Link);
    }

    private async Task RecomputeForAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = calendar.UtcNow;
        var samples = await mentor.GetAttemptsAsync(userId, now.AddDays(-MentorRules.RecentDays * 3), cancellationToken);
        var aggregates = MentorRules.Aggregate(samples, now);
        var stats = (await mentor.GetStatsAsync(userId, cancellationToken)).ToDictionary(s => s.Topic);

        foreach (var aggregate in aggregates)
        {
            if (!stats.TryGetValue(aggregate.Topic, out var stat))
            {
                stat = new PlayerTopicStat(userId, aggregate.Topic);
                mentor.Add(stat);
            }

            stat.Apply(aggregate, now);
        }

        var state = await GetOrAddStateAsync(userId, cancellationToken);
        state.StatsComputed(now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<MentorRecommendation>> WriteAdviceAsync(Guid userId, DateOnly date, CancellationToken cancellationToken)
    {
        var now = calendar.UtcNow;
        var stats = await mentor.GetStatsAsync(userId, cancellationToken);
        var advice = MentorRules.Advise(stats, now);

        var recommendations = advice.Select((a, i) => new MentorRecommendation(userId, date, i + 1, a.Kind, a.Topic,
            MentorRules.Text(a, a.Topic is { } t ? stats.SingleOrDefault(s => s.Topic == t) : null, now),
            MentorRules.Link(a), now)).ToList();

        foreach (var recommendation in recommendations)
        {
            mentor.Add(recommendation);
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            // O job e a primeira leitura do dia gravaram juntos: vale o que já está no banco.
            unitOfWork.ClearTracking();
            return await mentor.GetRecommendationsAsync(userId, date, cancellationToken);
        }

        return recommendations;
    }

    private async Task<MentorState> GetOrAddStateAsync(Guid userId, CancellationToken cancellationToken)
    {
        var state = await mentor.GetStateAsync(userId, cancellationToken);
        if (state is null)
        {
            state = new MentorState(userId);
            mentor.Add(state);
        }

        return state;
    }

    private static TopicStatDto ToDto(PlayerTopicStat s) =>
        new(s.Topic, TopicNames.Label(s.Topic), s.Attempts, s.Successes, Math.Round(s.SuccessRate, 3), s.AvgDurationMs, s.LastPracticedAt, s.TopError);
}
