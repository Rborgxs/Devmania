using DevMania.Api.Security;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Duels;
using DevMania.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DevMania.Api.Realtime;

[Authorize]
public sealed class DuelHub(DuelCoordinator coordinator, DuelConnectionTracker connections, ILogger<DuelHub> logger) : Hub
{
    public static string GroupOf(Guid matchId) => $"match:{matchId}";

    private Guid UserId => Context.User!.GetUserId();

    public override Task OnConnectedAsync()
    {
        connections.Connected(UserId);
        return base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = UserId;
        if (connections.Disconnected(userId))
        {
            try
            {
                await coordinator.PlayerDisconnectedAsync(userId, CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Erro ao registrar a queda do jogador {UserId}", userId);
            }
        }

        await base.OnDisconnectedAsync(exception);
    }

    public async Task<MatchStateDto> JoinMatch(Guid matchId)
    {
        var state = await coordinator.JoinAsync(UserId, matchId, Context.ConnectionAborted);
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupOf(matchId));
        return state;
    }

    public Task Submit(Guid matchId, string code) =>
        coordinator.SubmitAsync(UserId, matchId, code ?? string.Empty, Context.ConnectionAborted);

    // Testar: só os testes públicos, fora da fila; o resultado volta para quem chamou.
    public Task<DuelValidationResultDto> Test(Guid matchId, string code) =>
        coordinator.TestAsync(UserId, matchId, code ?? string.Empty, Context.ConnectionAborted);

    public Task SaveDraft(Guid matchId, string code)
    {
        if ((code ?? string.Empty).Length > Domain.Entities.Submission.MaxCodeLength)
        {
            throw AppException.Validation("code_too_long", "O código passou do tamanho máximo de 50 mil caracteres.");
        }

        return coordinator.SaveDraftAsync(UserId, matchId, code ?? string.Empty);
    }

    public Task RequestSkip(Guid matchId) => coordinator.RequestSkipAsync(UserId, matchId, Context.ConnectionAborted);

    public Task AnswerSkip(Guid matchId, bool accept) => coordinator.AnswerSkipAsync(UserId, matchId, accept, Context.ConnectionAborted);

    public Task Forfeit(Guid matchId) => coordinator.ForfeitAsync(UserId, matchId, Context.ConnectionAborted);

    public Task SendChat(Guid matchId, string text) => coordinator.SendChatAsync(UserId, matchId, text ?? string.Empty, Context.ConnectionAborted);

    public Task Report(Guid matchId, ReportReason reason, string? comment)
    {
        if (!Enum.IsDefined(reason))
        {
            throw AppException.Validation("invalid_reason", "Escolha o motivo da denúncia.");
        }

        return coordinator.ReportAsync(UserId, matchId, reason, comment, Context.ConnectionAborted);
    }
}
