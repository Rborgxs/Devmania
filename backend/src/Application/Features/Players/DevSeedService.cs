using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Features.Academy;
using DevMania.Application.Features.Auth;
using DevMania.Application.Features.Leagues;
using DevMania.Domain.Academy;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Application.Features.Players;

// Padrões pensados para testar tudo de cara: Rubi (os três modos, torneios e rating visível), saldo alto,
// já competindo na semana e com histórico de treinos na Academia.
public sealed record DevSeedRequest
{
    public int Count { get; init; } = 4;
    public string Prefix { get; init; } = "teste";
    public string Password { get; init; } = DevSeedService.DefaultPassword;
    public League League { get; init; } = League.Rubi;
    public int Division { get; init; } = 2;
    public int Gold { get; init; } = 50_000;
    public int Jewels { get; init; } = 1_000;
    // Liga as contas novas como amigas entre si (e de quem chamou a rota, se estiver logado).
    public bool Friends { get; init; } = true;
    // Rating de cada modo, espalhado de RatingMin (primeira conta) a RatingMax (última). Sem os dois, fica o inicial (500).
    public int? RatingMin { get; init; }
    public int? RatingMax { get; init; }
    // Partidas ranqueadas já registradas na semana atual (com bits variados). 5 ou mais coloca a conta no grupo da liga.
    public int RankedWeek { get; init; } = 8;
    // Treinos já terminados nos últimos dias, em assuntos e dificuldades variados (com erros e acertos no desempenho).
    public int Trainings { get; init; } = 6;
}

public sealed record DevSeedAccountDto(Guid UserId, string UserName, string Email, string Password, int Rating, int WeekMatches, decimal WeekBits,
    bool InGroup);

public sealed record DevSeedResultDto(IReadOnlyList<DevSeedAccountDto> Accounts, int Friendships);

// Contas de teste em lote (só Development e Testing): o mesmo cadastro de um jogador novo, sem o código de e-mail,
// já com liga, saldo e amizades aceitas.
public sealed class DevSeedService(
    AuthService auth,
    IIdentityService identity,
    IPlayerRepository players,
    IMasterRepository masters,
    ILedgerRepository ledger,
    ISocialRepository social,
    ILeagueRepository leagues,
    LeagueService leagueService,
    IUnitOfWork unitOfWork,
    GameCalendar calendar,
    IAcademyRepository academy,
    ISubmissionRepository submissions,
    TopicStatsRecomputer topicStats,
    WeeklyCloseService? weeklyClose = null)
{
    public const int MaxRankedWeek = 20;
    public const int MaxTrainings = 20;
    // Janela do histórico de treinos, em dias até hoje.
    public const int TrainingHistoryDays = 10;

    public const string DefaultPassword = "teste1234";
    public const int MaxCount = 20;
    public const string EmailDomain = "devmania.test";

    public async Task<DevSeedResultDto> SeedAsync(DevSeedRequest request, Guid? callerId, CancellationToken cancellationToken)
    {
        if (request.Count is < 1 or > MaxCount)
        {
            throw AppException.Validation("invalid_count", $"Crie de 1 a {MaxCount} contas por vez.");
        }

        var prefix = (request.Prefix ?? string.Empty).Trim().ToLowerInvariant();
        if (prefix.Length is < 3 or > 12 || !prefix.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c)))
        {
            throw AppException.Validation("invalid_prefix", "O prefixo tem de 3 a 12 letras minúsculas ou números.");
        }

        if (!Enum.IsDefined(request.League) || request.Division < 1 || request.Division > LeagueRules.DivisionCount(request.League))
        {
            throw AppException.Validation("invalid_division", $"{request.League} tem divisões de 1 a {LeagueRules.DivisionCount(request.League)}.");
        }

        if (request.Gold < 0 || request.Jewels < 0)
        {
            throw AppException.Validation("invalid_amount", "Ouro e joias não podem ser negativos.");
        }

        if (request.RankedWeek is < 0 or > MaxRankedWeek)
        {
            throw AppException.Validation("invalid_ranked_week", $"Registre de 0 a {MaxRankedWeek} partidas na semana.");
        }

        if (request.Trainings is < 0 or > MaxTrainings)
        {
            throw AppException.Validation("invalid_trainings", $"Crie de 0 a {MaxTrainings} treinos por conta.");
        }

        var (ratingMin, ratingMax) = (request.RatingMin ?? request.RatingMax, request.RatingMax ?? request.RatingMin);
        if (ratingMin is { } low && ratingMax is { } high
            && (low < 0 || high > PlayerModeRating.MaxForcedRating || low > high))
        {
            throw AppException.Validation("invalid_rating", $"O rating vai de 0 a {PlayerModeRating.MaxForcedRating}, com o mínimo até o máximo.");
        }

        var masterIds = (await masters.ListAsync(cancellationToken)).Select(m => m.Id).ToList();
        var names = await FreeNamesAsync(prefix, request.Count, cancellationToken);

        var seeded = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var now = calendar.UtcNow;
            if (request.RankedWeek > 0) await leagueService.EnsureCurrentWeekAsync(now, ct);
            var accounts = new List<DevSeedAccountDto>();
            for (var i = 0; i < names.Count; i++)
            {
                var userName = names[i];
                var email = $"{userName}@{EmailDomain}";
                int? masterId = masterIds.Count > 0 ? masterIds[i % masterIds.Count] : null;
                var userId = await auth.CreateAccountAsync(email, userName, request.Password, userName, masterId, ct);
                await unitOfWork.SaveChangesAsync(ct);

                var league = await players.GetLeagueAsync(userId, ct);
                league?.ForceDivision(request.League, request.Division);
                var profile = await players.GetProfileAsync(userId, ct);
                if (profile is not null && request.Gold > 0) ledger.Add(profile.Post(Currency.Gold, request.Gold, LedgerReason.DevGrant, null, null, now));
                if (profile is not null && request.Jewels > 0) ledger.Add(profile.Post(Currency.Jewel, request.Jewels, LedgerReason.DevGrant, null, null, now));

                var rating = RatingFor(i, names.Count, ratingMin, ratingMax);
                foreach (var modeRating in await players.GetRatingsAsync(userId, ct)) modeRating.ForceRating(rating);

                // Partidas da semana: quem tem rating maior (as últimas contas) ganha mais, para o grupo ter posições diferentes.
                var behind = (names.Count - 1 - i) % (request.RankedWeek + 1);
                for (var m = 0; m < request.RankedWeek; m++)
                {
                    var won = m < request.RankedWeek - behind;
                    var sweep = (m + i) % 2 == 0;
                    await leagueService.RecordRankedMatchAsync(userId, GameMode.Fit, won, won ? 2 : sweep ? 0 : 1, won ? (sweep ? 0 : 1) : 2, now, ct);
                    // Como numa partida de verdade: grava a cada uma (a próxima procura o registro da semana no banco).
                    await unitOfWork.SaveChangesAsync(ct);
                }

                if (request.Trainings > 0)
                {
                    await SeedTrainingsAsync(userId, i, request.Trainings, now, ct);
                    await unitOfWork.SaveChangesAsync(ct);
                    await topicStats.RecomputeAsync(userId, now, ct);
                }

                await unitOfWork.SaveChangesAsync(ct);
                var week = request.RankedWeek > 0 ? await leagues.GetWeekContainingAsync(now, ct) : null;
                var member = week is null ? null : await leagues.GetMemberAsync(week.Id, userId, ct);
                accounts.Add(new DevSeedAccountDto(userId, userName, email, request.Password, rating, member?.MatchesPlayed ?? 0,
                    member?.Bits ?? 0m, member?.HasGroup == true));
            }

            var friendships = 0;
            if (request.Friends)
            {
                var ids = accounts.Select(a => a.UserId).ToList();
                if (callerId is { } caller) ids.Add(caller);
                for (var a = 0; a < ids.Count; a++)
                {
                    for (var b = a + 1; b < ids.Count; b++)
                    {
                        if (await social.FindFriendshipAsync(ids[a], ids[b], ct) is { } existing)
                        {
                            if (existing.Status == FriendshipStatus.Pending) existing.Accept(existing.AddresseeId, now);
                            continue;
                        }

                        var friendship = Friendship.Invite(ids[a], ids[b], now);
                        friendship.Accept(ids[b], now);
                        social.Add(friendship);
                        friendships++;
                    }
                }
            }

            await unitOfWork.SaveChangesAsync(ct);
            return new DevSeedResultDto(accounts, friendships);
        }, cancellationToken);

        // O grupo da semana só se forma com a semana anterior fechada. Sem os Workers rodando (comum no desenvolvimento),
        // ela fica aberta e as contas não entram: roda o mesmo fechamento do job (só semanas que já acabaram) e quem
        // completou as partidas entra no grupo.
        if (request.RankedWeek > 0 && weeklyClose is not null)
        {
            await weeklyClose.CloseDueWeeksAsync(calendar.UtcNow, cancellationToken);
            var week = await leagues.GetWeekContainingAsync(calendar.UtcNow, cancellationToken);
            if (week is not null)
            {
                var refreshed = new List<DevSeedAccountDto>();
                foreach (var account in seeded.Accounts)
                {
                    var member = await leagues.GetMemberAsync(week.Id, account.UserId, cancellationToken);
                    refreshed.Add(account with { InGroup = member?.HasGroup == true });
                }

                seeded = seeded with { Accounts = refreshed };
            }
        }

        return seeded;
    }

    // Treinos terminados espalhados pelos últimos dias: cada um com 1 questão, algumas tentativas erradas e a certa,
    // como se a conta tivesse treinado de verdade (sem cobrar ouro).
    private async Task SeedTrainingsAsync(Guid userId, int account, int count, DateTime now, CancellationToken ct)
    {
        var topics = Enum.GetValues<Topic>();
        var difficulties = Enum.GetValues<Difficulty>();
        for (var t = 0; t < count; t++)
        {
            var topic = topics[(t + account) % topics.Length];
            var difficulty = difficulties[t % difficulties.Length];
            var problems = await academy.GetProblemIdsAsync(topic, difficulty, ct);
            if (problems.Count == 0) continue;
            var problemId = problems[(t + account) % problems.Count];

            var startedAt = now.AddDays(-TrainingHistoryDays + (double)t * TrainingHistoryDays / count).AddHours(-1);
            var session = TrainingSession.Start(userId, topic, difficulty, [problemId], 0, false, startedAt);
            var item = session.Item(1);
            item.Begin(startedAt);

            var misses = (t + account) % 3;
            for (var a = 0; a <= misses; a++)
            {
                var at = startedAt.AddMinutes(3 + a * 4);
                var passed = a == misses;
                item.CountAttempt();
                submissions.Add(new Submission(Guid.NewGuid(), userId, null, SubmissionKind.Submit, "// treino da conta de teste",
                    ProgrammingLanguage.JavaScript, passed ? 4 : 2, 4, passed ? ErrorType.None : ErrorType.WrongAnswer,
                    (long)(at - startedAt).TotalMilliseconds, at, topic: topic, trainingProblemId: problemId));
                if (passed) session.Solve(1, at);
            }

            academy.Add(session);
        }
    }

    public static int RatingFor(int index, int count, int? min, int? max)
    {
        if (min is not { } low || max is not { } high) return EloCalculator.InitialRating;
        return count <= 1 ? low : low + (int)Math.Round((high - low) * (double)index / (count - 1));
    }

    // teste1, teste2… pulando os nomes que já existem.
    private async Task<List<string>> FreeNamesAsync(string prefix, int count, CancellationToken cancellationToken)
    {
        var names = new List<string>();
        for (var n = 1; names.Count < count && n < 10_000; n++)
        {
            var candidate = $"{prefix}{n}";
            if (!await identity.UserNameInUseAsync(candidate, cancellationToken)) names.Add(candidate);
        }

        return names;
    }
}
