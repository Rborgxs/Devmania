using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Features.Duels;

/// <summary>
/// Colocação (seção 5.2): 3 desafios fixos (fácil, médio e difícil) contra o PlacementBot, guiados
/// pelo mestre. Define só a divisão inicial; o rating continua em 500.
/// </summary>
public sealed class PlacementService(IPlayerRepository players, IDuelProblemRepository problems, MatchRegistry registry, DuelCoordinator coordinator)
{
    public async Task<PlacementStatusDto> GetStatusAsync(Guid userId, CancellationToken cancellationToken)
    {
        var league = await players.GetLeagueAsync(userId, cancellationToken);
        var active = registry.ActiveMatchOf(userId);
        return new PlacementStatusDto(league?.PlacementDone ?? false, league?.League, league?.Division,
            active?.Match.Kind == MatchKind.Placement ? active.Match.Id : null);
    }

    public async Task<MatchFoundDto> StartAsync(Guid userId, CancellationToken cancellationToken)
    {
        var league = await players.GetLeagueAsync(userId, cancellationToken)
            ?? throw AppException.NotFound("player_not_found", "Jogador não encontrado.");
        if (league.PlacementDone)
        {
            throw AppException.Conflict("placement_done", "Você já fez a colocação.");
        }

        if (registry.ActiveMatchOf(userId) is { } active)
        {
            return active.Match.Kind == MatchKind.Placement
                ? new MatchFoundDto(active.Match.Id, MatchKind.Placement)
                : throw AppException.Conflict("in_match", "Termine a partida em andamento antes.");
        }

        var challenges = await problems.GetPlacementChallengesAsync(cancellationToken);
        if (challenges.Count != 3)
        {
            throw new AppException(AppErrorKind.Unavailable, "placement_unavailable", "Os desafios da colocação não estão cadastrados.");
        }

        var matchId = await coordinator.CreatePlacementMatchAsync(userId, challenges, cancellationToken);
        return new MatchFoundDto(matchId, MatchKind.Placement);
    }
}

/// <summary>Consulta de partidas encerradas e histórico (REST, seção 12).</summary>
public sealed class MatchQueryService(IMatchRepository matches, IPlayerRepository players)
{
    public async Task<MatchSummaryDto> GetAsync(Guid userId, Guid matchId, CancellationToken cancellationToken)
    {
        var match = await matches.GetAsync(matchId, cancellationToken)
            ?? throw AppException.NotFound("match_not_found", "Partida não encontrada.");
        if (match.Players.All(p => p.UserId != userId))
        {
            throw new AppException(AppErrorKind.Forbidden, "not_in_match", "Você não jogou esta partida.");
        }

        return await SummaryAsync(match, cancellationToken);
    }

    public async Task<IReadOnlyList<MatchSummaryDto>> HistoryAsync(Guid userId, CancellationToken cancellationToken)
    {
        var history = await matches.GetHistoryAsync(userId, 20, cancellationToken);
        var result = new List<MatchSummaryDto>();
        foreach (var match in history)
        {
            result.Add(await SummaryAsync(match, cancellationToken));
        }

        return result;
    }

    private async Task<MatchSummaryDto> SummaryAsync(Match match, CancellationToken cancellationToken)
    {
        var summaries = new List<MatchPlayerSummaryDto>();
        foreach (var player in match.Players.OrderBy(p => p.Seat))
        {
            var profile = await players.GetProfileAsync(player.UserId, cancellationToken);
            summaries.Add(new MatchPlayerSummaryDto(player.UserId, profile?.DisplayName ?? "?", player.RoundsWon, player.Forfeited,
                player.RatingDelta, player.GoldEarned));
        }

        return new MatchSummaryDto(match.Id, match.Mode, match.Kind, match.Status, match.League, match.StartedAt, match.EndedAt,
            match.WinnerId, match.EndReason, summaries);
    }
}

/// <summary>Cadastro de problemas de duelo pela plataforma (só admins): entra como rascunho e é aprovado depois.</summary>
public sealed class DuelProblemAdminService(IDuelProblemRepository problems, IUnitOfWork unitOfWork)
{
    public async Task<DuelProblemAdminDto> CreateAsync(Guid authorId, CreateDuelProblemRequest request, CancellationToken cancellationToken)
    {
        foreach (var test in request.Tests)
        {
            EnsureJson(test.InputJson, "entrada", mustBeArray: true);
            EnsureJson(test.ExpectedJson, "saída esperada", mustBeArray: false);
        }

        if (request.Tests.All(t => t.Hidden) || request.Tests.All(t => !t.Hidden))
        {
            throw AppException.Validation("tests_mix", "Cadastre testes públicos e ocultos.");
        }

        var id = await problems.NextIdAsync(cancellationToken);
        var problem = new DuelProblem(id, request.Title, request.Description, request.FunctionName, request.StarterCode,
            request.Examples.Select(e => new QuestExample(e.Input, e.Output, e.Explanation)), request.League!.Value, request.Difficulty!.Value,
            isPlacement: false, authorId, ReviewStatus.Draft);

        for (var i = 0; i < request.Tests.Count; i++)
        {
            var test = request.Tests[i];
            problem.Tests.Add(new DuelProblemTest(id * 100 + i + 1, id, i + 1, test.InputJson, test.ExpectedJson, test.Hidden));
        }

        problems.Add(problem);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToDto(problem);
    }

    public async Task<IReadOnlyList<DuelProblemAdminDto>> ListAsync(ReviewStatus? status, League? league, Difficulty? difficulty,
        CancellationToken cancellationToken) =>
        (await problems.ListAsync(status, league, difficulty, cancellationToken)).Select(ToDto).ToList();

    public async Task<DuelProblemAdminDto> ApproveAsync(int id, CancellationToken cancellationToken)
    {
        var problem = await problems.GetWithTestsAsync(id, cancellationToken)
            ?? throw AppException.NotFound("problem_not_found", "Problema não encontrado.");
        problem.Approve();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToDto(problem);
    }

    private static DuelProblemAdminDto ToDto(DuelProblem p) =>
        new(p.Id, p.Title, p.League, p.Difficulty, p.ReviewStatus, p.IsPlacement, p.Tests.Count, p.Tests.Count(t => t.Hidden));

    private static void EnsureJson(string json, string field, bool mustBeArray)
    {
        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(json);
            if (mustBeArray && document.RootElement.ValueKind != System.Text.Json.JsonValueKind.Array)
            {
                throw AppException.Validation("invalid_test", $"A {field} do teste deve ser uma lista JSON com os argumentos.");
            }
        }
        catch (System.Text.Json.JsonException)
        {
            throw AppException.Validation("invalid_test", $"A {field} de um teste não é um JSON válido.");
        }
    }
}
